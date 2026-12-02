public class Solver
{
   // Set of colors that can be used in the program.
   const string colors = "roygbv";
   // We double the colors string so that we can calculate distances by just looking for the next color in the string.
   const string checkpoints = colors + colors;

   public static void Main()
   {
      List<string> input = Parse_Input("input.txt");

      Console.WriteLine($"A: {ProgramDistance(input[0])}");
      Console.WriteLine($"B: {RearrangedProgramDistance(input[0])}");
   }

   public static int ProgramDistance(string program)
   {
      var instructions = ("r" + program).ToCharArray().ToList();
      var dist = 0;
      while (instructions.Count > 1)
      {
         dist += CalcDistanceFromAToB(instructions[0], instructions[1]);
         instructions = [.. instructions.Skip(1)];
      }
      return dist;
   }

   public static int RearrangedProgramDistance(string program)
   {
      // For every color, map the distance to every other color in descending order.
      Dictionary<char, (char target, int distance)[]> targetsByDistanceFrom = colors.ToDictionary(
         from => from,
         from =>
            colors
               .Select(to => (target: to, distance: CalcDistanceFromAToB(from, to)))
               .OrderByDescending(option => option.distance)
               .ToArray()
      );

      // Map how many times each color is still unused in the program.
      var unusedCount = colors.ToDictionary(
         color => color,
         color => program.Count(c => c == color)
      );

      var totalDistance = 0;
      // We always start at 'r'
      var currentColor = 'r';
      for (var stepsLeft = program.Length; stepsLeft > 0; stepsLeft--)
      {
         foreach ((char target, int distance) in targetsByDistanceFrom[currentColor])
         {
            // Because we sorted the targets by distance in descending order,
            // the first target we find that is still unused will be the one that maximizes the distance.
            if (unusedCount[target] > 0)
            {
               totalDistance += distance;
               // Set the current color to the target we just used,
               // and mark it as used by decrementing unusedCount
               currentColor = target;
               unusedCount[target]--;
               break;
            }
         }
      }

      return totalDistance;
   }

   public static int CalcDistanceFromAToB(char a, char b)
   {
      var indexOfA = checkpoints.IndexOf(a);
      var indexOfBFromA = new string([.. checkpoints.Skip(indexOfA + 1)]).IndexOf(b);
      return indexOfBFromA + 1;
   }

   static List<string> Parse_Input(string path) =>
      [.. File.ReadLines(path).TakeWhile(line => !string.IsNullOrWhiteSpace(line))];
}
