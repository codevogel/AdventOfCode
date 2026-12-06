public class Solver
{
   public static void Main()
   {
      bool useSample = false;
      List<string> input = ParseInput(useSample ? "sample.txt" : "input.txt");

      Dictionary<int, HashSet<int>> manual = input
         .Select(line => line.Split('-'))
         .ToDictionary(
            parts => int.Parse(parts[0]),
            parts => new HashSet<int>(parts[1].Split(',').Select(int.Parse))
         );
      Dictionary<int, HashSet<int>> idToNeighbourIds = GetIdToNeighbourIds(manual);
      Console.WriteLine($"A: {RemoveLayers(idToNeighbourIds).Keys.Single()}");

      // reset the map to the original manual, since RemoveLayers mutates it
      idToNeighbourIds = GetIdToNeighbourIds(manual);

      // position all lights relative to each other, starting with a light at (0,0)
      var relativeCoords = PositionAllLights(idToNeighbourIds);
      var knownRealCoords = useSample
         ? new Dictionary<int, (int x, int y)>
         {
            [1] = (11, 20),
            [2] = (10, 22),
            [3] = (12, 20),
         }
         : new Dictionary<int, (int x, int y)>
         {
            [1] = (47, 30),
            [2] = (29, 59),
            [3] = (56, 35),
         };

      int targetLightId = useSample ? 7 : 2026;

      var (ansX, ansY) = FindRealTargetCoord(relativeCoords, knownRealCoords, targetLightId);
      Console.WriteLine($"Light {targetLightId} is at ({ansX},{ansY})");
   }

   private static Dictionary<int, HashSet<int>> GetIdToNeighbourIds(
      Dictionary<int, HashSet<int>> manual
   )
   {
      // Create a deep copy of the manual as the starting map
      Dictionary<int, HashSet<int>> idToNeighbourIds = manual.ToDictionary(
         kvp => kvp.Key,
         kvp => new HashSet<int>(kvp.Value)
      );

      // a manual instruction 1 -> 3, 5
      // also means that 3 -> 1 and 5 -> 1
      // so for every id -> connection, also add id to map[connection]
      foreach (var (id, connections) in manual)
      foreach (var connection in connections)
      {
         if (idToNeighbourIds.TryGetValue(connection, out var connectionSet))
            connectionSet.Add(id);
         else
            idToNeighbourIds[connection] = [id];
      }

      return idToNeighbourIds;
   }

   // peel the layers like an onion.
   // we can remove any lights in the set that have just 2 or 3 connections,
   // as they must be outer layers.
   // we must then arrive at the middle!
   // (assumes the square has an odd side length, so there is a single middle light)
   static Dictionary<int, HashSet<int>> RemoveLayers(
      Dictionary<int, HashSet<int>> idToNeighbourIds,
      int layer = 0
   )
   {
      // Console.WriteLine($"--- layer {layer} ---");
      // Print(idToNeighbourIds);

      // we're at the middle of the 'onion' when there's just one light left
      if (idToNeighbourIds.Count <= 1)
         return idToNeighbourIds;

      // take a snapshot of corners (2) and sides (3) BEFORE changing anything
      var outerRing = idToNeighbourIds
         .Where(kvp => kvp.Value.Count is 2 or 3)
         .Select(kvp => kvp.Key)
         .ToList();

      // lets hope Eric gave us an actual square without any missing lights
      // but just in case...
      if (outerRing.Count == 0)
         throw new Exception("nothing left to peel");

      // remove the outer layer by removing all connections to the ids from this layer
      foreach (var id in outerRing)
      {
         foreach (var neighbour in idToNeighbourIds[id])
            if (idToNeighbourIds.TryGetValue(neighbour, out var neighbourSet))
               neighbourSet.Remove(id);
         idToNeighbourIds.Remove(id);
      }

      // remove next layer
      return RemoveLayers(idToNeighbourIds, layer + 1);
   }

   static Dictionary<int, (int x, int y)> PositionAllLights(
      Dictionary<int, HashSet<int>> idToNeighbourIds
   )
   {
      var lightCoords = new Dictionary<int, (int x, int y)>();
      var visitedLightIds = new HashSet<int>();

      // we can assume all lights are connected
      // so position any arbitrary first light at 0,0
      int startLightId = idToNeighbourIds.Keys.First();
      lightCoords[startLightId] = (0, 0);

      // then we just assume the light connected to it is at any of
      // (1,0), (-1, 0), (0, 1), (0, -1)
      // all that really matters is that we just pick a light at any delta,
      // since we translate the deltas to real coordinates later
      // proof: pick a random delta for funsies
      (int x, int y)[] deltas = [(1, 0), (-1, 0), (0, 1), (0, -1)];
      int firstNeighbourId = idToNeighbourIds[startLightId].First();
      var randomDelta = deltas[new Random().Next(0, deltas.Length)];

      // set the coord of the first neighbour to the random delta
      lightCoords[firstNeighbourId] = randomDelta;

      // the start light has no real parent, so use the first neighbour as its reference direction
      PositionNeighboursRecursive(
         startLightId,
         firstNeighbourId,
         idToNeighbourIds,
         lightCoords,
         visitedLightIds
      );
      return lightCoords;
   }

   // position the current light's neighbours, then recurse into each of them
   static void PositionNeighboursRecursive(
      int currentLightId,
      int parentLightId,
      Dictionary<int, HashSet<int>> idToNeighbourIds,
      Dictionary<int, (int x, int y)> lightCoords,
      HashSet<int> visitedLightIds
   )
   {
      // if we've already visited this light, its neighbours are positioned, so stop
      if (!visitedLightIds.Add(currentLightId))
         return;

      // cX = current light X, cY = current light Y
      // pX = parent light X, pY = parent light Y
      var (cX, cY) = lightCoords[currentLightId];
      var (pX, pY) = lightCoords[parentLightId];
      // the delta from the current light to the parent light
      var (dx, dy) = (pX - cX, pY - cY);

      // for each neighbour of the current light, we can determine its coordinates
      foreach (var neighbourId in idToNeighbourIds[currentLightId])
      {
         // this neighbour already has coordinates, so skip it
         if (lightCoords.ContainsKey(neighbourId))
            continue;

         var neighboursOfNeighbour = idToNeighbourIds[neighbourId];
         var neighboursOfParent = idToNeighbourIds[parentLightId];

         // lights that neighbour both this neighbour and the parent light
         // (excluding the current light)
         var sharedNeighbours = neighboursOfNeighbour
            .Intersect(neighboursOfParent)
            .Where(id => id != currentLightId)
            .ToList();

         // no shared neighbour: this neighbour is on the opposite side of the current light
         // from the parent light
         if (sharedNeighbours.Count == 0)
         {
            lightCoords[neighbourId] = (cX - dx, cY - dy);
            continue;
         }

         // A shared neighbour means this neighbour sits at a right angle
         // to the parent light, as seen from the current light.
         var positionedSharedNeighbours = sharedNeighbours.Where(lightCoords.ContainsKey).ToList();

         // If a shared neighbour is already positioned,
         // the neighbour is offset from the current light
         // the same way the shared light is offset from the parent light.
         if (positionedSharedNeighbours.Count > 0)
         {
            var (sX, sY) = lightCoords[positionedSharedNeighbours[0]];
            lightCoords[neighbourId] = (cX + (sX - pX), cY + (sY - pY));
            continue;
         }

         // no shared neighbour positioned yet (only happens when positioning the start light's neighbours).
         // this neighbour is at a right angle to the parent light, as seen from the current light,
         // but we can't tell which of the two sides it is on.
         // picking a side is a free choice (the mirror flip is resolved by Orientations later),
         // but if another neighbour already took side A, this one must go on side B.
         var (perpX, perpY) = (-dy, dx);
         // the two possible coordinates for the neighbour
         var possibleCoordA = (cX + perpX, cY + perpY);
         var possibleCoordB = (cX - perpX, cY - perpY);

         // check if any of the neighbours of the current light are already positioned at possibleCoordA
         // if so, position the neighbour at possibleCoordB, otherwise at possibleCoordA
         lightCoords[neighbourId] = idToNeighbourIds[currentLightId]
            .Any(id => lightCoords.TryGetValue(id, out var pos) && pos == possibleCoordA)
            ? possibleCoordB
            : possibleCoordA;
      }

      // recurse into each neighbour, with the current light as their parent
      foreach (var neighbourId in idToNeighbourIds[currentLightId])
         PositionNeighboursRecursive(
            neighbourId,
            currentLightId,
            idToNeighbourIds,
            lightCoords,
            visitedLightIds
         );
   }

   // the 8 possible orientations of a square,
   // each written as where the x axis (1,0) and the y axis (0,1) end up
   static readonly ((int x, int y) xAxis, (int x, int y) yAxis)[] Orientations =
   [
      ((1, 0), (0, 1)), // as is
      ((0, 1), (-1, 0)), // rotated 90
      ((-1, 0), (0, -1)), // rotated 180
      ((0, -1), (1, 0)), // rotated 270
      ((-1, 0), (0, 1)), // flipped
      ((0, 1), (1, 0)), // rotated 90 + flipped
      ((1, 0), (0, -1)), // rotated 180 + flipped
      ((0, -1), (-1, 0)), // rotated 270 + flipped
   ];

   // rotate/flip a coordinate into the given orientation
   static (int x, int y) Orient(
      (int x, int y) coord,
      ((int x, int y) xAxis, (int x, int y) yAxis) orientation
   ) =>
      (
         coord.x * orientation.xAxis.x + coord.y * orientation.yAxis.x,
         coord.x * orientation.xAxis.y + coord.y * orientation.yAxis.y
      );

   static (int x, int y) FindRealTargetCoord(
      Dictionary<int, (int x, int y)> relativeCoords,
      Dictionary<int, (int x, int y)> knownRealCoords,
      int targetId
   )
   {
      // our relative layout matches the real one up to a rotation/flip and a shift.
      // try each orientation, shift it so light 1 lands on its real spot,
      // and keep the one where lights 2 and 3 land on their real spots too
      foreach (var orientation in Orientations)
      {
         // get the relative coordinates of light 1 in the current orientation
         var (oX, oY) = Orient(relativeCoords[1], orientation);
         // calculate the delta between the real coordinates of light 1
         // and its relative coordinates in the current orientation
         var (dx, dy) = (knownRealCoords[1].x - oX, knownRealCoords[1].y - oY);

         // apply the orientation and delta to a light's relative coordinates
         (int x, int y) ToRealCoord(int lightId)
         {
            var (orientedX, orientedY) = Orient(relativeCoords[lightId], orientation);
            return (orientedX + dx, orientedY + dy);
         }

         // check if the real coordinates of lights 2 and 3 match their known real coordinates
         if (ToRealCoord(2) == knownRealCoords[2] && ToRealCoord(3) == knownRealCoords[3])
            // stop searching and return the real coordinates of the target light
            return ToRealCoord(targetId);
      }

      throw new Exception("no orientation found");
   }

   static void Print(Dictionary<int, HashSet<int>> graph) =>
      graph
         .ToList()
         .ForEach(pair => Console.WriteLine($"{pair.Key} -> {string.Join(",", pair.Value)}"));

   static List<string> ParseInput(string path) =>
      [.. File.ReadLines(path).TakeWhile(line => !string.IsNullOrWhiteSpace(line))];
}
