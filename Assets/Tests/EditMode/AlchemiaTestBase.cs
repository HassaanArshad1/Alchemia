using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Alchemia.Board;
using Alchemia.Core;
using Alchemia.Data;
using Alchemia.Meta;

namespace Alchemia.Tests
{
    /// <summary>
    /// Builds real components and ScriptableObjects in memory (no scenes, no assets on disk).
    /// In EditMode, Unity does not call Awake on AddComponent, so tests call it explicitly
    /// after the private [SerializeField] fields are wired through SerializedObject.
    /// Everything created is destroyed in TearDown.
    /// </summary>
    public abstract class AlchemiaTestBase
    {
        private readonly List<Object> created = new List<Object>();

        // Test chains: "a" has 3 tiers, "b" has 2, "c" has only tier 1.
        protected ItemRegistry Registry;

        [SetUp]
        public void BaseSetUp()
        {
            GameClock.DebugReset();
            Registry = CreateRegistry(("a", 3), ("b", 2), ("c", 1));
        }

        [TearDown]
        public void BaseTearDown()
        {
            foreach (Object o in created)
                if (o != null) Object.DestroyImmediate(o);
            created.Clear();
            GameClock.DebugReset();
        }

        protected T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        // ---------- data ----------

        protected MergeItem CreateItem(string chainId, int tier)
        {
            MergeItem item = Track(ScriptableObject.CreateInstance<MergeItem>());
            var so = new SerializedObject(item);
            so.FindProperty("chainId").stringValue = chainId;
            so.FindProperty("tier").intValue = tier;
            so.FindProperty("displayName").stringValue = $"{chainId} {tier}";
            so.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        protected ItemRegistry CreateRegistry(params (string chainId, int maxTier)[] chains)
        {
            ItemRegistry registry = Track(ScriptableObject.CreateInstance<ItemRegistry>());
            var items = new List<MergeItem>();
            foreach (var (chainId, maxTier) in chains)
                for (int tier = 1; tier <= maxTier; tier++)
                    items.Add(CreateItem(chainId, tier));

            var so = new SerializedObject(registry);
            SerializedProperty list = so.FindProperty("items");
            list.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            CallPrivate(registry, "BuildLookup"); // OnEnable already built an empty lookup
            return registry;
        }

        protected EconomyConfig CreateEconomyConfig(int regenCap = 50, float intervalSeconds = 120f, int startingEnergy = 50)
        {
            EconomyConfig config = Track(ScriptableObject.CreateInstance<EconomyConfig>());
            config.energyRegenCap = regenCap;
            config.energyRegenIntervalSeconds = intervalSeconds;
            config.startingEnergy = startingEnergy;
            return config;
        }

        protected GeneratorData CreateGeneratorData(int min = 1, int max = 3, float secondTierChance = 0.15f,
                                                    int energyCost = 1, params string[] chains)
        {
            GeneratorData gen = Track(ScriptableObject.CreateInstance<GeneratorData>());
            gen.generatorId = "test_generator";
            gen.possibleChainIds = new List<string>(chains.Length > 0 ? chains : new[] { "a", "b" });
            gen.minSpawnCount = min;
            gen.maxSpawnCount = max;
            gen.secondTierChance = secondTierChance;
            gen.energyCost = energyCost;
            gen.cooldownSeconds = 0f;
            return gen;
        }

        // ---------- components ----------

        protected BoardManager CreateBoard(int width, int height)
        {
            BoardManager board = Track(new GameObject("TestBoard")).AddComponent<BoardManager>();
            var so = new SerializedObject(board);
            so.FindProperty("width").intValue = width;
            so.FindProperty("height").intValue = height;
            so.FindProperty("itemRegistry").objectReferenceValue = Registry;
            so.ApplyModifiedPropertiesWithoutUndo();
            CallPrivate(board, "Awake");
            return board;
        }

        protected EnergySystem CreateEnergy(EconomyConfig config)
        {
            EnergySystem energy = Track(new GameObject("TestEnergy")).AddComponent<EnergySystem>();
            var so = new SerializedObject(energy);
            so.FindProperty("config").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();
            CallPrivate(energy, "Awake");
            return energy;
        }

        // ---------- helpers ----------

        /// <summary>Fills the board with max-tier "b" items (never mergeable), leaving the last <paramref name="leaveFree"/> cells empty.</summary>
        protected static void FillBoard(BoardManager board, int leaveFree = 0)
        {
            int toFill = board.Width * board.Height - leaveFree;
            int filled = 0;
            for (int y = 0; y < board.Height && filled < toFill; y++)
                for (int x = 0; x < board.Width && filled < toFill; x++, filled++)
                    Assert.IsTrue(board.PlaceItem(x, y, new ItemData("b", 2)));
        }

        protected static void CallPrivate(object target, string method)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(info, $"{target.GetType().Name}.{method} not found");
            info.Invoke(target, null);
        }
    }
}
