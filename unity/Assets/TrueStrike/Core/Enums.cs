using System;

namespace TrueStrike.Core
{
    /// <summary>
    /// A guard or attack direction, always from the point of view of the fighter who owns it.
    /// An attacker's Right attack lands on the defender's Left, so the defender guards Left.
    /// </summary>
    public enum Dir : byte
    {
        High,
        Low,
        Left,
        Right,
    }

    /// <summary>Which shoulder the camera sits over. The blade is held on that side, which is the near side.</summary>
    public enum Stance : byte
    {
        Right,
        Left,
    }

    public enum FormId : byte
    {
        Heron,
        Tiger,
    }

    /// <summary>How an attack's blade travels, which decides what dodges it.</summary>
    public enum HitShape : byte
    {
        /// <summary>Straight down. Narrow, so a sidestep makes it miss.</summary>
        Vertical,
        /// <summary>Sweeps across. Wide, so it catches sidesteps.</summary>
        Horizontal,
        /// <summary>Straight forward. Narrow and long; any guard blocks it.</summary>
        Thrust,
        /// <summary>Sweeps at the legs. Wide, needs a low guard, and misses a fighter in the air.</summary>
        Low,
    }

    public enum MoveId : byte
    {
        None,
        Light,
        Heavy,
        Smash,
        Thrust,
        Lunge,
        Low,
        GuardBreak,
        JumpAttack,
        Riposte,
        Retaliate,
        Count,
    }

    public enum FighterAction : byte
    {
        Neutral,
        Attack,
        Dodge,
        Jump,
        StanceSwitch,
        Stagger,
        BlockStun,
        /// <summary>Caught by a guard break, with a short window to escape.</summary>
        Grabbed,
        /// <summary>Holding an opponent after a guard break connects.</summary>
        Holding,
    }

    public enum DodgeKind : byte
    {
        Back,
        SideLeft,
        SideRight,
    }

    public enum RoundPhase : byte
    {
        Countdown,
        Fighting,
        RoundOver,
        MatchOver,
    }

    [Flags]
    public enum InputButtons : ushort
    {
        None = 0,
        Light = 1 << 0,
        Heavy = 1 << 1,
        Thrust = 1 << 2,
        Parry = 1 << 3,
        Dodge = 1 << 4,
        Jump = 1 << 5,
        GuardBreak = 1 << 6,
        StanceSwitch = 1 << 7,

        /// <summary>Buttons that are remembered for a few frames if pressed while busy.</summary>
        Bufferable = Light | Heavy | Thrust | Dodge | Jump | GuardBreak | StanceSwitch,
    }

    public static class DirExtensions
    {
        /// <summary>The guard a defender needs to block an attack thrown in this direction.</summary>
        public static Dir GuardNeededAgainst(this Dir attackDir)
        {
            switch (attackDir)
            {
                case Dir.Left: return Dir.Right;
                case Dir.Right: return Dir.Left;
                default: return attackDir;
            }
        }

        public static Dir NearSide(this Stance stance)
        {
            return stance == Stance.Right ? Dir.Right : Dir.Left;
        }

        public static Dir OffSide(this Stance stance)
        {
            return stance == Stance.Right ? Dir.Left : Dir.Right;
        }

        public static Stance Flipped(this Stance stance)
        {
            return stance == Stance.Right ? Stance.Left : Stance.Right;
        }
    }
}
