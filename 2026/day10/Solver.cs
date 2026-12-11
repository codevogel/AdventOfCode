public class Solver
{
   static void Main(string[] args)
   {
      List<string> input = GetInput(args, filterEmptyLines: false);

      var regions = string.Join("\n", input)
         .Split("\n\n")
         .Select(region => region.Split('\n').ToList())
         .ToList();

      var grids = regions.Select(region =>
         (
            from row in region.Select((line, y) => (line, y))
            let line = row.line
            let y = row.y
            from cell in line.Select((c, x) => (c, x))
            let c = cell.c
            let x = cell.x
            select (token: c, coord: (x, y))
         ).ToDictionary(cell => cell.coord, cell => cell.token)
      );

      var fewestTotalMovesPerGrid = grids.Select(FewestTotalMoves);

      Console.WriteLine(string.Join("\n", fewestTotalMovesPerGrid));
      Console.WriteLine($"A: {fewestTotalMovesPerGrid.Aggregate(1L, (acc, moves) => acc * moves)}");
   }

   private static int FewestTotalMoves(Dictionary<(int x, int y), char> grid)
   {
      var robots = grid.Where(kv => kv.Value is '@').Select(kv => kv.Key).ToList();
      var shelters = grid.Where(kv => kv.Value is 'S').Select(kv => kv.Key).ToList();

      // compute the cost of each robot to each shelter using Dijkstra's algorithm
      var cost = new int[robots.Count, shelters.Count];
      for (int robotIndex = 0; robotIndex < robots.Count; robotIndex++)
      {
         var dist = Dijkstra(grid, robots[robotIndex]);
         for (int shelterIndex = 0; shelterIndex < shelters.Count; shelterIndex++)
            cost[robotIndex, shelterIndex] = dist.TryGetValue(shelters[shelterIndex], out var d)
               ? d
               : int.MaxValue;
      }

      int best = MinTotal(cost);
      return best == int.MaxValue ? -1 : best; // -1 if not every robot can get to a shelter
   }

   private static int MinTotal(int[,] cost, int robot = 0, bool[]? shelterTaken = null)
   {
      int robots = cost.GetLength(0),
         shelters = cost.GetLength(1);
      shelterTaken ??= new bool[shelters];
      if (robot == robots)
         return 0;

      int best = int.MaxValue;
      for (int shelterIndex = 0; shelterIndex < shelters; shelterIndex++)
      {
         if (shelterTaken[shelterIndex] || cost[robot, shelterIndex] == int.MaxValue)
            continue; // already taken or unreachable

         shelterTaken[shelterIndex] = true;
         int rest = MinTotal(cost, robot + 1, shelterTaken);
         shelterTaken[shelterIndex] = false;

         if (rest != int.MaxValue)
            best = Math.Min(best, cost[robot, shelterIndex] + rest);
      }
      return best;
   }

   private static Dictionary<(int x, int y), int> Dijkstra(
      Dictionary<(int x, int y), char> grid,
      (int x, int y) start
   )
   {
      var dist = new Dictionary<(int x, int y), int> { [start] = 0 };
      var priorityQueue = new PriorityQueue<(int x, int y), int>();
      priorityQueue.Enqueue(start, 0);
      (int dx, int dy)[] dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)];

      while (priorityQueue.TryDequeue(out var cur, out var currDist))
      {
         if (currDist > dist[cur])
            continue;

         foreach (var (dx, dy) in dirs)
         {
            var next = (cur.x + dx, cur.y + dy);
            if (!grid.TryGetValue(next, out var c) || c == '#')
               continue;

            int nd = currDist + 1;
            if (dist.TryGetValue(next, out var old) && old <= nd)
               continue;

            dist[next] = nd;
            priorityQueue.Enqueue(next, nd);
         }
      }
      return dist;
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
