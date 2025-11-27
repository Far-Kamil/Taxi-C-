using System;
using System.Collections.Generic;

namespace Taxi
{
    public struct Point
    {
        public int X { get; }
        public int Y { get; }

        public Point(int x, int y)
        {
            X = x;
            Y = y;
        }

        // Квадрат евклидова расстояния 
        public long SquaredDistanceTo(Point other) =>
            (long)(X - other.X) * (X - other.X) + (long)(Y - other.Y) * (Y - other.Y);
    }
    public class Driver
    {
        public string Id { get; }
        public Point Position { get; set; }

        public Driver(string id, Point position)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Position = position;
        }
    }
    public class Map
    {
        public int Width { get; }
        public int Height { get; }

        // Храним всех водителей в Dictionary по Id
        private readonly Dictionary<string, Driver> _drivers = new Dictionary<string, Driver>();

        public Map(int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException();
            Width = width;
            Height = height;
        }

        public void AddOrUpdateDriver(string id, Point position)
        {
            if (position.X < 0 || position.X >= Width || position.Y < 0 || position.Y >= Height)
                throw new ArgumentException("Position out of bounds");

            _drivers[id] = new Driver(id, position);
        }

        public IReadOnlyCollection<Driver> GetAllDrivers() => _drivers.Values;
    }
}
