using System.Collections.Generic;
using System.Linq;
using TrueStrike.Core;

namespace TrueStrike.Core.Tests
{
    /// <summary>Test helper: a match skipped straight to the fight, with a log of every event.</summary>
    sealed class Duel
    {
        public readonly Simulation Sim;
        public readonly MatchState S;
        public readonly List<MatchEvent> Log = new List<MatchEvent>();

        public Duel(FormId p1, FormId p2, int cleanHitsToWin = 1)
        {
            Sim = new Simulation(new MatchConfig { CleanHitsToWin = cleanHitsToWin });
            S = Sim.CreateMatch(p1, p2);
            WaitForFight();
        }

        public ref FighterState P(int i)
        {
            return ref S.Fighters[i];
        }

        public void WaitForFight()
        {
            for (int i = 0; i < 1000 && S.Phase != RoundPhase.Fighting; i++) Step();
        }

        /// <summary>Puts the fighters facing each other this far apart, centred on the arena.</summary>
        public void Place(int distanceMm)
        {
            P(0).Pos = new Vec2(0, -distanceMm / 2);
            P(1).Pos = new Vec2(0, distanceMm - distanceMm / 2);
            P(0).Facing = new Vec2(0, FixedMath.One);
            P(1).Facing = new Vec2(0, -FixedMath.One);
        }

        /// <summary>Sets a guard that has been held long enough to block from either side.</summary>
        public void HoldGuard(int i, Dir dir)
        {
            P(i).Guard = dir;
            P(i).GuardHeldFrames = 100;
        }

        public void Step(InputFrame p1 = default, InputFrame p2 = default)
        {
            Sim.Step(S, p1, p2);
            Log.AddRange(Sim.Events);
        }

        public void Idle(int frames)
        {
            for (int i = 0; i < frames; i++) Step();
        }

        public bool Saw(MatchEventType type)
        {
            return Log.Any(e => e.Type == type);
        }

        public bool Saw(MatchEventType type, int fighter)
        {
            return Log.Any(e => e.Type == type && e.Fighter == fighter);
        }

        public int Count(MatchEventType type)
        {
            return Log.Count(e => e.Type == type);
        }

        public static InputFrame Press(InputButtons buttons, int moveX = 0, int moveY = 0)
        {
            return new InputFrame { Buttons = buttons, MoveX = (sbyte)moveX, MoveY = (sbyte)moveY };
        }

        public static InputFrame Guard(Dir dir)
        {
            return new InputFrame { HasGuard = true, Guard = dir };
        }

        public static InputFrame GuardAndPress(Dir dir, InputButtons buttons)
        {
            return new InputFrame { HasGuard = true, Guard = dir, Buttons = buttons };
        }
    }
}
