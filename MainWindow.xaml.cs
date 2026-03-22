using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MazeGeneratorWpf;

public partial class MainWindow : Window
{
    private bool[,]? _maze;
    private int _width;
    private int _height;
    private const int CellSize = 20;
    private bool _isAnimating;

    // Статистика: ключ = "WxH", значение = (удачных, неудачных)
    private Dictionary<string, (int Success, int Fail)> _stats = new();
    private readonly string _statsFilePath = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MazeGeneratorWpf", "stats.json");

    public MainWindow()
    {
        InitializeComponent();
        LoadStats();
        UpdateStatsDisplay();
    }

    // ─── Генерация ────────────────────────────────────────────────────────────

    private void GenerateButton_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(WidthTextBox.Text, out _width) || _width <= 0 ||
            !int.TryParse(HeightTextBox.Text, out _height) || _height <= 0)
        {
            MessageBox.Show("Введите корректные размеры лабиринта (целые числа > 0).");
            return;
        }

        var generator = new MazeGenerator(_width, _height);
        _maze = generator.Generate();
        PreviewLabel.Text = $"Превью лабиринта  {_width}×{_height}";
        DrawMaze();
    }

    // ─── Поиск пути ───────────────────────────────────────────────────────────

    private async void FindPathButton_Click(object sender, RoutedEventArgs e)
    {
        if (_maze is null)
        {
            MessageBox.Show("Сначала сгенерируйте лабиринт.");
            return;
        }

        if (_isAnimating)
            return;

        await AnimateSearchAsync();
    }

    private async Task AnimateSearchAsync()
    {
        if (_maze is null)
            return;

        _isAnimating = true;
        GenerateButton.IsEnabled = false;
        FindPathButton.IsEnabled = false;

        try
        {
            var start = (x: 0, y: 0);
            var goal  = (x: _width - 1, y: _height - 1);

            if (!_maze[start.x, start.y] || !_maze[goal.x, goal.y])
            {
                MessageBox.Show("Старт или финиш находятся в стене. Попробуйте сгенерировать лабиринт ещё раз.");
                return;
            }

            var visited    = new HashSet<(int x, int y)>();
            var frontierSet = new HashSet<(int x, int y)>();
            var queue      = new Queue<(int x, int y)>();
            var parents    = new (int x, int y)?[_width, _height];
            var dirs       = new (int dx, int dy)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };

            queue.Enqueue(start);
            frontierSet.Add(start);

            var found = false;

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                frontierSet.Remove(current);
                visited.Add(current);

                DrawMaze(visited, frontierSet);
                await Task.Delay(40);

                if (current == goal)
                {
                    found = true;
                    break;
                }

                foreach (var (dx, dy) in dirs)
                {
                    var nx = current.x + dx;
                    var ny = current.y + dy;

                    if (nx < 0 || ny < 0 || nx >= _width || ny >= _height)
                        continue;
                    if (!_maze[nx, ny])
                        continue;
                    if (visited.Contains((nx, ny)) || frontierSet.Contains((nx, ny)))
                        continue;

                    parents[nx, ny] = current;
                    queue.Enqueue((nx, ny));
                    frontierSet.Add((nx, ny));
                }
            }

            // ── Записываем статистику ──────────────────────────────────────
            var key = $"{_width}×{_height}";
            _stats.TryGetValue(key, out var prev);
            _stats[key] = found
                ? (prev.Success + 1, prev.Fail)
                : (prev.Success, prev.Fail + 1);
            SaveStats();
            UpdateStatsDisplay();

            if (!found)
            {
                DrawMaze(visited, frontierSet);
                MessageBox.Show("Путь не найден.");
                return;
            }

            // ── Анимируем путь (змейка растёт, потом уползает) ────────────
            var fullPath = BuildPath(parents, start, goal);
            var currentPath = new List<(int x, int y)>();

            foreach (var step in fullPath)
            {
                currentPath.Add(step);
                DrawMaze(visited, frontierSet, currentPath);
                await Task.Delay(50);
            }

            for (var tail = 0; tail < fullPath.Count; tail++)
            {
                var visible = fullPath.GetRange(tail, fullPath.Count - tail);
                DrawMaze(visited, frontierSet, visible);
                await Task.Delay(50);
            }

            DrawMaze(visited, frontierSet);
        }
        finally
        {
            _isAnimating = false;
            GenerateButton.IsEnabled = true;
            FindPathButton.IsEnabled = true;
        }
    }

    // ─── Отрисовка ────────────────────────────────────────────────────────────

    private void DrawMaze(
        HashSet<(int x, int y)>? visited  = null,
        HashSet<(int x, int y)>? frontier = null,
        List<(int x, int y)>?    snake    = null)
    {
        if (_maze is null)
            return;

        MazeCanvas.Children.Clear();
        MazeCanvas.Width  = _width  * CellSize;
        MazeCanvas.Height = _height * CellSize;

        const int cornerRadius = 3; // мягкие, не режущие глаза углы

        var start = (x: 0, y: 0);
        var goal  = (x: _width - 1, y: _height - 1);

        for (var y = 0; y < _height; y++)
        {
            for (var x = 0; x < _width; x++)
            {
                // Стены — только фон канваса (не рисуем прямоугольник)
                if (!_maze[x, y])
                    continue;

                Brush fill;

                if ((x, y) == start)
                    fill = new SolidColorBrush(Color.FromRgb(16, 185, 129));  // изумрудный
                else if ((x, y) == goal)
                    fill = new SolidColorBrush(Color.FromRgb(139, 92, 246)); // фиолетовый
                else if (frontier is not null && frontier.Contains((x, y)))
                    fill = new SolidColorBrush(Color.FromRgb(217, 119, 6));  // янтарный
                else if (visited is not null && visited.Contains((x, y)))
                    fill = new SolidColorBrush(Color.FromRgb(37, 99, 235));  // синий
                else
                    fill = new SolidColorBrush(Color.FromRgb(30, 41, 59));   // коридор

                var rect = new Rectangle
                {
                    Width   = CellSize - 1,
                    Height  = CellSize - 1,
                    Fill    = fill,
                    RadiusX = cornerRadius,
                    RadiusY = cornerRadius
                };

                Canvas.SetLeft(rect, x * CellSize + 0.5);
                Canvas.SetTop(rect, y * CellSize + 0.5);
                MazeCanvas.Children.Add(rect);
            }
        }

        // Линия пути (змейка)
        if (snake is not null && snake.Count > 1)
        {
            var polyline = new Polyline
            {
                StrokeThickness  = CellSize * 0.45,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap   = PenLineCap.Round,
                StrokeLineJoin     = PenLineJoin.Round,
                Stroke = new LinearGradientBrush(
                    Color.FromRgb(34, 197, 94),
                    Color.FromRgb(52, 211, 153),
                    new Point(0, 0), new Point(1, 1))
            };

            foreach (var (px, py) in snake)
                polyline.Points.Add(new Point(
                    px * CellSize + CellSize / 2.0,
                    py * CellSize + CellSize / 2.0));

            MazeCanvas.Children.Add(polyline);
        }
    }

    private static List<(int x, int y)> BuildPath(
        (int x, int y)?[,] parents,
        (int x, int y) start,
        (int x, int y) goal)
    {
        var path    = new List<(int x, int y)>();
        var current = goal;

        while (!current.Equals(start))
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

    // ─── Статистика ───────────────────────────────────────────────────────────

    private void ClearStatsButton_Click(object sender, RoutedEventArgs e)
    {
        _stats.Clear();
        SaveStats();
        UpdateStatsDisplay();
    }

    private void UpdateStatsDisplay()
    {
        StatsPanel.Children.Clear();

        if (_stats.Count == 0)
        {
            StatsPanel.Children.Add(new TextBlock
            {
                Text       = "Нет данных. Найдите путь в лабиринте.",
                Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                FontSize   = 11,
                TextWrapping = TextWrapping.Wrap
            });
            return;
        }

        foreach (var (key, (success, fail)) in _stats.OrderBy(k => k.Key))
            StatsPanel.Children.Add(BuildStatEntry(key, success, fail));
    }

    private static UIElement BuildStatEntry(string dimension, int success, int fail)
    {
        var total      = success + fail;
        var winRate    = total > 0 ? (int)Math.Round(100.0 * success / total) : 0;

        var outer = new Border
        {
            Background   = new SolidColorBrush(Color.FromRgb(17, 24, 39)),
            CornerRadius = new CornerRadius(7),
            Padding      = new Thickness(10, 8, 10, 8),
            Margin       = new Thickness(0, 0, 0, 5)
        };

        var sp = new StackPanel();

        // Строка: размерность + бейджи
        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dimLabel = new TextBlock
        {
            Text               = dimension,
            Foreground         = new SolidColorBrush(Color.FromRgb(243, 244, 246)),
            FontSize           = 13,
            FontWeight         = FontWeights.SemiBold,
            VerticalAlignment  = VerticalAlignment.Center
        };
        Grid.SetColumn(dimLabel, 0);

        var okBadge = MakeBadge($"✓ {success}",
            Color.FromRgb(16, 185, 129), Color.FromRgb(6, 30, 20));
        Grid.SetColumn(okBadge, 1);

        var failBadge = MakeBadge($"✗ {fail}",
            Color.FromRgb(239, 68, 68), Color.FromRgb(40, 8, 8));
        Grid.SetColumn(failBadge, 2);

        row.Children.Add(dimLabel);
        row.Children.Add(okBadge);
        row.Children.Add(failBadge);
        sp.Children.Add(row);

        // Прогресс-бар
        if (total > 0)
        {
            var barBg = new Border
            {
                Background   = new SolidColorBrush(Color.FromRgb(31, 41, 55)),
                CornerRadius = new CornerRadius(3),
                Height       = 4,
                Margin       = new Thickness(0, 6, 0, 2)
            };
            var barFill = new Border
            {
                Background   = new SolidColorBrush(Color.FromRgb(16, 185, 129)),
                CornerRadius = new CornerRadius(3),
                Height       = 4,
                HorizontalAlignment = HorizontalAlignment.Left,
                Width        = (238.0 * winRate / 100.0) // ширина панели ~238
            };
            barBg.Child = barFill;
            sp.Children.Add(barBg);

            sp.Children.Add(new TextBlock
            {
                Text       = $"{total} попыток · {winRate}% успех",
                Foreground = new SolidColorBrush(Color.FromRgb(107, 114, 128)),
                FontSize   = 10
            });
        }

        outer.Child = sp;
        return outer;
    }

    private static Border MakeBadge(string text, Color fg, Color bg)
    {
        return new Border
        {
            Background   = new SolidColorBrush(bg),
            CornerRadius = new CornerRadius(4),
            Padding      = new Thickness(6, 2, 6, 2),
            Margin       = new Thickness(4, 0, 0, 0),
            Child        = new TextBlock
            {
                Text              = text,
                Foreground        = new SolidColorBrush(fg),
                FontSize          = 11,
                FontWeight        = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
    }

    // ─── Персистентность ──────────────────────────────────────────────────────

    private void LoadStats()
    {
        try
        {
            if (!File.Exists(_statsFilePath))
                return;

            var json = File.ReadAllText(_statsFilePath);
            var raw  = JsonSerializer.Deserialize<Dictionary<string, int[]>>(json);
            if (raw is null)
                return;

            foreach (var (key, arr) in raw)
                if (arr.Length == 2)
                    _stats[key] = (arr[0], arr[1]);
        }
        catch { /* игнорируем ошибки чтения */ }
    }

    private void SaveStats()
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(_statsFilePath)!);
            var raw  = _stats.ToDictionary(k => k.Key, v => new[] { v.Value.Success, v.Value.Fail });
            var json = JsonSerializer.Serialize(raw, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_statsFilePath, json);
        }
        catch { /* игнорируем ошибки записи */ }
    }
}
