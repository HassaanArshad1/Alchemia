using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Alchemia.Board;
using Alchemia.Data;
using Alchemia.Generator;
using Alchemia.Meta;

namespace Alchemia.Tests
{
    public class GeneratorManagerTests : AlchemiaTestBase
    {
        private BoardManager board;
        private EnergySystem energy;
        private GeneratorManager generator;

        private readonly List<GenerateFailReason> failures = new List<GenerateFailReason>();
        private readonly List<(int x, int y, ItemData item)> generated = new List<(int, int, ItemData)>();
        private readonly List<int> completions = new List<int>();

        [SetUp]
        public void SetUp()
        {
            Random.InitState(12345); // deterministic rolls
            board = CreateBoard(7, 9);
            energy = CreateEnergy(CreateEconomyConfig(regenCap: 50, startingEnergy: 50));
            generator = CreateGeneratorManager(board, energy);

            failures.Clear();
            generated.Clear();
            completions.Clear();
            generator.OnGenerateFailed += r => failures.Add(r);
            generator.OnItemGenerated += (x, y, item) => generated.Add((x, y, item));
            generator.OnGenerationComplete += c => completions.Add(c);
        }

        private GeneratorManager CreateGeneratorManager(BoardManager b, EnergySystem e)
        {
            GeneratorManager g = Track(new GameObject("TestGenerator")).AddComponent<GeneratorManager>();
            var so = new SerializedObject(g);
            so.FindProperty("boardManager").objectReferenceValue = b;
            so.FindProperty("energySystem").objectReferenceValue = e;
            so.ApplyModifiedPropertiesWithoutUndo();
            return g;
        }

        // ---------- success ----------

        [Test]
        public void Generate_OnEmptyBoard_SpawnsWithinRangeAndSpendsFlatCost()
        {
            GeneratorData gen = CreateGeneratorData(min: 1, max: 3, energyCost: 2);

            for (int tap = 1; tap <= 10; tap++)
            {
                int emptyBefore = board.CountEmptyCells();
                Assert.IsTrue(generator.TryGenerate(gen), $"tap {tap}");
                int spawned = completions[completions.Count - 1];
                Assert.That(spawned, Is.InRange(1, 3));
                Assert.AreEqual(emptyBefore - spawned, board.CountEmptyCells());
                Assert.AreEqual(50 - 2 * tap, energy.Current, "cost is per tap, not per tile");
            }
            Assert.IsEmpty(failures);
        }

        [Test]
        public void Generate_EventsMatchWhatWasPlacedOnTheBoard()
        {
            GeneratorData gen = CreateGeneratorData();
            for (int i = 0; i < 5; i++) generator.TryGenerate(gen);

            int total = 0;
            foreach (int c in completions) total += c;
            Assert.AreEqual(total, generated.Count);
            Assert.AreEqual(63 - total, board.CountEmptyCells());
            foreach (var (x, y, item) in generated)
            {
                ItemData onBoard = board.GetCell(x, y).Item;
                Assert.AreEqual(item.chainId, onBoard.chainId);
                Assert.AreEqual(item.tier, onBoard.tier);
            }
        }

        [Test]
        public void Generate_OnlySpawnsConfiguredChainsAtTier1Or2()
        {
            GeneratorData gen = CreateGeneratorData(secondTierChance: 0.5f, chains: new[] { "a", "b" });
            for (int i = 0; i < 15; i++) generator.TryGenerate(gen);

            foreach (var (_, _, item) in generated)
            {
                Assert.That(item.chainId, Is.EqualTo("a").Or.EqualTo("b"));
                Assert.That(item.tier, Is.EqualTo(1).Or.EqualTo(2));
            }
            Assert.IsTrue(generated.Exists(g => g.item.tier == 1));
            Assert.IsTrue(generated.Exists(g => g.item.tier == 2));
        }

