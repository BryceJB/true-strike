namespace TrueStrike.Core
{
    /// <summary>
    /// Frame data for one move. All timings are in simulation frames at 60 per second,
    /// distances in millimetres, focus in thousandths of a point (1000 = 1 focus).
    /// </summary>
    public sealed class MoveDef
    {
        public MoveId Id;
        public string Name;

        public int Startup;
        public int Active;
        public int Recovery;

        /// <summary>Startup when this move is the second or third hit of a string.</summary>
        public int ChainStartup;

        public HitShape Shape;
        public int RangeMm;

        /// <summary>Distance travelled forward during startup.</summary>
        public int LungeMm;

        public bool IsHeavy;
        public bool Feintable;
        public bool IsGuardBreak;

        /// <summary>Moves with a fixed direction ignore the guard direction they were thrown from.</summary>
        public bool HasFixedDir;
        public Dir FixedDir;

        public int FocusCost;

        /// <summary>Focus the defender loses when blocking this move normally.</summary>
        public int BlockFocusDamage;

        public int TotalFrames { get { return Startup + Active + Recovery; } }
    }

    /// <summary>One fighting form: its moves and the ways it differs when defending.</summary>
    public sealed class FormDef
    {
        public FormId Id;
        public string Name;

        readonly MoveDef[] _moves = new MoveDef[(int)MoveId.Count];

        /// <summary>Last invulnerable frame of a dodge (invulnerability starts on frame 2).</summary>
        public int DodgeInvulnEnd;

        /// <summary>Extra frames a guard must be held before it works as a back block on the off side.</summary>
        public int BackBlockExtraFrames;

        /// <summary>Whether pressing stance switch during a sidestep flips stance for free.</summary>
        public bool StanceSwitchDuringSidestep;

        public MoveDef this[MoveId id]
        {
            get { return _moves[(int)id]; }
        }

        public bool Has(MoveId id)
        {
            return _moves[(int)id] != null;
        }

        public FormDef Add(MoveDef move)
        {
            if (move.ChainStartup == 0) move.ChainStartup = move.Startup;
            _moves[(int)move.Id] = move;
            return this;
        }
    }
}
