using System.Collections.Generic;
using UnityEngine;

// =============================================================================
// LaserGrid
// Author: Hamitha Viyyapu
//
// Plain C# rules for the Level 5 reactor beam. The room floor is a grid of
// cells; some cells hold a diagonal mirror that is either "/" or "\".
// The beam enters a cell, bounces off any mirror there and keeps going until
// it leaves the grid. It powers the escape pod only when it leaves the
// receiver cell going up. Kept separate from MonoBehaviours so it can be tested.
// Grid y goes up (row 0 is the bottom row), like world space.
// =============================================================================
public sealed class LaserGrid
{
    public sealed class Result
    {
        public readonly List<Vector2Int> Cells = new List<Vector2Int>();
        public Vector2Int ExitDirection;     // direction the beam leaves the grid with
        public bool ReachesReceiver;
        public bool Looped;                  // only possible with a broken layout
    }

    public int        Columns      { get; }
    public int        Rows         { get; }
    public Vector2Int ReceiverCell { get; }

    public LaserGrid(int columns, int rows, Vector2Int receiverCell)
    {
        if (columns < 1 || rows < 1) throw new System.ArgumentException("The grid needs at least one cell.");
        Columns = columns;
        Rows = rows;
        ReceiverCell = receiverCell;
    }

    public bool Contains(Vector2Int cell) =>
        cell.x >= 0 && cell.x < Columns && cell.y >= 0 && cell.y < Rows;

    // "/" turns right into up and up into right; "\" turns right into down.
    public static Vector2Int Reflect(Vector2Int direction, bool slash) =>
        slash ? new Vector2Int(direction.y, direction.x)
              : new Vector2Int(-direction.y, -direction.x);

    // mirrors: cell -> true for "/", false for "\".
    public Result Trace(IReadOnlyDictionary<Vector2Int, bool> mirrors, Vector2Int entryCell, Vector2Int direction)
    {
        var result = new Result();
        var visited = new HashSet<(Vector2Int, Vector2Int)>();
        Vector2Int cell = entryCell;

        while (Contains(cell))
        {
            if (!visited.Add((cell, direction)))
            {
                result.Looped = true;
                return result;
            }

            result.Cells.Add(cell);
            if (mirrors != null && mirrors.TryGetValue(cell, out bool slash))
                direction = Reflect(direction, slash);

            Vector2Int next = cell + direction;
            if (!Contains(next))
            {
                result.ExitDirection = direction;
                result.ReachesReceiver = cell == ReceiverCell && direction == Vector2Int.up;
                return result;
            }
            cell = next;
        }
        return result;
    }
}
