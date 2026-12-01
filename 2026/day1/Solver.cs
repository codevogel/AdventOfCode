public class Solver
{
   public static void Main()
   {
      List<string> result = Parse_Input("input.txt");

      var ids = result.Select(int.Parse).ToList();

      IEnumerable<IGrouping<int, int>> groupedIds = ids.GroupBy(x => x);

      var a = groupedIds
         .OrderByDescending(group => group.Count())
         .Take(3)
         .Aggregate(1, (acc, group) => acc * group.Key);

      var b = groupedIds
         .OrderBy(group => group.Count())
         .Take(3)
         .Aggregate(1, (acc, group) => acc * group.Key);

      Console.WriteLine($"A: {a}");
      Console.WriteLine($"B: {b}");
   }

   static List<string> Parse_Input(string path) => [.. File.ReadLines(path)];
}
