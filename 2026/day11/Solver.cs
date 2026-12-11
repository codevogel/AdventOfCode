using System.Numerics;

public class Solver
{
   static void Main(string[] args)
   {
      List<string> input = GetInput(args, filterEmptyLines: true);

      ((string a, string b, bool add) operation, (string val, bool gt)? condition)[] instructions =
      [
         .. input
            .Select(line => line.Split(" = ")[1].Split(" if acc "))
            .Select(parts =>
            {
               string operationPart = parts[0];
               string condPart = parts.Length > 1 ? parts[1] : "N/A";

               bool opContainsAdd = operationPart.Contains(" + ");
               var opSplit = operationPart.Split(opContainsAdd ? " + " : " - ");
               (string a, string b, bool add) operation = (opSplit[0], opSplit[1], opContainsAdd);

               if (condPart == "N/A")
                  return (operation, ((string val, bool gt)?)null);

               bool condContainsGreaterThan = condPart[0] == '>';
               var condVal = condPart[1..].Trim();
               (string val, bool gt) condition = (condVal, condContainsGreaterThan);
               return (operation, condition);
            }),
      ];

      var startAcc = new BigInteger(2026);
      var locationId = instructions.Aggregate(
         startAcc,
         (acc, instruction) =>
         {
            if (!instruction.condition.HasValue)
               return ApplyOperation(acc, instruction.operation);
            if (ConditionSatisfied(acc, instruction.condition.Value))
               return ApplyOperation(acc, instruction.operation);
            return acc;
         }
      );
      Console.WriteLine($"A: {locationId}");
   }

   private static bool ConditionSatisfied(BigInteger acc, (string val, bool gt) condition)
   {
      var condVal = BigInteger.Parse(condition.val);
      return condition.gt ? acc > condVal : acc < condVal;
   }

   private static BigInteger ApplyOperation(
      BigInteger acc,
      (string a, string b, bool add) operation
   )
   {
      if (operation.a == "acc")
         return operation.add
            ? acc + BigInteger.Parse(operation.b)
            : acc - BigInteger.Parse(operation.b);
      return operation.add
         ? BigInteger.Parse(operation.a) + acc
         : BigInteger.Parse(operation.a) - acc;
   }

   static List<string> GetInput(string[] args, bool filterEmptyLines = false)
   {
      var lines = File.ReadLines(
         args.Length > 0 && (args[0] == "-s" || args[0] == "--sample") ? "sample.txt" : "input.txt"
      );
      return filterEmptyLines
         ? [.. lines.Where(line => !string.IsNullOrWhiteSpace(line))]
         : [.. lines];
   }
}
