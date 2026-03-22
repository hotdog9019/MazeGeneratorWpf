using System.Collections.Generic;

namespace MazeGeneratorWpf;

/// <summary>
/// Поиск пути простым BFS по клеткам.
/// </summary>
public class PathFinder
{
    public List<(int x, int y)>? FindPath(bool[,] maze, (int x, int y) start, (int x, int y) goal)
    {
        var width = maze.GetLength(0);
        var height = maze.GetLength(1);

        var visited = new bool[width, height];
        var queue = new Queue<(int x, int y)>();
        var parents = new (int x, int y)?[width, height];

        if (!InBounds(start.x, start.y, width, height) || !InBounds(goal.x, goal.y, width, height))
            return null;

        if (!maze[start.x, start.y] || !maze[goal.x, goal.y])
            return null;

        queue.Enqueue(start);
        visited[start.x, start.y] = true;

        var dirs = new (int dx, int dy)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };

        while (queue.Count > 0)
        {
            var (cx, cy) = queue.Dequeue();

            if (cx == goal.x && cy == goal.y)
                return BuildPath(parents, start, goal);

            foreach (var (dx, dy) in dirs)
            {
                var nx = cx + dx;
                var ny = cy + dy;

                if (!InBounds(nx, ny, width, height))
                    continue;

                if (visited[nx, ny] || !maze[nx, ny])
                    continue;

                visited[nx, ny] = true;
                parents[nx, ny] = (cx, cy);
                queue.Enqueue((nx, ny));
            }
        }

        return null;
    }

    private static bool InBounds(int x, int y, int width, int height) =>
        x >= 0 && y >= 0 && x < width && y < height;

    private static List<(int x, int y)> BuildPath((int x, int y)?[,] parents, (int x, int y) start, (int x, int y) goal)
    {
        var path = new List<(int x, int y)>();
        var current = goal;

        while (!(current.x == start.x && current.y == start.y))
        {
            path.Add(current);
            var parent = parents[current.x, current.y];
            if (parent is null)
                break;
            current = parent.Value;
        }

        path.Add(start);
        path.Reverse();
        return path;
    }
}

