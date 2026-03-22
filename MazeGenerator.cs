using System;

namespace MazeGeneratorWpf;

/// <summary>
/// Генерация лабиринта алгоритмом рекурсивного поиска в глубину (Backtracker).
/// true = свободная клетка, false = стена.
/// </summary>
public class MazeGenerator
{
    private readonly int _width;
    private readonly int _height;
    private readonly bool[,] _grid;
    private readonly Random _random = new();

    public MazeGenerator(int width, int height)
    {
        _width = Math.Max(2, width);
        _height = Math.Max(2, height);
        _grid = new bool[_width, _height];
    }

    public bool[,] Generate()
    {
        // Изначально всё стены (false)
        for (var y = 0; y < _height; y++)
        for (var x = 0; x < _width; x++)
            _grid[x, y] = false;

        Carve(0, 0);

        // Гарантируем, что старт и финиш проходимы
        _grid[0, 0] = true;
        _grid[_width - 1, _height - 1] = true;

        return _grid;
    }

    private void Carve(int cx, int cy)
    {
        _grid[cx, cy] = true;

        var dirs = new (int dx, int dy)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        Shuffle(dirs);

        foreach (var (dx, dy) in dirs)
        {
            var nx = cx + dx * 2;
            var ny = cy + dy * 2;

            if (IsInside(nx, ny) && !_grid[nx, ny])
            {
                // Пробиваем стену между текущей и следующей клеткой
                var wx = cx + dx;
                var wy = cy + dy;
                _grid[wx, wy] = true;
                Carve(nx, ny);
            }
        }
    }

    private bool IsInside(int x, int y) => x >= 0 && y >= 0 && x < _width && y < _height;

    private void Shuffle((int dx, int dy)[] array)
    {
        for (var i = array.Length - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (array[i], array[j]) = (array[j], array[i]);
        }
    }
}

