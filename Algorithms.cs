using System;
using System.Collections.Generic;
using System.Linq;

namespace Taxi
{
    public interface IDriverSelectionAlgorithm
    {
        List<Driver> FindNearestDrivers(Map map, Point orderPosition, int count = 5);
    }
    public class BruteForceAlgorithm : IDriverSelectionAlgorithm
    {
        public List<Driver> FindNearestDrivers(Map map, Point orderPosition, int count = 5)
        {
            return map.GetAllDrivers()
                .OrderBy(d => d.Position.SquaredDistanceTo(orderPosition))
                .Take(count)
                .ToList();
        }
    }
    public class GridPartitionAlgorithm : IDriverSelectionAlgorithm
    {
        private readonly int _cellSize;

        public GridPartitionAlgorithm(int cellSize = 10)
        {
            _cellSize = cellSize > 0 ? cellSize : throw new ArgumentException();
        }

        public List<Driver> FindNearestDrivers(Map map, Point orderPosition, int count = 5)
        {
            var drivers = map.GetAllDrivers();
            if (!drivers.Any()) return new List<Driver>();

            // Строим сетку
            var grid = new Dictionary<(int, int), List<Driver>>();
            foreach (var driver in drivers)
            {
                var cell = GetCell(driver.Position);
                if (!grid.ContainsKey(cell)) grid[cell] = new List<Driver>();
                grid[cell].Add(driver);
            }

            var targetCell = GetCell(orderPosition);
            var result = new List<Driver>();

            // Порядок обхода: центр, кольца вокруг (по спирали или BFS по соседним клеткам)
            var queue = new Queue<(int dx, int dy)>();
            var visited = new HashSet<(int, int)>();
            queue.Enqueue((0, 0));
            visited.Add(targetCell);

            while (queue.Count > 0 && result.Count < count)
            {
                var (dx, dy) = queue.Dequeue();
                var cell = (targetCell.Item1 + dx, targetCell.Item2 + dy);

                if (grid.TryGetValue(cell, out var driversInCell))
                {
                    result.AddRange(driversInCell
                        .OrderBy(d => d.Position.SquaredDistanceTo(orderPosition))
                        .Take(count - result.Count));
                }

                // Добавляем 8 соседей, если ещё не посещали
                if (result.Count < count)
                {
                    foreach (var (ndx, ndy) in new[] { (-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1) })
                    {
                        var neighbor = (cell.Item1 + ndx, cell.Item2 + ndy);
                        if (!visited.Contains(neighbor))
                        {
                            visited.Add(neighbor);
                            queue.Enqueue((dx + ndx, dy + ndy));
                        }
                    }
                }
            }

            // Если в ближайших клетках не хватило — фолбэк на полный перебор (на случай редкого распределения)
            if (result.Count < count)
            {
                var remaining = drivers.Except(result)
                    .OrderBy(d => d.Position.SquaredDistanceTo(orderPosition))
                    .Take(count - result.Count);
                result.AddRange(remaining);
            }

            return result.Take(count).ToList();
        }

        private (int, int) GetCell(Point p) => (p.X / _cellSize, p.Y / _cellSize);
    }
    public class QuadTree
    {
        private readonly Rectangle _boundary;
        private readonly int _capacity;
        private List<Driver> _drivers;
        private QuadTree _northWest, _northEast, _southWest, _southEast;
        private bool _divided;

        public QuadTree(Rectangle boundary, int capacity = 4)
        {
            _boundary = boundary;
            _capacity = capacity;
            _drivers = new List<Driver>();
        }

        public bool Insert(Driver driver)
        {
            if (!_boundary.Contains(driver.Position)) return false;

            if (_drivers.Count < _capacity && !_divided)
            {
                _drivers.Add(driver);
                return true;
            }

            if (!_divided)
            {
                Subdivide();
            }

            return _northWest.Insert(driver) ||
                   _northEast.Insert(driver) ||
                   _southWest.Insert(driver) ||
                   _southEast.Insert(driver);
        }

        private void Subdivide()
        {
            var x = _boundary.X;
            var y = _boundary.Y;
            var halfW = _boundary.Width / 2;
            var halfH = _boundary.Height / 2;

            _northWest = new QuadTree(new Rectangle(x, y, halfW, halfH), _capacity);
            _northEast = new QuadTree(new Rectangle(x + halfW, y, halfW, halfH), _capacity);
            _southWest = new QuadTree(new Rectangle(x, y + halfH, halfW, halfH), _capacity);
            _southEast = new QuadTree(new Rectangle(x + halfW, y + halfH, halfW, halfH), _capacity);

            _divided = true;

            // Перераспределить существующих водителей
            foreach (var driver in _drivers.ToList())
            {
                _drivers.Remove(driver);
                Insert(driver);
            }
        }

        public void QueryCircle(Point center, double radius, List<Driver> found)
        {
            var r2 = radius * radius;
            if (!_boundary.IntersectsCircle(center, radius)) return;

            foreach (var driver in _drivers)
            {
                if (driver.Position.SquaredDistanceTo(center) <= r2)
                    found.Add(driver);
            }

            if (_divided)
            {
                _northWest.QueryCircle(center, radius, found);
                _northEast.QueryCircle(center, radius, found);
                _southWest.QueryCircle(center, radius, found);
                _southEast.QueryCircle(center, radius, found);
            }
        }
    }

    // Помощники
    public struct Rectangle
    {
        public int X, Y, Width, Height;
        public Rectangle(int x, int y, int width, int height)
        {
            X = x; Y = y; Width = width; Height = height;
        }

        public bool Contains(Point p) =>
            p.X >= X && p.X < X + Width && p.Y >= Y && p.Y < Y + Height;

        // Оценка пересечения с окружностью (консервативная)
        public bool IntersectsCircle(Point center, double radius)
        {
            // Ближайшая точка прямоугольника к центру
            var dx = Math.Max(X - center.X, Math.Max(0, center.X - (X + Width)));
            var dy = Math.Max(Y - center.Y, Math.Max(0, center.Y - (Y + Height)));
            return dx * dx + dy * dy <= radius * radius;
        }
    }
    public class QuadTreeAlgorithm : IDriverSelectionAlgorithm
    {
        private readonly int _capacity;

        public QuadTreeAlgorithm(int capacity = 4)
        {
            _capacity = capacity;
        }

        public List<Driver> FindNearestDrivers(Map map, Point orderPosition, int count = 5)
        {
            var drivers = map.GetAllDrivers().ToList();
            if (!drivers.Any()) return new List<Driver>();

            var tree = new QuadTree(new Rectangle(0, 0, map.Width, map.Height), _capacity);
            foreach (var d in drivers) tree.Insert(d);

            // Ищем с увеличением радиуса, пока не наберём нужное число
            double radius = 1;
            var found = new List<Driver>();
            const double radiusStep = 5.0;

            while (found.Count < count && radius <= Math.Max(map.Width, map.Height) * 2)
            {
                found.Clear();
                tree.QueryCircle(orderPosition, radius, found);
                if (found.Count >= count) break;
                radius += radiusStep;
            }

            return found
                .OrderBy(d => d.Position.SquaredDistanceTo(orderPosition))
                .Take(count)
                .ToList();
        }
    }

}
