using System.Collections.Generic;
using UnityEngine;

public static class CellRegistry
{
    private static readonly List<Cell> cells = new List<Cell>();

    public static IReadOnlyList<Cell> All => cells;

    public static int TotalCapacity
    {
        get
        {
            int total = 0;
            foreach (Cell cell in cells) total += cell.Capacity;
            return total;
        }
    }

    public static int FreeCapacity
    {
        get
        {
            int total = 0;
            foreach (Cell cell in cells) total += cell.FreeSpace;
            return total;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => cells.Clear();

    public static void Register(Cell cell)
    {
        if (cell != null && !cells.Contains(cell)) cells.Add(cell);
    }

    public static void Unregister(Cell cell) => cells.Remove(cell);

    public static Cell FindCellWithRoom()
    {
        List<Cell> partlyFilled = new List<Cell>();
        List<Cell> empty = new List<Cell>();

        foreach (Cell cell in cells)
        {
            if (!cell.HasRoom) continue;
            if (cell.Occupants.Count > 0) partlyFilled.Add(cell);
            else empty.Add(cell);
        }

        if (partlyFilled.Count > 0) return partlyFilled[Random.Range(0, partlyFilled.Count)];
        if (empty.Count > 0) return empty[Random.Range(0, empty.Count)];
        return null;
    }
}
