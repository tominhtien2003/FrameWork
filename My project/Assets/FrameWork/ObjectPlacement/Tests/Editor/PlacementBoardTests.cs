using NUnit.Framework;
using UnityEngine;

namespace FrameWork.Tests
{
    public sealed class PlacementBoardTests
    {
        [Test]
        public void RectangleMustFitAndCannotCoverABlockedCell()
        {
            var board = new PlacementBoard(4, 3);
            var size = new Vector2Int(2, 1);

            Assert.That(board.Check(new Vector2Int(2, 2), size), Is.EqualTo(PlacementStatus.Available));
            Assert.That(board.Check(new Vector2Int(3, 2), size), Is.EqualTo(PlacementStatus.OutsideBoard));
            Assert.That(board.Check(new Vector2Int(-1, 0), size), Is.EqualTo(PlacementStatus.OutsideBoard));
            Assert.That(board.TrySetBlocked(new Vector2Int(3, 2), true), Is.True);
            Assert.That(board.Check(new Vector2Int(2, 2), size), Is.EqualTo(PlacementStatus.Blocked));
            Assert.That(board.TryReserve(new Vector2Int(2, 2), size, out _), Is.False);
            Assert.That(board.Check(new Vector2Int(2, 2), Vector2Int.one), Is.EqualTo(PlacementStatus.Available));
        }

        [Test]
        public void ReleasingAnOldReservationPreservesTheNewOwner()
        {
            var board = new PlacementBoard(4, 3);
            var size = new Vector2Int(2, 2);
            Assert.That(board.TryReserve(Vector2Int.zero, size, out var first), Is.True);
            Assert.That(board.TryReserve(Vector2Int.one, size, out _), Is.False);
            Assert.That(board.TrySetBlocked(Vector2Int.one, true), Is.False);
            Assert.That(first.Release(), Is.True);
            Assert.That(board.TryReserve(Vector2Int.zero, size, out var second), Is.True);
            Assert.That(first.Release(), Is.False);
            Assert.That(board.Check(Vector2Int.one, Vector2Int.one), Is.EqualTo(PlacementStatus.Occupied));
            Assert.That(second.Release(), Is.True);
            Assert.That(board.Check(Vector2Int.zero, size), Is.EqualTo(PlacementStatus.Available));
        }
    }
}
