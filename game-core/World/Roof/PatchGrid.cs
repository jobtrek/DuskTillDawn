using System;
using System.Collections.Generic;

namespace DuskTillDawn.Core;

// Spots sit on a 3×2 grid of the glass or filter, so two patches or pieces never overlap.
public static class PatchGrid
{
    public const int Columns = 3;
    public const int Rows = 2;

    public static IReadOnlyList<(double X, double Y)> Spots(Random random, int count)
    {
        int[] cells = new int[Columns * Rows];
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = i;
        }

        random.Shuffle(cells);
        List<(double X, double Y)> spots = [];
        for (int i = 0; i < count; i++)
        {
            double x = (cells[i] % Columns + 0.5) / Columns;
            double y = (cells[i] / Columns + 0.5) / Rows;
            spots.Add((x, y));
        }

        return spots;
    }
}
