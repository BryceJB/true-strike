using TrueStrike.Core;
using Xunit;
using static TrueStrike.Core.Tests.Duel;

namespace TrueStrike.Core.Tests
{
    public class CombatRulesTests
    {
        // Fighters start in the right stance: the near side is Right, the off side Left.
        // An attacker's Left attack needs the defender's Right guard (near side);
        // an attacker's Right attack needs the defender's Left guard (off side).

        [Fact]
        public void MatchingGuardOnTheNearSideBlocks()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.Right);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.Block, 0));
            Assert.False(duel.Saw(MatchEventType.CleanHit));
            Assert.Equal(RoundPhase.Fighting, duel.S.Phase);
        }

        [Fact]
        public void WrongGuardTakesACleanHitAndLosesTheRound()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.High);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.CleanHit, 0));
            Assert.Equal(RoundPhase.RoundOver, duel.S.Phase);
            Assert.Equal(1, duel.S.Score[0]);
        }

        [Fact]
        public void OffSideAttackIsBackBlockedWhenTheGuardIsUpInTime()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.Left);

            duel.Step(GuardAndPress(Dir.Right, InputButtons.Light));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.BackBlock, 0));
            Assert.Equal(RoundPhase.Fighting, duel.S.Phase);
        }

        [Fact]
        public void BackBlockFocusDrainIsDoubleANormalBlock()
        {
            var normal = new Duel(FormId.Heron, FormId.Tiger);
            normal.Place(1400);
            normal.HoldGuard(1, Dir.Right);
            normal.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            normal.Idle(19);

            var back = new Duel(FormId.Heron, FormId.Tiger);
            back.Place(1400);
            back.HoldGuard(1, Dir.Left);
            back.Step(GuardAndPress(Dir.Right, InputButtons.Light));
            back.Idle(19);

            int normalDrain = Tuning.FocusMax - normal.P(1).Focus;
            int backDrain = Tuning.FocusMax - back.P(1).Focus;
            Assert.Equal(Forms.Heron[MoveId.Light].BlockFocusDamage, normalDrain);
            Assert.Equal(normalDrain * 2, backDrain);
        }

        [Fact]
        public void ALateGuardSwitchStillBlocksOnTheNearSideButNotTheOffSide()
        {
            // Heron's light is active on frame 19. Switching guard on frame 10 gives 9 frames:
            // enough for a normal guard (4), not for Tiger's back block (4 + 9).
            var near = new Duel(FormId.Heron, FormId.Tiger);
            near.Place(1400);
            near.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            near.Idle(8);
            near.Step(default, Guard(Dir.Right));
            near.Idle(30);
            Assert.True(near.Saw(MatchEventType.Block));

            var off = new Duel(FormId.Heron, FormId.Tiger);
            off.Place(1400);
            off.Step(GuardAndPress(Dir.Right, InputButtons.Light));
            off.Idle(8);
            off.Step(default, Guard(Dir.Left));
            off.Idle(30);
            Assert.True(off.Saw(MatchEventType.CleanHit));
            Assert.False(off.Saw(MatchEventType.BackBlock));
        }

        [Fact]
        public void ParryStaggersTheAttackerAndHeronsRiposteLands()
        {
            var duel = new Duel(FormId.Tiger, FormId.Heron);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.Right);

            // Tiger's light is active on frame 22; Heron parries on frame 18.
            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(16);
            duel.Step(default, Press(InputButtons.Parry));
            duel.Idle(4);

            Assert.True(duel.Saw(MatchEventType.Parry, 0));
            Assert.Equal(FighterAction.Stagger, duel.P(0).Action);

            duel.Step(default, Press(InputButtons.Light));
            duel.Idle(20);

            Assert.Contains(duel.Log, e => e.Type == MatchEventType.AttackStarted && e.Fighter == 1 && e.Move == MoveId.Riposte);
            Assert.True(duel.Saw(MatchEventType.CleanHit, 1));
            Assert.Equal(1, duel.S.Score[1]);
        }

        [Fact]
        public void ParryingTooEarlyOnlyBlocks()
        {
            var duel = new Duel(FormId.Tiger, FormId.Heron);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.Right);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(5);
            duel.Step(default, Press(InputButtons.Parry));
            duel.Idle(30);

            Assert.False(duel.Saw(MatchEventType.Parry));
            Assert.True(duel.Saw(MatchEventType.Block));
        }

        [Fact]
        public void YouCannotParryFromABackBlock()
        {
            var duel = new Duel(FormId.Tiger, FormId.Heron);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.Left);

            duel.Step(GuardAndPress(Dir.Right, InputButtons.Light));
            duel.Idle(16);
            duel.Step(default, Press(InputButtons.Parry));
            duel.Idle(30);

            Assert.False(duel.Saw(MatchEventType.Parry));
            Assert.True(duel.Saw(MatchEventType.BackBlock));
        }

        [Fact]
        public void SidestepMakesAVerticalMiss()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.Left);

            duel.Step(GuardAndPress(Dir.High, InputButtons.Light));
            duel.Idle(3);
            duel.Step(default, Press(InputButtons.Dodge, moveX: 100));
            duel.Idle(40);

            Assert.False(duel.Saw(MatchEventType.CleanHit));
            Assert.True(duel.Saw(MatchEventType.Whiff, 0));
        }

        [Fact]
        public void HorizontalCatchesASidestep()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.High);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(3);
            duel.Step(default, Press(InputButtons.Dodge, moveX: 100));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.CleanHit, 0));
        }

        [Fact]
        public void BackstepEscapesAHorizontal()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.High);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(3);
            duel.Step(default, Press(InputButtons.Dodge, moveY: -100));
            duel.Idle(40);

            Assert.False(duel.Saw(MatchEventType.CleanHit));
        }

        [Fact]
        public void JumpClearsALowSweep()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);

            // Heron's low cut is active on frames 21 to 23; the jump is airborne on its frames 4 to 16.
            duel.Step(GuardAndPress(Dir.Low, InputButtons.Light));
            duel.Idle(14);
            duel.Step(default, Press(InputButtons.Jump));
            duel.Idle(40);

            Assert.False(duel.Saw(MatchEventType.Wound));
            Assert.True(duel.Saw(MatchEventType.Whiff, 0));
        }

        [Fact]
        public void LowSweepIsBlockedByALowGuard()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.Low);

            duel.Step(GuardAndPress(Dir.Low, InputButtons.Light));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.Block, 0));
        }

        [Fact]
        public void LowSweepWoundsAndTwoWoundsLoseTheRound()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.High);

            duel.Step(GuardAndPress(Dir.Low, InputButtons.Light));
            duel.Idle(45);

            Assert.Equal(1, duel.P(1).Wounds);
            Assert.Equal(RoundPhase.Fighting, duel.S.Phase);

            duel.Place(1400);
            duel.Step(Press(InputButtons.Light));
            duel.Idle(45);

            Assert.Equal(2, duel.P(1).Wounds);
            Assert.Equal(RoundPhase.RoundOver, duel.S.Phase);
            Assert.Equal(1, duel.S.Score[0]);
        }

        [Fact]
        public void WoundsSlowYouDown()
        {
            var healthy = new Duel(FormId.Heron, FormId.Tiger);
            healthy.Place(4000);
            healthy.Step(default, Press(InputButtons.None, moveY: 100));

            var wounded = new Duel(FormId.Heron, FormId.Tiger);
            wounded.Place(4000);
            wounded.P(1).Wounds = 1;
            wounded.Step(default, Press(InputButtons.None, moveY: 100));

            int healthyStep = 2000 - healthy.P(1).Pos.Z;
            int woundedStep = 2000 - wounded.P(1).Pos.Z;
            Assert.Equal(Tuning.WalkSpeedMm, healthyStep);
            Assert.Equal(Tuning.WalkSpeedMm * Tuning.WoundedSpeedPercent / 100, woundedStep);
        }

        [Fact]
        public void AnyGuardBlocksAThrust()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(2000);
            duel.HoldGuard(1, Dir.Low);

            duel.Step(Press(InputButtons.Thrust));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.Block, 0));
            Assert.False(duel.Saw(MatchEventType.CleanHit));
        }

        [Fact]
        public void GuardBreakOpensAPunish()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1000);
            duel.HoldGuard(1, Dir.Right);

            duel.Step(Press(InputButtons.GuardBreak));
            duel.Idle(12);
            Assert.True(duel.Saw(MatchEventType.GuardBreakConnect, 0));

            duel.Idle(10);
            Assert.True(duel.Saw(MatchEventType.GuardBroken, 0));
            Assert.Equal(FighterAction.Stagger, duel.P(1).Action);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(25);
            Assert.True(duel.Saw(MatchEventType.CleanHit, 0));
        }

        [Fact]
        public void GuardBreakCanBeEscaped()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1000);

            duel.Step(Press(InputButtons.GuardBreak));
            duel.Idle(13);
            Assert.Equal(FighterAction.Grabbed, duel.P(1).Action);

            duel.Step(default, Press(InputButtons.GuardBreak));
            duel.Idle(15);

            Assert.True(duel.Saw(MatchEventType.GuardBreakTech, 1));
            Assert.False(duel.Saw(MatchEventType.GuardBroken));
        }

        [Fact]
        public void FeintCancelsAHeavyAndCostsFocus()
        {
            var duel = new Duel(FormId.Tiger, FormId.Heron);
            duel.Place(1500);
            duel.HoldGuard(1, Dir.High);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Heavy));
            duel.Idle(8);
            int focusBefore = duel.P(0).Focus;
            duel.Step(Press(InputButtons.Parry));

            Assert.True(duel.Saw(MatchEventType.Feint, 0));
            Assert.Equal(FighterAction.Neutral, duel.P(0).Action);
            // Back in neutral, focus starts regenerating on the same frame.
            Assert.Equal(focusBefore - Tuning.FeintFocusCost + Tuning.FocusRegenPerFrame, duel.P(0).Focus);

            duel.Idle(60);
            Assert.False(duel.Saw(MatchEventType.CleanHit));
        }

        [Fact]
        public void HeavyCannotBeFeintedRightBeforeItLands()
        {
            var duel = new Duel(FormId.Tiger, FormId.Heron);
            duel.Place(1500);
            duel.HoldGuard(1, Dir.High);

            // Tiger's heavy has 34 startup frames; the feint lock covers the last 6.
            duel.Step(GuardAndPress(Dir.Left, InputButtons.Heavy));
            duel.Idle(30);
            duel.Step(Press(InputButtons.Parry));
            duel.Idle(20);

            Assert.False(duel.Saw(MatchEventType.Feint));
            Assert.True(duel.Saw(MatchEventType.CleanHit, 0));
        }

        [Fact]
        public void SimultaneousAttacksClash()
        {
            var duel = new Duel(FormId.Tiger, FormId.Tiger);
            duel.Place(1400);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light), GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.Clash));
            Assert.False(duel.Saw(MatchEventType.CleanHit));
            Assert.Equal(RoundPhase.Fighting, duel.S.Phase);
        }

        [Fact]
        public void StanceSwitchMovesTheOffSide()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1400);

            duel.Step(default, Press(InputButtons.StanceSwitch));
            duel.Idle(Tuning.StanceSwitchFrames);
            Assert.Equal(Stance.Left, duel.P(1).Stance);

            // A Right attack needs a Left guard, which is now the near side: a normal block.
            duel.HoldGuard(1, Dir.Left);
            duel.Step(GuardAndPress(Dir.Right, InputButtons.Light));
            duel.Idle(40);

            Assert.True(duel.Saw(MatchEventType.Block, 0));
            Assert.False(duel.Saw(MatchEventType.BackBlock));
        }

        [Fact]
        public void HeronCanSwitchStanceDuringASidestepButTigerCannot()
        {
            var heron = new Duel(FormId.Heron, FormId.Tiger);
            heron.Place(3000);
            heron.Step(Press(InputButtons.Dodge, moveX: 100));
            heron.Step(Press(InputButtons.StanceSwitch));
            Assert.Equal(Stance.Left, heron.P(0).Stance);

            var tiger = new Duel(FormId.Tiger, FormId.Heron);
            tiger.Place(3000);
            tiger.Step(Press(InputButtons.Dodge, moveX: 100));
            tiger.Step(Press(InputButtons.StanceSwitch));
            Assert.Equal(Stance.Right, tiger.P(0).Stance);
        }

        [Fact]
        public void TigerRetaliatesAfterBlockingAHeavy()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(1500);
            duel.HoldGuard(1, Dir.Right);

            // Heron's heavy is active on frame 31; Tiger blocks, then retaliates during block stun.
            duel.Step(GuardAndPress(Dir.Left, InputButtons.Heavy));
            duel.Idle(31);
            Assert.True(duel.Saw(MatchEventType.Block, 0));

            duel.Step(default, Press(InputButtons.Heavy));
            duel.Idle(20);

            Assert.Contains(duel.Log, e => e.Type == MatchEventType.AttackStarted && e.Fighter == 1 && e.Move == MoveId.Retaliate);
            Assert.True(duel.Saw(MatchEventType.CleanHit, 1));
        }

        [Fact]
        public void LightsChainIntoAString()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(3000);

            duel.Step(GuardAndPress(Dir.Right, InputButtons.Light));
            duel.Idle(22);
            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));

            Assert.Equal(2, duel.Count(MatchEventType.AttackStarted));
            Assert.Equal(1, duel.P(0).StringIndex);
            Assert.Equal(Forms.Heron[MoveId.Light].ChainStartup, duel.P(0).AttackStartup);
        }

        [Fact]
        public void PressesWhileBusyAreBufferedBriefly()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(3000);

            // Light is 33 frames long; a dodge pressed 3 frames before it ends still comes out.
            duel.Step(Press(InputButtons.Light));
            duel.Idle(29);
            duel.Step(Press(InputButtons.Dodge));
            duel.Idle(5);

            Assert.True(duel.Saw(MatchEventType.Dodge, 0));
        }

        [Fact]
        public void EmptyFocusPreventsDodging()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            duel.Place(3000);
            duel.P(0).Focus = 0;

            duel.Step(Press(InputButtons.Dodge));

            Assert.False(duel.Saw(MatchEventType.Dodge));
        }

        [Fact]
        public void TwoCleanHitsRuleNeedsASecondHit()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger, cleanHitsToWin: 2);
            duel.Place(1400);
            duel.HoldGuard(1, Dir.High);

            duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
            duel.Idle(40);
            Assert.Equal(RoundPhase.Fighting, duel.S.Phase);

            duel.Place(1400);
            duel.Step(Press(InputButtons.Light));
            duel.Idle(40);
            Assert.Equal(RoundPhase.RoundOver, duel.S.Phase);
        }

        [Fact]
        public void FirstToThreeRoundsWinsTheMatch()
        {
            var duel = new Duel(FormId.Heron, FormId.Tiger);
            for (int round = 0; round < 3; round++)
            {
                duel.WaitForFight();
                duel.Place(1400);
                duel.HoldGuard(1, Dir.High);
                duel.Step(GuardAndPress(Dir.Left, InputButtons.Light));
                duel.Idle(40);
            }
            duel.Idle(Tuning.RoundOverFrames + 5);

            Assert.Equal(3, duel.S.Score[0]);
            Assert.Equal(RoundPhase.MatchOver, duel.S.Phase);
            Assert.True(duel.Saw(MatchEventType.MatchOver, 0));
        }
    }
}
