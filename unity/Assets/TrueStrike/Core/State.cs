namespace TrueStrike.Core
{
    /// <summary>One frame of a player's input. Buttons are presses on this frame, not holds.</summary>
    public struct InputFrame
    {
        /// <summary>Strafe, -100 (left) to 100 (right).</summary>
        public sbyte MoveX;
        /// <summary>Walk, -100 (away from the opponent) to 100 (toward).</summary>
        public sbyte MoveY;

        public bool HasGuard;
        public Dir Guard;

        public InputButtons Buttons;

        public bool Pressed(InputButtons button)
        {
            return (Buttons & button) != 0;
        }
    }

    /// <summary>
    /// Everything about one fighter. It is a plain struct so a whole match can be copied
    /// in one step, which is what rollback netcode needs to rewind.
    /// </summary>
    public struct FighterState
    {
        public FormId Form;
        public Vec2 Pos;
        /// <summary>Unit vector toward the opponent, scaled by FixedMath.One.</summary>
        public Vec2 Facing;

        public Stance Stance;
        public Dir Guard;
        public int GuardHeldFrames;

        public FighterAction Action;
        public int ActionFrame;
        /// <summary>Length of the current stagger or block stun.</summary>
        public int StunFrames;

        // Current attack
        public MoveId Move;
        public Dir AttackDir;
        public Vec2 AttackFacing;
        public int AttackStartup;
        public int StringIndex;
        public bool Connected;

        public DodgeKind Dodge;

        public int Focus;
        public int Wounds;
        public int CleanHitsTaken;
        public bool LostRound;

        public int LastParryFrame;
        public int ParryCooldownUntil;
        public int RiposteUntil;
        public int RetaliateUntil;
        public bool TechPressed;

        public InputButtons Buffer;
        public int BufferAge;
    }

    public sealed class MatchState
    {
        public int Frame;
        public RoundPhase Phase;
        public int PhaseFrame;
        public int Round;
        public int RoundFrame;
        public readonly int[] Score = new int[2];
        /// <summary>Winner of the last round: 0 or 1, or -1 for a draw.</summary>
        public int LastRoundWinner = -1;
        public readonly FighterState[] Fighters = new FighterState[2];

        public MatchState Clone()
        {
            var copy = new MatchState
            {
                Frame = Frame,
                Phase = Phase,
                PhaseFrame = PhaseFrame,
                Round = Round,
                RoundFrame = RoundFrame,
                LastRoundWinner = LastRoundWinner,
            };
            copy.Score[0] = Score[0];
            copy.Score[1] = Score[1];
            copy.Fighters[0] = Fighters[0];
            copy.Fighters[1] = Fighters[1];
            return copy;
        }

        /// <summary>A hash of the whole state. Two machines with the same checksum are in sync.</summary>
        public uint Checksum()
        {
            uint h = 2166136261;
            h = Mix(h, Frame);
            h = Mix(h, (int)Phase);
            h = Mix(h, PhaseFrame);
            h = Mix(h, Round);
            h = Mix(h, RoundFrame);
            h = Mix(h, Score[0]);
            h = Mix(h, Score[1]);
            h = Mix(h, LastRoundWinner);
            for (int i = 0; i < 2; i++)
            {
                var f = Fighters[i];
                h = Mix(h, (int)f.Form);
                h = Mix(h, f.Pos.X);
                h = Mix(h, f.Pos.Z);
                h = Mix(h, f.Facing.X);
                h = Mix(h, f.Facing.Z);
                h = Mix(h, (int)f.Stance);
                h = Mix(h, (int)f.Guard);
                h = Mix(h, f.GuardHeldFrames);
                h = Mix(h, (int)f.Action);
                h = Mix(h, f.ActionFrame);
                h = Mix(h, f.StunFrames);
                h = Mix(h, (int)f.Move);
                h = Mix(h, (int)f.AttackDir);
                h = Mix(h, f.AttackFacing.X);
                h = Mix(h, f.AttackFacing.Z);
                h = Mix(h, f.AttackStartup);
                h = Mix(h, f.StringIndex);
                h = Mix(h, f.Connected ? 1 : 0);
                h = Mix(h, (int)f.Dodge);
                h = Mix(h, f.Focus);
                h = Mix(h, f.Wounds);
                h = Mix(h, f.CleanHitsTaken);
                h = Mix(h, f.LostRound ? 1 : 0);
                h = Mix(h, f.LastParryFrame);
                h = Mix(h, f.ParryCooldownUntil);
                h = Mix(h, f.RiposteUntil);
                h = Mix(h, f.RetaliateUntil);
                h = Mix(h, f.TechPressed ? 1 : 0);
                h = Mix(h, (int)f.Buffer);
                h = Mix(h, f.BufferAge);
            }
            return h;
        }

        static uint Mix(uint h, int v)
        {
            unchecked
            {
                h ^= (uint)v;
                h *= 16777619;
                return h;
            }
        }
    }

    public enum MatchEventType : byte
    {
        RoundStart,
        Fight,
        AttackStarted,
        Feint,
        Whiff,
        Block,
        BackBlock,
        Parry,
        CleanHit,
        Wound,
        Clash,
        GuardBreakConnect,
        GuardBreakTech,
        GuardBroken,
        Dodge,
        Jump,
        StanceSwitched,
        RoundOver,
        MatchOver,
    }

    /// <summary>Something that happened this frame, for animation, sound and the match log.</summary>
    public struct MatchEvent
    {
        public MatchEventType Type;
        /// <summary>The fighter who acted: the attacker for hits, blocks and parries, or -1.</summary>
        public int Fighter;
        /// <summary>The fighter on the receiving end, or -1.</summary>
        public int Target;
        public MoveId Move;

        public MatchEvent(MatchEventType type, int fighter, int target, MoveId move)
        {
            Type = type;
            Fighter = fighter;
            Target = target;
            Move = move;
        }

        public override string ToString()
        {
            return Fighter < 0 ? Type.ToString() : "P" + (Fighter + 1) + " " + Type + (Move != MoveId.None ? " (" + Move + ")" : "");
        }
    }
}
