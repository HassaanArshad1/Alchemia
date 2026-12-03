using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Alchemia.Board;

namespace Alchemia.Tests
{
    public class BoardManagerTests : AlchemiaTestBase
    {
        private BoardManager board;
        private readonly List<string> events = new List<string>();

        [SetUp]
        public void SetUp()
        {
            board = CreateBoard(4, 3);
            events.Clear();
            board.OnItemPlaced += (x, y, item) => events.Add($"placed {x},{y} {item.chainId}{item.tier}");
            board.OnItemRemoved += (x, y) => events.Add($"removed {x},{y}");
            board.OnItemMoved += (fx, fy, tx, ty) => events.Add($"moved {fx},{fy}->{tx},{ty}");
            board.OnItemsMerged += (x, y, item) => events.Add($"merged {x},{y} {item.chainId}{item.tier}");
            board.OnMaxTierCreated += (x, y, item) => events.Add($"maxtier {x},{y} {item.chainId}{item.tier}");
        }

        private void AssertItem(int x, int y, string chainId, int tier)
        {
            ItemData item = board.GetCell(x, y).Item;
            Assert.AreEqual(chainId, item.chainId, $"chain at ({x},{y})");
            Assert.AreEqual(tier, item.tier, $"tier at ({x},{y})");
        }

        // ---------- grid ----------

        [Test]
        public void NewBoard_IsEmptyWithConfiguredSize()
        {
            Assert.AreEqual(4, board.Width);
            Assert.AreEqual(3, board.Height);
            Assert.AreEqual(12, board.CountEmptyCells());
        }

        [Test]
        public void GridToWorld_WorldToGrid_RoundTrips()
        {
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                {
                    Assert.IsTrue(board.WorldToGrid(board.GridToWorld(x, y), out int gx, out int gy));
                    Assert.AreEqual((x, y), (gx, gy));
                }
        }

        [Test]
        public void WorldToGrid_OutsideBoard_ReturnsFalse()
        {
            Assert.IsFalse(board.WorldToGrid(board.GridToWorld(-1, 0), out _, out _));
            Assert.IsFalse(board.WorldToGrid(board.GridToWorld(0, board.Height), out _, out _));
        }

        // ---------- PlaceItem ----------

        [Test]
        public void PlaceItem_OnEmptyCell_PlacesAndRaisesEvent()
        {
            Assert.IsTrue(board.PlaceItem(1, 2, new ItemData("a", 1)));
            AssertItem(1, 2, "a", 1);
            CollectionAssert.AreEqual(new[] { "placed 1,2 a1" }, events);
        }

        [Test]
        public void PlaceItem_OnOccupiedCell_IsRefusedAndKeepsOriginal()
        {
            board.PlaceItem(0, 0, new ItemData("a", 1));
            events.Clear();

            Assert.IsFalse(board.PlaceItem(0, 0, new ItemData("b", 1)));
            AssertItem(0, 0, "a", 1);
            Assert.IsEmpty(events);
        }

        [Test]
        public void PlaceItem_OutOfBounds_IsRefused()
        {
            Assert.IsFalse(board.PlaceItem(-1, 0, new ItemData("a", 1)));
            Assert.IsFalse(board.PlaceItem(4, 0, new ItemData("a", 1)));
            Assert.IsFalse(board.PlaceItem(0, 3, new ItemData("a", 1)));
            Assert.IsEmpty(events);
        }

        [Test]
        public void PlaceItem_UnknownItem_IsRefused()
        {
            LogAssert.Expect(LogType.Warning, new Regex("refused to place unknown item 'zzz'"));
            Assert.IsFalse(board.PlaceItem(0, 0, new ItemData("zzz", 1)));

            LogAssert.Expect(LogType.Warning, new Regex("refused to place unknown item 'a' T9"));
            Assert.IsFalse(board.PlaceItem(0, 0, new ItemData("a", 9)));

            Assert.IsTrue(board.IsEmpty(0, 0));
            Assert.IsEmpty(events);
        }

        [Test]
        public void PlaceItem_EmptyItemData_IsRefused()
        {
            LogAssert.Expect(LogType.Warning, new Regex("refused to place unknown item"));
            Assert.IsFalse(board.PlaceItem(0, 0, ItemData.Empty));
            Assert.IsTrue(board.IsEmpty(0, 0));
        }

        // ---------- RemoveItem ----------

