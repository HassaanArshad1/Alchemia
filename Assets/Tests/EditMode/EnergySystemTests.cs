using NUnit.Framework;
using Alchemia.Core;
using Alchemia.Meta;

namespace Alchemia.Tests
{
    /// <summary>
    /// Energy is the generator's only limit, so it is part of the core loop.
    /// Regen is tested by shifting GameClock forward (editor-only DebugAdvance).
    /// Intervals are long (120 s) so the few real milliseconds a test takes never matter.
    /// </summary>
    public class EnergySystemTests : AlchemiaTestBase
    {
        private const float Interval = 120f;
        private EnergySystem energy;

        [SetUp]
        public void SetUp()
        {
            energy = CreateEnergy(CreateEconomyConfig(regenCap: 50, intervalSeconds: Interval, startingEnergy: 50));
        }

        [Test]
        public void StartsAtStartingEnergy()
        {
            Assert.AreEqual(50, energy.Current);
            Assert.IsTrue(energy.IsRegenFull);
            Assert.AreEqual(0f, energy.SecondsUntilNextPoint());
        }

        [Test]
        public void TrySpend_ReducesEnergy()
        {
            Assert.IsTrue(energy.TrySpend(3));
            Assert.AreEqual(47, energy.Current);
        }

        [Test]
        public void TrySpend_MoreThanAvailableOrNegative_IsRefused()
        {
            Assert.IsFalse(energy.TrySpend(51));
            Assert.IsFalse(energy.TrySpend(-1));
            Assert.AreEqual(50, energy.Current);
        }

        [Test]
        public void HasEnergy_DoesNotSpend()
        {
            Assert.IsTrue(energy.HasEnergy(50));
            Assert.IsFalse(energy.HasEnergy(51));
            Assert.AreEqual(50, energy.Current);
        }

        [Test]
        public void OnEnergyChanged_FiresWithNewValue()
        {
            int last = -1;
            energy.OnEnergyChanged += e => last = e;
            energy.TrySpend(5);
            Assert.AreEqual(45, last);
        }

        [Test]
        public void Add_CanExceedRegenCap()
        {
            energy.Add(10);
            Assert.AreEqual(60, energy.Current);
        }

        [Test]
        public void RefillToCap_RaisesButNeverLowers()
        {
            energy.TrySpend(30);
            energy.RefillToCap();
            Assert.AreEqual(50, energy.Current);

            energy.Add(10);
            energy.RefillToCap();
            Assert.AreEqual(60, energy.Current);
        }

        [Test]
        public void Regen_GrantsOnePointPerIntervalAndKeepsPartialProgress()
        {
            energy.TrySpend(5); // 45, regen timer starts now
            GameClock.DebugAdvance(Interval * 3.5);

            energy.HasEnergy(0); // any query triggers catch-up
            Assert.AreEqual(48, energy.Current);
            Assert.That(energy.SecondsUntilNextPoint(), Is.EqualTo(Interval * 0.5f).Within(1f));
        }

        [Test]
        public void Regen_StopsAtCap()
        {
            energy.TrySpend(2);
            GameClock.DebugAdvance(Interval * 100);
            energy.HasEnergy(0);
            Assert.AreEqual(50, energy.Current);
            Assert.AreEqual(0f, energy.SecondsUntilNextPoint());
        }

        [Test]
        public void Regen_DoesNothingAboveCap()
        {
            energy.Add(10);
            GameClock.DebugAdvance(Interval * 10);
            energy.HasEnergy(0);
            Assert.AreEqual(60, energy.Current);
        }

        [Test]
        public void Regen_SpendingFromFull_StartsAFreshInterval()
        {
            // Sitting at the cap for a long time must not bank regen.
            GameClock.DebugAdvance(Interval * 10);
            energy.TrySpend(1);
            GameClock.DebugAdvance(Interval * 0.5);
            energy.HasEnergy(0);
            Assert.AreEqual(49, energy.Current);
        }

        [Test]
        public void Regen_ClockMovedBackwards_GrantsNothingThenResumes()
        {
            energy.TrySpend(5);
            GameClock.DebugAdvance(-1000);
            energy.HasEnergy(0);
            Assert.AreEqual(45, energy.Current);

            GameClock.DebugAdvance(Interval + 1);
            energy.HasEnergy(0);
            Assert.AreEqual(46, energy.Current);
        }

        [Test]
        public void RestoreState_CatchesUpOfflineRegen()
        {
            double fiveIntervalsAgo = GameClock.UnixSecondsNow - Interval * 5 - 1;
            energy.RestoreState(new EnergyState { energy = 10, regenAnchorUnix = fiveIntervalsAgo });
            Assert.AreEqual(15, energy.Current);
        }

        [Test]
        public void CaptureState_RoundTrips()
        {
            energy.TrySpend(7);
            EnergyState saved = energy.CaptureState();

            EnergySystem other = CreateEnergy(CreateEconomyConfig());
            other.RestoreState(saved);
            Assert.AreEqual(43, other.Current);
        }
    }
}
