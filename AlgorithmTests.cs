using NUnit.Framework;
using NUnit.Framework.Legacy;
using System.Linq;

namespace Taxi
{
    [TestFixture]
    public class AlgorithmTests
    {
        private Map _map;
        private Point _orderPos;

        [SetUp]
        public void Setup()
        {
            _map = new Map(100, 100);
            _orderPos = new Point(50, 50);

            // Добавим 20 водителей
            for (int i = 0; i < 20; i++)
            {
                _map.AddOrUpdateDriver($"D{i}", new Point(i * 3 % 100, i * 7 % 100));
            }
        }

        [Test]
        public void BruteForce_Returns5Nearest()
        {
            var algo = new BruteForceAlgorithm();
            var result = algo.FindNearestDrivers(_map, _orderPos, 5);
            Assert.That(result, Has.Count.EqualTo(5));
            Assert.That(result.Select(d => d.Id), Is.Unique);
        }

        [Test]
        public void GridPartition_Returns5Nearest()
        {
            var algo = new GridPartitionAlgorithm(10);
            var result = algo.FindNearestDrivers(_map, _orderPos, 5);
            Assert.That(result, Has.Count.EqualTo(5));
        }

        [Test]
        public void QuadTree_Returns5Nearest()
        {
            var algo = new QuadTreeAlgorithm(4);
            var result = algo.FindNearestDrivers(_map, _orderPos, 5);
            Assert.That(result, Has.Count.EqualTo(5));
        }

        [Test]
        public void AllAlgorithms_ReturnSameDrivers_ForSameInput()
        {
            var brute = new BruteForceAlgorithm().FindNearestDrivers(_map, _orderPos, 5)
                .OrderBy(d => d.Id).ToList();

            var grid = new GridPartitionAlgorithm(5).FindNearestDrivers(_map, _orderPos, 5)
                .OrderBy(d => d.Id).ToList();

            var quad = new QuadTreeAlgorithm().FindNearestDrivers(_map, _orderPos, 5)
                .OrderBy(d => d.Id).ToList();

            CollectionAssert.AreEqual(brute.Select(d => d.Id), grid.Select(d => d.Id));
            CollectionAssert.AreEqual(brute.Select(d => d.Id), quad.Select(d => d.Id));
        }

        [Test]
        public void NoDrivers_ReturnsEmpty()
        {
            var emptyMap = new Map(10, 10);
            var algo = new BruteForceAlgorithm();
            var result = algo.FindNearestDrivers(emptyMap, new Point(5, 5), 5);
            Assert.That(result, Is.Empty);
        }
    }
}