        [Test]
        public void RemoveItem_OnOccupiedCell_ClearsAndRaisesEvent()
        {
            board.PlaceItem(2, 1, new ItemData("a", 1));
            events.Clear();

            Assert.IsTrue(board.RemoveItem(2, 1));
            Assert.IsTrue(board.IsEmpty(2, 1));
            CollectionAssert.AreEqual(new[] { "removed 2,1" }, events);
        }

        [Test]
        public void RemoveItem_OnEmptyOrOutOfBoundsCell_ReturnsFalseWithoutEvent()
        {
            Assert.IsFalse(board.RemoveItem(0, 0));
            Assert.IsFalse(board.RemoveItem(-1, 5));
            Assert.IsEmpty(events);
        }

        // ---------- MoveItem ----------

        [Test]
        public void MoveItem_ToEmptyCell_Moves()
        {
            board.PlaceItem(0, 0, new ItemData("a", 2));
            events.Clear();

            Assert.IsTrue(board.MoveItem(0, 0, 3, 2));
            Assert.IsTrue(board.IsEmpty(0, 0));
            AssertItem(3, 2, "a", 2);
            CollectionAssert.AreEqual(new[] { "moved 0,0->3,2" }, events);
        }

        [Test]
        public void MoveItem_OntoOccupiedCell_Swaps()
        {
            board.PlaceItem(0, 0, new ItemData("a", 1));
            board.PlaceItem(1, 0, new ItemData("b", 2));
            events.Clear();

            Assert.IsTrue(board.MoveItem(0, 0, 1, 0));
            AssertItem(1, 0, "a", 1);
            AssertItem(0, 0, "b", 2);
            CollectionAssert.AreEqual(new[] { "moved 0,0->1,0" }, events);
        }

        [Test]
        public void MoveItem_FromEmptyOrOutOfBounds_ReturnsFalse()
        {
            Assert.IsFalse(board.MoveItem(0, 0, 1, 0));
            board.PlaceItem(0, 0, new ItemData("a", 1));
            events.Clear();
            Assert.IsFalse(board.MoveItem(0, 0, 9, 9));
            AssertItem(0, 0, "a", 1);
            Assert.IsEmpty(events);
        }

        // ---------- TryMerge ----------

        [Test]
        public void TryMerge_SameItems_ProducesNextTierAtTarget()
        {
            board.PlaceItem(0, 0, new ItemData("a", 1));
            board.PlaceItem(2, 1, new ItemData("a", 1));
            events.Clear();

            Assert.IsTrue(board.TryMerge(0, 0, 2, 1));
            Assert.IsTrue(board.IsEmpty(0, 0));
            AssertItem(2, 1, "a", 2);
            Assert.AreEqual(11, board.CountEmptyCells());
            CollectionAssert.AreEqual(
                new[] { "removed 0,0", "removed 2,1", "placed 2,1 a2", "merged 2,1 a2" }, events);
        }

        [Test]
        public void TryMerge_IntoTopTier_RaisesMaxTierCreatedAfterMerged()
        {
            board.PlaceItem(0, 0, new ItemData("a", 2));
            board.PlaceItem(1, 0, new ItemData("a", 2));
            events.Clear();

            Assert.IsTrue(board.TryMerge(0, 0, 1, 0));
            AssertItem(1, 0, "a", 3);
            Assert.AreEqual("merged 1,0 a3", events[events.Count - 2]);
            Assert.AreEqual("maxtier 1,0 a3", events[events.Count - 1]);
        }

        [Test]
        public void TryMerge_BelowTopTier_DoesNotRaiseMaxTierCreated()
        {
            board.PlaceItem(0, 0, new ItemData("a", 1));
            board.PlaceItem(1, 0, new ItemData("a", 1));
            board.TryMerge(0, 0, 1, 0);
            Assert.IsFalse(events.Exists(e => e.StartsWith("maxtier")));
        }

        [Test]
        public void TryMerge_TwoMaxTierItems_IsRefusedAndBoardUnchanged()
        {
            board.PlaceItem(0, 0, new ItemData("b", 2));
            board.PlaceItem(1, 0, new ItemData("b", 2));
            events.Clear();

            Assert.IsFalse(board.TryMerge(0, 0, 1, 0));
            AssertItem(0, 0, "b", 2);
            AssertItem(1, 0, "b", 2);
            Assert.IsEmpty(events);
        }

