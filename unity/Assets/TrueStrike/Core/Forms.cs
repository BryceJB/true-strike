namespace TrueStrike.Core
{
    /// <summary>
    /// The prototype's two forms. Startup frames are slower than the first draft of the plan
    /// so a defender has time to see the attack's direction and react (about 300 ms for a light).
    /// </summary>
    public static class Forms
    {
        public static readonly FormDef Heron = BuildHeron();
        public static readonly FormDef Tiger = BuildTiger();

        public static FormDef Get(FormId id)
        {
            return id == FormId.Heron ? Heron : Tiger;
        }

        /// <summary>Speed, reach and precise counters. Based on Makashi.</summary>
        static FormDef BuildHeron()
        {
            var form = new FormDef
            {
                Id = FormId.Heron,
                Name = "Heron",
                DodgeInvulnEnd = 9,
                BackBlockExtraFrames = 6,
                StanceSwitchDuringSidestep = true,
            };
            form.Add(new MoveDef { Id = MoveId.Light, Name = "Light cut", Startup = 18, Active = 3, Recovery = 12, ChainStartup = 16, Shape = HitShape.Horizontal, RangeMm = 1600, FocusCost = 10000, BlockFocusDamage = 5000 });
            form.Add(new MoveDef { Id = MoveId.Heavy, Name = "Heavy cut", Startup = 30, Active = 4, Recovery = 22, Shape = HitShape.Horizontal, RangeMm = 1800, IsHeavy = true, Feintable = true, FocusCost = 20000, BlockFocusDamage = 15000 });
            form.Add(new MoveDef { Id = MoveId.Thrust, Name = "Thrust", Startup = 16, Active = 3, Recovery = 16, ChainStartup = 14, Shape = HitShape.Thrust, RangeMm = 2300, HasFixedDir = true, FixedDir = Dir.High, FocusCost = 10000, BlockFocusDamage = 8000 });
            form.Add(new MoveDef { Id = MoveId.Lunge, Name = "Lunge thrust", Startup = 24, Active = 4, Recovery = 26, Shape = HitShape.Thrust, RangeMm = 2300, LungeMm = 800, HasFixedDir = true, FixedDir = Dir.High, FocusCost = 15000, BlockFocusDamage = 10000 });
            form.Add(new MoveDef { Id = MoveId.Low, Name = "Low cut", Startup = 20, Active = 3, Recovery = 16, Shape = HitShape.Low, RangeMm = 1600, HasFixedDir = true, FixedDir = Dir.Low, FocusCost = 10000, BlockFocusDamage = 5000 });
            form.Add(new MoveDef { Id = MoveId.GuardBreak, Name = "Guard break", Startup = 12, Active = 3, Recovery = 24, RangeMm = 1200, IsGuardBreak = true, FocusCost = 10000 });
            form.Add(new MoveDef { Id = MoveId.JumpAttack, Name = "Jump attack", Startup = 14, Active = 4, Recovery = 16, Shape = HitShape.Vertical, RangeMm = 1700, HasFixedDir = true, FixedDir = Dir.High, FocusCost = 15000, BlockFocusDamage = 10000 });
            form.Add(new MoveDef { Id = MoveId.Riposte, Name = "Riposte", Startup = 8, Active = 3, Recovery = 14, Shape = HitShape.Thrust, RangeMm = 2000, HasFixedDir = true, FixedDir = Dir.High, FocusCost = 5000, BlockFocusDamage = 5000 });
            return form;
        }

        /// <summary>Power and pressure that punishes blocking. Based on Shien and Djem So.</summary>
        static FormDef BuildTiger()
        {
            var form = new FormDef
            {
                Id = FormId.Tiger,
                Name = "Tiger",
                DodgeInvulnEnd = 7,
                BackBlockExtraFrames = 9,
                StanceSwitchDuringSidestep = false,
            };
            form.Add(new MoveDef { Id = MoveId.Light, Name = "Light cut", Startup = 21, Active = 4, Recovery = 15, Shape = HitShape.Horizontal, RangeMm = 1700, FocusCost = 10000, BlockFocusDamage = 6000 });
            form.Add(new MoveDef { Id = MoveId.Heavy, Name = "Heavy cut", Startup = 34, Active = 5, Recovery = 26, ChainStartup = 28, Shape = HitShape.Horizontal, RangeMm = 1900, IsHeavy = true, Feintable = true, FocusCost = 20000, BlockFocusDamage = 30000 });
            form.Add(new MoveDef { Id = MoveId.Smash, Name = "Overhead smash", Startup = 40, Active = 5, Recovery = 30, Shape = HitShape.Vertical, RangeMm = 2000, IsHeavy = true, Feintable = true, HasFixedDir = true, FixedDir = Dir.High, FocusCost = 25000, BlockFocusDamage = 35000 });
            form.Add(new MoveDef { Id = MoveId.Thrust, Name = "Thrust", Startup = 20, Active = 3, Recovery = 18, Shape = HitShape.Thrust, RangeMm = 2100, HasFixedDir = true, FixedDir = Dir.High, FocusCost = 10000, BlockFocusDamage = 8000 });
            form.Add(new MoveDef { Id = MoveId.Low, Name = "Leg sweep", Startup = 26, Active = 5, Recovery = 22, Shape = HitShape.Low, RangeMm = 1800, IsHeavy = true, HasFixedDir = true, FixedDir = Dir.Low, FocusCost = 15000, BlockFocusDamage = 15000 });
            form.Add(new MoveDef { Id = MoveId.GuardBreak, Name = "Shoulder charge", Startup = 16, Active = 4, Recovery = 24, RangeMm = 1200, LungeMm = 600, IsGuardBreak = true, FocusCost = 15000 });
            form.Add(new MoveDef { Id = MoveId.JumpAttack, Name = "Jump attack", Startup = 14, Active = 4, Recovery = 18, Shape = HitShape.Vertical, RangeMm = 1800, HasFixedDir = true, FixedDir = Dir.High, FocusCost = 15000, BlockFocusDamage = 15000 });
            form.Add(new MoveDef { Id = MoveId.Retaliate, Name = "Retaliate", Startup = 12, Active = 4, Recovery = 18, Shape = HitShape.Horizontal, RangeMm = 1900, IsHeavy = true, FocusCost = 10000, BlockFocusDamage = 15000 });
            return form;
        }
    }
}
