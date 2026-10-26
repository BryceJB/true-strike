using System;
using System.Collections.Generic;
using TrueStrike.Core;
using Xunit;

namespace TrueStrike.Core.Tests
{
    /// <summary>
    /// Online play will only work if two machines fed the same inputs stay identical,
    /// and if a saved state can be restored and replayed. These tests guard both.
    /// </summary>
    public class DeterminismTests
    {
        static List<InputFrame[]> RandomInputs(int seed, int frames)
        {
            var rng = new Random(seed);
            var dirs = new[] { Dir.High, Dir.Low, Dir.Left, Dir.Right };
            var list = new List<InputFrame[]>();
            for (int i = 0; i < frames; i++)
            {
                var pair = new InputFrame[2];
                for (int p = 0; p < 2; p++)
                {
                    var input = new InputFrame
                    {
                        MoveX = (sbyte)rng.Next(-100, 101),
                        MoveY = (sbyte)rng.Next(-100, 101),
                        HasGuard = rng.Next(4) == 0,
                        Guard = dirs[rng.Next(4)],
                    };
                    if (rng.Next(6) == 0) input.Buttons = (InputButtons)(1 << rng.Next(8));
                    pair[p] = input;
                }
                list.Add(pair);
            }
            return list;
        }

        [Fact]
        public void SameInputsGiveTheSameMatch()
        {
            var inputs = RandomInputs(1234, 20000);
            var simA = new Simulation();
            var simB = new Simulation();
            var a = simA.CreateMatch(FormId.Heron, FormId.Tiger);
            var b = simB.CreateMatch(FormId.Heron, FormId.Tiger);

            foreach (var pair in inputs)
            {
                simA.Step(a, pair[0], pair[1]);
                simB.Step(b, pair[0], pair[1]);
                Assert.Equal(a.Checksum(), b.Checksum());
            }
        }

        [Fact]
        public void ARestoredSnapshotReplaysIdentically()
        {
            var inputs = RandomInputs(99, 6000);
            var sim = new Simulation();
            var live = sim.CreateMatch(FormId.Tiger, FormId.Heron);

            for (int i = 0; i < 3000; i++) sim.Step(live, inputs[i][0], inputs[i][1]);
            var snapshot = live.Clone();
            Assert.Equal(live.Checksum(), snapshot.Checksum());

            for (int i = 3000; i < 6000; i++) sim.Step(live, inputs[i][0], inputs[i][1]);
            for (int i = 3000; i < 6000; i++) sim.Step(snapshot, inputs[i][0], inputs[i][1]);

            Assert.Equal(live.Checksum(), snapshot.Checksum());
        }

        [Fact]
        public void RandomPlayActuallyExercisesTheRules()
        {
            var inputs = RandomInputs(7, 30000);
            var sim = new Simulation();
            var s = sim.CreateMatch(FormId.Heron, FormId.Tiger);
            var seen = new HashSet<MatchEventType>();
            foreach (var pair in inputs)
            {
                sim.Step(s, pair[0], pair[1]);
                foreach (var e in sim.Events) seen.Add(e.Type);
            }

            Assert.Contains(MatchEventType.AttackStarted, seen);
            Assert.Contains(MatchEventType.Dodge, seen);
            Assert.Contains(MatchEventType.RoundOver, seen);
        }
    }
}
