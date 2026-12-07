using Microsoft.Z3;

public class Solver
{
   enum Type
   {
      AT,
      FROM,
      BETWEEN,
   }

   public static void Main()
   {
      bool useSample = false;
      List<string> input = ParseInput(useSample ? "sample.txt" : "input.txt");

      // parse the input into a list of instructions
      // a is the 'name' of the instruction
      // b and c are the other names that are used in the instruction
      // in order of appearance
      List<(Type type, string a, string b, string c, (int x, int y) delta)> instructions =
      [
         .. input.Select(line =>
         {
            var split = line.Split(" ");

            static (int x, int y) ToCoord(string coordString)
            {
               var splitString = coordString.Split(",").Select(int.Parse).ToArray();
               return (x: splitString[0], y: splitString[1]);
            }

            if (line.Contains("at"))
            {
               return (Type.AT, split[0], "n/a", "n/a", ToCoord(split[3]));
            }
            if (line.Contains("from"))
            {
               return (Type.FROM, split[0], split[4], "n/a", ToCoord(split[2]));
            }
            if (line.Contains("between"))
            {
               return (Type.BETWEEN, split[0], split[3], split[5], (int.MinValue, int.MinValue));
            }
            throw new Exception();
         }),
      ];

      Dictionary<
         string,
         (Type t, string a, string b, string c, (int x, int y) delta)[]
      > instructionMap = [];

      // build a map of instructions by name, so we can look them up quickly
      instructions.ForEach(instr =>
      {
         instructionMap.TryGetValue(instr.a, out var list);
         list ??= [];
         list = [.. list, instr];
         instructionMap[instr.a] = list;
      });

      // find the instruction that has SHOVEL in it, as that's the one we need to solve for
      // in my input it was not a named instruction like in the sample,
      // so we just find the first instruction that has SHOVEL in it
      var shovelInstruction = instructions.First(instr =>
         instr.a == "SHOVEL" || instr.b == "SHOVEL" || instr.c == "SHOVEL"
      );

      Dictionary<string, (int x, int y)> known = [];

      // part A is solved recursively, caching known coordinates
      var ans = SolveInstructionRecursive(shovelInstruction, instructionMap, known);
      Console.WriteLine($"A: {ans}");

      // part B is a bit of a cheat because it uses z3
      var ansB = SolveInstructionZ3("X", instructions);
      Console.WriteLine($"B: {ansB}");
   }

   // solves the instructions recursively, caching known coordinates
   // probably got a bit lucky with the input here,
   // as we take the first instruction for each name, but it works for the input
   static (int x, int y) SolveInstructionRecursive(
      (Type type, string a, string b, string c, (int x, int y) delta) instruction,
      Dictionary<
         string,
         (Type t, string a, string b, string c, (int x, int y) delta)[]
      > instructionMap,
      Dictionary<string, (int x, int y)> known
   )
   {
      // if we already know the coordinate, return it
      if (known.TryGetValue(instruction.a, out var coord))
         return coord;

      switch (instruction.type)
      {
         case Type.AT:
            // this is a known coordinate, so we can just return it
            known[instruction.a] = instruction.delta;
            return instruction.delta;
         case Type.BETWEEN:
            // we need to solve for the other two coordinates first
            var ansA = SolveInstructionRecursive(
               instructionMap[instruction.b].First(),
               instructionMap,
               known
            );
            var ansB = SolveInstructionRecursive(
               instructionMap[instruction.c].First(),
               instructionMap,
               known
            );

            // then we can calculate the coordinate for this instruction
            // the coordinate is the average of the other two coordinates
            var ans = ((ansA.x + ansB.x) / 2, (ansA.y + ansB.y) / 2);
            known[instruction.a] = ans;
            return ans;
         case Type.FROM:
            // we need to solve for the other coordinate first
            var other = SolveInstructionRecursive(
               instructionMap[instruction.b].First(),
               instructionMap,
               known
            );

            // then we can calculate the coordinate for this instruction
            var delta = instruction.delta;
            var answer = (delta.x + other.x, delta.y + other.y);
            known[instruction.a] = answer;
            return answer;
         default:
            throw new NotImplementedException();
      }
   }

   // gave in and used z3...
   // this is not my kind of problem
   static (int x, int y) SolveInstructionZ3(
      string target,
      List<(Type type, string a, string b, string c, (int x, int y) delta)> instructions
   )
   {
      using var ctx = new Context();

      var solver = ctx.MkSolver();

      Dictionary<string, (RealExpr x, RealExpr y)> vars = [];

      (RealExpr x, RealExpr y) Pos(string name)
      {
         if (vars.TryGetValue(name, out var variable))
            return variable;
         // create a new variable for this name
         var newVariable = (ctx.MkRealConst($"{name}.x"), ctx.MkRealConst($"{name}.y"));
         vars[name] = newVariable;
         return newVariable;
      }

      // Now we read every clue and write it in the notebook as a rule.
      // Each clue gives two rules: one for x (right) and one for y (up).
      foreach ((Type type, string a, string b, string c, (int x, int y) delta) in instructions)
      {
         var A = Pos(a);

         // apparently the points can be floats, so we need to use real numbers
         switch (type)
         {
            // A.x = delta.x,  A.y = delta.y
            case Type.AT:
               solver.Add(ctx.MkEq(A.x, ctx.MkReal(delta.x)), ctx.MkEq(A.y, ctx.MkReal(delta.y)));
               break;

            // A.x = B.x + delta.x,  A.y = B.y + delta.y
            case Type.FROM:
               var B = Pos(b);
               solver.Add(
                  ctx.MkEq(A.x, ctx.MkAdd(B.x, ctx.MkReal(delta.x))),
                  ctx.MkEq(A.y, ctx.MkAdd(B.y, ctx.MkReal(delta.y)))
               );
               break;

            // A.x = (B.x + C.x) / 2,  A.y = (B.y + C.y) / 2
            case Type.BETWEEN:
               var (B1, C1) = (Pos(b), Pos(c));
               solver.Add(
                  ctx.MkEq(A.x, ctx.MkDiv(ctx.MkAdd(B1.x, C1.x), ctx.MkReal(2))),
                  ctx.MkEq(A.y, ctx.MkDiv(ctx.MkAdd(B1.y, C1.y), ctx.MkReal(2)))
               );
               break;
            default:
               throw new NotImplementedException();
         }
      }

      if (solver.Check() != Status.SATISFIABLE)
         throw new Exception("not satisfiable");

      var posX = Pos(target);
      var x = (RatNum)solver.Model.Eval(posX.x);
      var y = (RatNum)solver.Model.Eval(posX.y);
      return ((int)Math.Round(x.Double), (int)Math.Round(y.Double));
   }

   static void PrintInstruction(
      (Type t, string a, string b, string c, (int x, int y) delta) instruction
   )
   {
      switch (instruction.t)
      {
         case Type.AT:
            Console.WriteLine($"{instruction.a}: {instruction.delta}");
            break;
         case Type.FROM:
            Console.WriteLine($"{instruction.b} -> {instruction.a}: {instruction.delta}");
            break;
         case Type.BETWEEN:
            Console.WriteLine($"{instruction.b} > {instruction.a} < {instruction.c}");
            break;
         default:
            throw new NotImplementedException();
      }
   }

   static List<string> ParseInput(string path) =>
      [.. File.ReadLines(path).TakeWhile(line => !string.IsNullOrWhiteSpace(line))];
}