        [TestCase(0f, 1)]
        [TestCase(1f, 2)]
        public void Generate_SecondTierChance_Extremes(float chance, int expectedTier)
        {
            GeneratorData gen = CreateGeneratorData(secondTierChance: chance);
            for (int i = 0; i < 10; i++) generator.TryGenerate(gen);
            Assert.IsNotEmpty(generated);
            Assert.IsTrue(generated.TrueForAll(g => g.item.tier == expectedTier));
        }

        [Test]
        public void Generate_ChainWithOnlyTier1_IsValidWhenSecondTierChanceIsZero()
        {
            GeneratorData gen = CreateGeneratorData(secondTierChance: 0f, chains: new[] { "c" });
            Assert.IsTrue(generator.TryGenerate(gen));
            Assert.IsEmpty(failures);
        }

        [Test]
        public void Generate_NoCooldown_EveryTapSucceeds()
        {
            GeneratorData gen = CreateGeneratorData(min: 1, max: 1);
            for (int i = 0; i < 20; i++) Assert.IsTrue(generator.TryGenerate(gen), $"tap {i + 1}");
            Assert.AreEqual(20, completions.Count);
            Assert.AreEqual(30, energy.Current);
        }

        [Test]
        public void Generate_ZeroCost_WorksWithNoEnergy()
        {
            energy.TrySpend(50);
            Assert.IsTrue(generator.TryGenerate(CreateGeneratorData(energyCost: 0)));
            Assert.AreEqual(0, energy.Current);
        }

        // ---------- space-first rule ----------

        [Test]
        public void Generate_FewerFreeCellsThanMax_AlwaysSpawnsCappedToFreeCells()
        {
            GeneratorData gen = CreateGeneratorData(min: 1, max: 3, energyCost: 0);
            FillBoard(board, leaveFree: 2);
            var spawnCounts = new HashSet<int>();

            for (int tap = 0; tap < 100; tap++)
            {
                generated.Clear();
                Assert.IsTrue(generator.TryGenerate(gen), $"tap {tap + 1} failed with 2 free cells");
                int spawned = completions[completions.Count - 1];
                Assert.That(spawned, Is.InRange(1, 2));
                spawnCounts.Add(spawned);
                foreach (var (x, y, _) in generated) board.RemoveItem(x, y); // back to 2 free
            }
            Assert.IsEmpty(failures);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, spawnCounts, "should see both a capped and an uncapped roll");
        }

        [Test]
        public void Generate_FewerFreeCellsThanMin_FailsBoardFullWithoutSpending()
        {
            GeneratorData gen = CreateGeneratorData(min: 2, max: 3);
            FillBoard(board, leaveFree: 1);

            Assert.IsFalse(generator.TryGenerate(gen));
            CollectionAssert.AreEqual(new[] { GenerateFailReason.BoardFull }, failures);
            Assert.AreEqual(50, energy.Current);
            Assert.AreEqual(1, board.CountEmptyCells());
            Assert.IsEmpty(generated);
        }

        [Test]
        public void Generate_FullBoard_FailsBoardFullWithoutSpending()
        {
            FillBoard(board);
            Assert.IsFalse(generator.TryGenerate(CreateGeneratorData()));
            CollectionAssert.AreEqual(new[] { GenerateFailReason.BoardFull }, failures);
            Assert.AreEqual(50, energy.Current);
        }

        [Test]
        public void Generate_LastFreeCell_IsFilledThenBoardFull()
        {
            GeneratorData gen = CreateGeneratorData(min: 1, max: 3);
            FillBoard(board, leaveFree: 1);

            Assert.IsTrue(generator.TryGenerate(gen));
            Assert.AreEqual(0, board.CountEmptyCells());
            Assert.IsFalse(generator.TryGenerate(gen));
            Assert.AreEqual(GenerateFailReason.BoardFull, failures[0]);
            Assert.AreEqual(49, energy.Current);
        }

        // ---------- energy gate ----------

        [Test]
        public void Generate_NotEnoughEnergy_FailsNoEnergyAndBoardUnchanged()
        {
            energy.TrySpend(49); // 1 left
            GeneratorData gen = CreateGeneratorData(energyCost: 2);

            Assert.IsFalse(generator.TryGenerate(gen));
            CollectionAssert.AreEqual(new[] { GenerateFailReason.NoEnergy }, failures);
            Assert.AreEqual(1, energy.Current);
            Assert.AreEqual(63, board.CountEmptyCells());
        }

