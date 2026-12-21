using System;
using System.Collections.Generic;

namespace EggRun.UnityPrototype
{
    internal static class GreenhouseLayout
    {
        private static readonly string[] Rows =
        {
            "#########",
            "#...G...#",
            "#.#.E.#.#",
            "#...#...#",
            "###.#+#.#",
            "#.......#",
            "#.#.#.#.#",
            "#...H...#",
            "#########"
        };

        internal const int Width = 9;
        internal const int Height = 9;
        internal const float CellSize = 3.5f;

        internal static int Home => FindMarker('H');
        internal static int Egg => FindMarker('E');
        internal static int Guardian => FindMarker('G');

        internal static int X(int cell) => cell % Width;
        internal static int Z(int cell) => cell / Width;
        internal static int Index(int x, int z) => z * Width + x;

        internal static char Kind(int cell) => Rows[Z(cell)][X(cell)];
        internal static bool BlocksGuardian(int cell) => Kind(cell) == '#' || Kind(cell) == '+';

        private static int FindMarker(char marker)
        {
            for (int z = 0; z < Height; z++)
            {
                int x = Rows[z].IndexOf(marker);
                if (x >= 0)
                    return Index(x, z);
            }

            throw new InvalidOperationException("Missing greenhouse marker.");
        }

        // Use four-neighbor routing so the guardian never cuts across a planter corner.
        internal static int NextStep(int from, int destination)
        {
            if (BlocksGuardian(from))
                return from;

            var parents = new int[Width * Height];
            Array.Fill(parents, -1);
            var frontier = new Queue<int>();
            frontier.Enqueue(from);
            parents[from] = from;

            int closest = from;
            while (frontier.Count > 0)
            {
                int cell = frontier.Dequeue();
                if (Distance(cell, destination) < Distance(closest, destination))
                    closest = cell;
                if (cell == destination)
                    break;

                int x = X(cell);
                int z = Z(cell);
                Visit(x - 1, z, cell, parents, frontier);
                Visit(x + 1, z, cell, parents, frontier);
                Visit(x, z - 1, cell, parents, frontier);
                Visit(x, z + 1, cell, parents, frontier);
            }

            while (closest != from && parents[closest] != from)
                closest = parents[closest];
            return closest;
        }

        private static int Distance(int a, int b) =>
            Math.Abs(X(a) - X(b)) + Math.Abs(Z(a) - Z(b));

        private static void Visit(int x, int z, int parent, int[] parents, Queue<int> frontier)
        {
            if (x < 0 || x >= Width || z < 0 || z >= Height)
                return;

            int next = Index(x, z);
            if (parents[next] >= 0 || BlocksGuardian(next))
                return;

            parents[next] = parent;
            frontier.Enqueue(next);
        }
    }
}
