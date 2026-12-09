public class Solver
{
   static void Main(string[] args)
   {
      List<string> input = GetInput(args);

      var grid = (
         from row in input.Select((line, y) => (line, y))
         let line = row.line
         let y = row.y
         from cell in line.Select((c, x) => (c, x))
         let c = cell.c
         let x = cell.x
         select (token: c, coord: (x, y))
      ).ToDictionary(t => t.coord, t => t.token);

      DeduceGrid(grid);

      Dictionary<char, long> baseTimes = new()
      {
         ['|'] = 2L,
         ['-'] = 3L,
         ['F'] = 5L,
         ['7'] = 7L,
         ['L'] = 11L,
         ['J'] = 13L,
      };

      var totalPrintTime = grid.Select(pair =>
         {
            var (x, y) = pair.Key;
            var token = pair.Value;
            var baseTime = baseTimes.TryGetValue(token, out var time) ? time : 0;
            Console.WriteLine(
               $"coord: {pair.Key}, token: {token}, baseTime: {baseTime}, positionFactor: {1 + x * 1000 + y}"
            );
            return (baseTime, positionFactor: 1 + x * 1000 + y);
         })
         .Sum(pair => pair.baseTime * pair.positionFactor);

      Console.WriteLine($"A: {totalPrintTime}");
   }

   private static void DeduceGrid(Dictionary<(int x, int y), char> grid)
   {
      while (true)
      {
         var newTokensCount = 0;
         var unknowns = grid.Where(pair => pair.Value == '.');
         foreach (var pair in unknowns)
         {
            var coord = pair.Key;
            if (DeduceCoordA(grid, coord, out var newToken))
            {
               grid[coord] = newToken;
               newTokensCount++;
            }
         }

         if (newTokensCount == 0)
            break;
      }
   }

   enum Direction
   {
      Above = 0,
      Right = 1,
      Below = 2,
      Left = 3,
   };

   enum Connection
   {
      UNKNOWN,
      FORCED,
      IMPOSSIBLE,
   }

   static readonly Dictionary<char, Direction[]> traceDirs = new()
   {
      ['|'] = [Direction.Above, Direction.Below],
      ['-'] = [Direction.Right, Direction.Left],
      ['L'] = [Direction.Above, Direction.Right],
      ['F'] = [Direction.Right, Direction.Below],
      ['7'] = [Direction.Below, Direction.Left],
      ['J'] = [Direction.Above, Direction.Left],
   };

   static readonly Dictionary<Direction, (int x, int y)> neighbourDeltas = new()
   {
      [Direction.Above] = (0, -1),
      [Direction.Right] = (1, 0),
      [Direction.Below] = (0, 1),
      [Direction.Left] = (-1, 0),
   };

   private static bool DeduceCoordA(
      Dictionary<(int x, int y), char> grid,
      (int x, int y) coord,
      out char newToken
   )
   {
      var connections = new Dictionary<Direction, Connection>();

      var order = new[] { Direction.Above, Direction.Right, Direction.Below, Direction.Left };

      foreach (var dir in order)
      {
         var (dx, dy) = neighbourDeltas[dir];
         var opposite = (Direction)(((int)dir + 2) % 4);

         connections[dir] = grid.TryGetValue((coord.x + dx, coord.y + dy), out var neighbour)
            ? neighbour switch
            {
               '.' => Connection.UNKNOWN,
               '#' => Connection.IMPOSSIBLE,
               _ => traceDirs[neighbour].Contains(opposite)
                  ? Connection.FORCED
                  : Connection.IMPOSSIBLE,
            }
            : Connection.IMPOSSIBLE;
      }

      // select the directions that we must connect to, and the directions that we could possibly connect to
      var forced = order.Where(dir => connections[dir] == Connection.FORCED).ToArray();
      var possible = order.Where(dir => connections[dir] != Connection.IMPOSSIBLE).ToArray();

      // sanity check: can't have more than 3 forced connections or less than 2 possible connections
      if (forced.Length > 2 || possible.Length < 2)
         throw new Exception($"sanity check failed at {coord}");

      // if we have exactly 2 possible connections, or exactly 2 forced connections, we can deduce the token
      Direction[] dirs;
      if (possible.Length == 2)
         dirs = [.. possible];
      else if (forced.Length == 2)
         dirs = [.. forced];
      else
      {
         newToken = 'X'; // new token stays '.' in the grid, but we mark it 'X' so its easy to spot if we accidentally use it later
         return false;
      }

      newToken = GetTokenForConnectingDirections(dirs, coord);
      return true;
   }

   private static char GetTokenForConnectingDirections(Direction[] dirs, (int x, int y) coord) =>
      (dirs[0], dirs[1]) switch
      {
         (Direction.Above, Direction.Below) => '|',
         (Direction.Right, Direction.Left) => '-',
         (Direction.Above, Direction.Right) => 'L',
         (Direction.Right, Direction.Below) => 'F',
         (Direction.Below, Direction.Left) => '7',
         (Direction.Above, Direction.Left) => 'J',
         _ => throw new Exception($"invalid connection pair {dirs[0]}, {dirs[1]} at {coord}"),
      };

   static List<string> GetInput(string[] args) =>
      [
         .. File.ReadLines(
               args.Length > 0 && (args[0] == "-s" || args[0] == "--sample")
                  ? "sample.txt"
                  : "input.txt"
            )
            .TakeWhile(line => !string.IsNullOrWhiteSpace(line)),
      ];
}
