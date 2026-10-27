namespace TrueStrike.Core
{
    /// <summary>
    /// Shared combat numbers. These are starting values to tune in playtests.
    /// Frames are at 60 per second; distances in millimetres; focus in thousandths.
    /// </summary>
    public static class Tuning
    {
        public const int FramesPerSecond = 60;

        // Arena and movement
        public const int ArenaHalfSizeMm = 6000;
        public const int StartDistanceMm = 3000;
        public const int MinDistanceMm = 700;
        public const int WalkSpeedMm = 45;
        public const int StrafeSpeedMm = 40;
        public const int WoundedSpeedPercent = 70;

        // Hit geometry
        /// <summary>How far off the attack's line a vertical or thrust still hits.</summary>
        public const int NarrowHalfWidthMm = 450;
        /// <summary>How far to either side a horizontal or low sweep reaches, which is what catches sidesteps.</summary>
        public const int HorizontalHalfWidthMm = 1400;
        /// <summary>How far behind the attacker's shoulder line a horizontal still reaches.</summary>
        public const int HorizontalBehindMm = 200;

        // Guarding
        /// <summary>Frames a newly chosen guard direction takes to come up.</summary>
        public const int GuardSwitchFrames = 4;
        public const int ParryWindow = 8;
        public const int ParryCooldown = 20;
        public const int ParryStagger = 30;
        public const int LightBlockStun = 8;
        public const int HeavyBlockStun = 14;
        public const int BackBlockFocusMultiplier = 2;

        // Attacking
        public const int FeintLockFrames = 6;
        public const int ChainWindow = 12;
        public const int MaxStringLength = 3;
        public const int RiposteWindow = 20;
        public const int RetaliateWindow = 12;
        public const int ClashStagger = 12;
        public const int ClashPushbackMm = 300;

        // Guard break
        public const int GuardBreakTechWindow = 10;
        public const int GuardBreakStagger = 40;
        public const int TechPushbackMm = 500;

        // Dodging and jumping
        public const int DodgeFrames = 16;
        public const int DodgeDistanceMm = 1000;
        public const int DodgeInvulnStart = 2;
        public const int JumpFrames = 24;
        public const int JumpAirStart = 4;
        public const int JumpAirEnd = 16;
        public const int JumpAttackEarliest = 2;
        public const int JumpAttackLatest = 12;
        /// <summary>A jump attack keeps the fighter airborne for its first frames.</summary>
        public const int JumpAttackAirFrames = 8;
        public const int StanceSwitchFrames = 8;

        // Getting hit
        public const int WoundStagger = 20;
        public const int CleanHitStagger = 24;
        public const int WoundsToLoseRound = 2;

        // Focus
        public const int FocusMax = 100000;
        public const int FocusRegenPerFrame = 333;
        public const int DodgeFocusCost = 15000;
        public const int JumpFocusCost = 10000;
        public const int FeintFocusCost = 15000;

        // Input
        public const int InputBufferFrames = 6;

        // Rounds
        public const int CountdownFrames = 90;
        public const int RoundOverFrames = 120;
        public const int RoundTimeLimitFrames = 60 * FramesPerSecond;
    }

    public sealed class MatchConfig
    {
        /// <summary>Clean hits to the head or body that end a round. The prototype tests 1 and 2.</summary>
        public int CleanHitsToWin = 1;
        public int RoundsToWin = 3;
    }
}