        [TestCase("a", 1, "b", 1, TestName = "TryMerge_DifferentChain_IsRefused")]
        [TestCase("a", 1, "a", 2, TestName = "TryMerge_DifferentTier_IsRefused")]
        public void TryMerge_DifferentItems_IsRefused(string chainA, int tierA, string chainB, int tierB)
        {
            board.PlaceItem(0, 0, new ItemData(chainA, tierA));
            board.PlaceItem(1, 0, new ItemData(chainB, tierB));
            events.Clear();

            Assert.IsFalse(board.TryMerge(0, 0, 1, 0));
            AssertItem(0, 0, chainA, tierA);
            AssertItem(1, 0, chainB, tierB);
            Assert.IsEmpty(events);
        }

        [Test]
        public void TryMerge_SameCellEmptyCellOrOutOfBounds_IsRefused()
        {
            board.PlaceItem(0, 0, new ItemData("a", 1));
            events.Clear();

            Assert.IsFalse(board.TryMerge(0, 0, 0, 0));
            Assert.IsFalse(board.TryMerge(0, 0, 1, 0));
            Assert.IsFalse(board.TryMerge(1, 0, 0, 0));
            Assert.IsFalse(board.TryMerge(0, 0, -1, 0));
            AssertItem(0, 0, "a", 1);
            Assert.IsEmpty(events);
        }

        [Test]
        public void TryMerge_UnknownItemsWrittenDirectlyToCells_IsRefusedWithoutThrowing()
        {
            // Simulates corrupted save data bypassing PlaceItem's checks.
            board.GetCell(0, 0).SetItem(new ItemData("zzz", 1));
            board.GetCell(1, 0).SetItem(new ItemData("zzz", 1));

            Assert.DoesNotThrow(() => Assert.IsFalse(board.TryMerge(0, 0, 1, 0)));
            Assert.IsEmpty(events);
        }

        [Test]
        public void MergeChain_UpToMaxTier_ThenRefusesFurtherMerge()
        {
            // 4x a1 -> 2x a2 -> 1x a3 (max)
            for (int x = 0; x < 4; x++) board.PlaceItem(x, 0, new ItemData("a", 1));
            Assert.IsTrue(board.TryMerge(0, 0, 1, 0));
            Assert.IsTrue(board.TryMerge(2, 0, 3, 0));
            Assert.IsTrue(board.TryMerge(1, 0, 3, 0));
            AssertItem(3, 0, "a", 3);
            Assert.AreEqual(11, board.CountEmptyCells());

            board.PlaceItem(0, 1, new ItemData("a", 3));
            Assert.IsFalse(board.TryMerge(0, 1, 3, 0));
        }

        // ---------- queries ----------

        [Test]
        public void TryGetEmptyCells_ReturnsBottomLeftFirstAndReportsShortfall()
        {
            board.PlaceItem(0, 0, new ItemData("a", 1));

            Assert.IsTrue(board.TryGetEmptyCells(3, out List<(int x, int y)> cells));
            CollectionAssert.AreEqual(new[] { (1, 0), (2, 0), (3, 0) }, cells);

            BoardManager small = CreateBoard(2, 1);
            small.PlaceItem(0, 0, new ItemData("a", 1));
            Assert.IsFalse(small.TryGetEmptyCells(2, out cells));
            Assert.AreEqual(1, cells.Count);
        }

        [Test]
        public void CountEmptyCells_TracksPlaceAndRemove()
        {
            FillBoard(board, leaveFree: 5);
            Assert.AreEqual(5, board.CountEmptyCells());
            board.RemoveItem(0, 0);
            Assert.AreEqual(6, board.CountEmptyCells());
        }

        [Test]
        public void TryFindItemOfType_FindsOnlyExactMatch()
        {
            board.PlaceItem(2, 1, new ItemData("a", 2));
            Assert.IsTrue(board.TryFindItemOfType("a", 2, out int x, out int y));
            Assert.AreEqual((2, 1), (x, y));
            Assert.IsFalse(board.TryFindItemOfType("a", 1, out _, out _));
        }

        [Test]
        public void IsKnownItem_ChecksRegistry()
        {
            Assert.IsTrue(board.IsKnownItem(new ItemData("a", 3)));
            Assert.IsFalse(board.IsKnownItem(new ItemData("a", 4)));
            Assert.IsFalse(board.IsKnownItem(new ItemData("zzz", 1)));
            Assert.IsFalse(board.IsKnownItem(ItemData.Empty));
        }
    }
}
