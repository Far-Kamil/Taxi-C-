using BenchmarkDotNet.Attributes;
using System;
using System.Collections.Generic;

namespace Taxi
{
    [MemoryDiagnoser]
    [RankColumn]
    public class DriverSelectionBenchmarks
    {
        private Map _smallMap;
        private Map _mediumMap;
        private Map _largeMap;
        private Point _order;

        [GlobalSetup]
        public void Setup()
        {
            _order = new Point(500, 500);

            _smallMap = new Map(1000, 1000);
            _mediumMap = new Map(2000, 2000);
            _largeMap = new Map(5000, 5000);

            // small: 100 drivers
            PopulateMap(_smallMap, 100);
            // medium: 1_000 drivers
            PopulateMap(_mediumMap, 1_000);
            // large: 10_000 drivers
            PopulateMap(_largeMap, 10_000);
        }

        private void PopulateMap(Map map, int count)
        {
            var rand = new Random(42);
            for (int i = 0; i < count; i++)
            {
                var x = rand.Next(0, map.Width);
                var y = rand.Next(0, map.Height);
                map.AddOrUpdateDriver($"D{i}", new Point(x, y));
            }
        }

        private readonly BruteForceAlgorithm _brute = new();
        private readonly GridPartitionAlgorithm _grid = new(20);
        private readonly QuadTreeAlgorithm _quad = new(8);

        [Benchmark]
        public List<Driver> BruteForce_Small() => _brute.FindNearestDrivers(_smallMap, _order, 5);

        [Benchmark]
        public List<Driver> GridPartition_Small() => _grid.FindNearestDrivers(_smallMap, _order, 5);

        [Benchmark]
        public List<Driver> QuadTree_Small() => _quad.FindNearestDrivers(_smallMap, _order, 5);

        [Benchmark]
        public List<Driver> BruteForce_Medium() => _brute.FindNearestDrivers(_mediumMap, _order, 5);

        [Benchmark]
        public List<Driver> GridPartition_Medium() => _grid.FindNearestDrivers(_mediumMap, _order, 5);

        [Benchmark]
        public List<Driver> QuadTree_Medium() => _quad.FindNearestDrivers(_mediumMap, _order, 5);

        [Benchmark]
        public List<Driver> BruteForce_Large() => _brute.FindNearestDrivers(_largeMap, _order, 5);

        [Benchmark]
        public List<Driver> GridPartition_Large() => _grid.FindNearestDrivers(_largeMap, _order, 5);

        [Benchmark]
        public List<Driver> QuadTree_Large() => _quad.FindNearestDrivers(_largeMap, _order, 5);
    }
}