        [Test]
        public void Generate_EnergyIsCheckedBeforeSpace()
        {
            energy.TrySpend(50);
            FillBoard(board);
            generator.TryGenerate(CreateGeneratorData());
            CollectionAssert.AreEqual(new[] { GenerateFailReason.NoEnergy }, failures);
        }

        [Test]
        public void Generate_RunsOutOfEnergy_ExactlyAfterCapTaps()
        {
            GeneratorData gen = CreateGeneratorData(min: 1, max: 1);
            for (int i = 0; i < 50; i++) Assert.IsTrue(generator.TryGenerate(gen));
            Assert.IsFalse(generator.TryGenerate(gen));
            Assert.AreEqual(GenerateFailReason.NoEnergy, failures[0]);
            Assert.AreEqual(0, energy.Current);
        }

        // ---------- cooldown (kept for special generators) ----------

        [Test]
        public void Generate_WithCooldown_SecondTapFailsWithoutSpending()
        {
            GeneratorData gen = CreateGeneratorData();
            gen.cooldownSeconds = 60f;

            Assert.IsTrue(generator.TryGenerate(gen));
            int energyAfterFirst = energy.Current;
            Assert.IsFalse(generator.TryGenerate(gen));
            CollectionAssert.AreEqual(new[] { GenerateFailReason.OnCooldown }, failures);
            Assert.AreEqual(energyAfterFirst, energy.Current);
            Assert.IsFalse(generator.IsReady(gen.generatorId));
        }

        // ---------- invalid config ----------

        [TestCase("null")]
        [TestCase("emptyId")]
        [TestCase("noChains")]
        [TestCase("nullChains")]
        [TestCase("emptyChainEntry")]
        [TestCase("maxBelowMin")]
        [TestCase("minZero")]
        [TestCase("negativeCost")]
        [TestCase("unknownChain")]
        [TestCase("missingTier2")]
        public void Generate_InvalidConfig_FailsCleanlyWithoutSpending(string brokenCase)
        {
            GeneratorData gen = CreateGeneratorData(secondTierChance: 0.15f);
            switch (brokenCase)
            {
                case "null": gen = null; break;
                case "emptyId": gen.generatorId = ""; break;
                case "noChains": gen.possibleChainIds.Clear(); break;
                case "nullChains": gen.possibleChainIds = null; break;
                case "emptyChainEntry": gen.possibleChainIds.Add(""); break;
                case "maxBelowMin": gen.minSpawnCount = 3; gen.maxSpawnCount = 2; break;
                case "minZero": gen.minSpawnCount = 0; break;
                case "negativeCost": gen.energyCost = -1; break;
                case "unknownChain": gen.possibleChainIds.Add("zzz"); break;
                case "missingTier2": gen.possibleChainIds = new List<string> { "c" }; break; // c has no tier 2
            }

            LogAssert.Expect(LogType.Error, new Regex("GeneratorManager: cannot generate"));
            Assert.DoesNotThrow(() => Assert.IsFalse(generator.TryGenerate(gen)));
            CollectionAssert.AreEqual(new[] { GenerateFailReason.InvalidConfig }, failures);
            Assert.AreEqual(50, energy.Current);
            Assert.AreEqual(63, board.CountEmptyCells());
            Assert.IsEmpty(completions);
        }

        [Test]
        public void Generate_InvalidConfigIsCheckedBeforeEnergy()
        {
            energy.TrySpend(50);
            GeneratorData gen = CreateGeneratorData();
            gen.possibleChainIds.Clear();

            LogAssert.Expect(LogType.Error, new Regex("GeneratorManager: cannot generate"));
            generator.TryGenerate(gen);
            CollectionAssert.AreEqual(new[] { GenerateFailReason.InvalidConfig }, failures);
        }
    }
}
