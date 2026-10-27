using System.Collections.Generic;

namespace TrueStrike.Core
{
    /// <summary>
    /// The combat rules. <see cref="Step"/> advances a match by one frame from both players'
    /// inputs and nothing else, so the same inputs always produce the same match.
    /// </summary>
    public sealed class Simulation
    {
        enum Outcome
        {
            None,
            Block,
            BackBlock,
            Parry,
            Hit,
        }

        const InputButtons AttackButtons = InputButtons.Light | InputButtons.Heavy | InputButtons.Thrust;

        public readonly MatchConfig Config;

        /// <summary>What happened during the last call to <see cref="Step"/>.</summary>
        public readonly List<MatchEvent> Events = new List<MatchEvent>();

        public Simulation(MatchConfig config = null)
        {
            Config = config ?? new MatchConfig();
        }

        public MatchState CreateMatch(FormId player1, FormId player2)
        {
            var s = new MatchState();
            s.Fighters[0].Form = player1;
            s.Fighters[1].Form = player2;
            Events.Clear();
            StartRound(s);
            return s;
        }

        public void Step(MatchState s, InputFrame input0, InputFrame input1)
        {
            Events.Clear();
            s.Frame++;
            s.PhaseFrame++;

            switch (s.Phase)
            {
                case RoundPhase.Countdown:
                    if (s.PhaseFrame >= Tuning.CountdownFrames)
                    {
                        s.Phase = RoundPhase.Fighting;
                        s.PhaseFrame = 0;
                        Emit(MatchEventType.Fight, -1, -1, MoveId.None);
                    }
                    return;

                case RoundPhase.RoundOver:
                    if (s.PhaseFrame >= Tuning.RoundOverFrames)
                    {
                        if (s.Score[0] >= Config.RoundsToWin || s.Score[1] >= Config.RoundsToWin)
                        {
                            s.Phase = RoundPhase.MatchOver;
                            s.PhaseFrame = 0;
                            Emit(MatchEventType.MatchOver, s.Score[0] > s.Score[1] ? 0 : 1, -1, MoveId.None);
                        }
                        else
                        {
                            StartRound(s);
                        }
                    }
                    return;

                case RoundPhase.MatchOver:
                    return;
            }

            s.RoundFrame++;

            UpdateFacing(s, 0);
            UpdateFacing(s, 1);
            ProcessInput(s, 0, input0);
            ProcessInput(s, 1, input1);
            Advance(s, 0, input0);
            Advance(s, 1, input1);
            Separate(s);
            ResolveHits(s);
            ResolveGuardBreaks(s);
            EndOfFrame(s, 0);
            EndOfFrame(s, 1);
            CheckRoundEnd(s);
        }

        // ---------------------------------------------------------------- Rounds

        void StartRound(MatchState s)
        {
            s.Round++;
            s.Phase = RoundPhase.Countdown;
            s.PhaseFrame = 0;
            s.RoundFrame = 0;
            ResetFighter(ref s.Fighters[0], 0);
            ResetFighter(ref s.Fighters[1], 1);
            Emit(MatchEventType.RoundStart, -1, -1, MoveId.None);
        }

        static void ResetFighter(ref FighterState f, int index)
        {
            var form = f.Form;
            f = new FighterState
            {
                Form = form,
                Pos = new Vec2(0, index == 0 ? -Tuning.StartDistanceMm / 2 : Tuning.StartDistanceMm / 2),
                Facing = new Vec2(0, index == 0 ? FixedMath.One : -FixedMath.One),
                Stance = Stance.Right,
                Guard = Dir.High,
                GuardHeldFrames = 1000,
                Action = FighterAction.Neutral,
                Focus = Tuning.FocusMax,
                LastParryFrame = int.MinValue / 2,
            };
        }

        void CheckRoundEnd(MatchState s)
        {
            bool lost0 = s.Fighters[0].LostRound;
            bool lost1 = s.Fighters[1].LostRound;
            bool timeout = s.RoundFrame >= Tuning.RoundTimeLimitFrames;
            if (!lost0 && !lost1 && !timeout) return;

            int winner;
            if (lost0 && lost1) winner = -1;
            else if (lost0) winner = 1;
            else if (lost1) winner = 0;
            else winner = TimeoutWinner(s.Fighters[0], s.Fighters[1]);

            if (winner >= 0) s.Score[winner]++;
            s.LastRoundWinner = winner;
            s.Phase = RoundPhase.RoundOver;
            s.PhaseFrame = 0;
            Emit(MatchEventType.RoundOver, winner, -1, MoveId.None);
        }

        static int TimeoutWinner(FighterState a, FighterState b)
        {
            if (a.CleanHitsTaken != b.CleanHitsTaken) return a.CleanHitsTaken < b.CleanHitsTaken ? 0 : 1;
            if (a.Wounds != b.Wounds) return a.Wounds < b.Wounds ? 0 : 1;
            return -1;
        }

        // ---------------------------------------------------------------- Input

        static void UpdateFacing(MatchState s, int i)
        {
            ref var f = ref s.Fighters[i];
            if (f.Action == FighterAction.Attack) return;
            f.Facing = (s.Fighters[1 - i].Pos - f.Pos).Normalized();
        }

        void ProcessInput(MatchState s, int i, InputFrame input)
        {
            ref var f = ref s.Fighters[i];
            var form = Forms.Get(f.Form);
            var buffered = f.BufferAge > 0 ? f.Buffer : InputButtons.None;
            var pressed = input.Buttons | buffered;
            var used = InputButtons.None;

            if (input.HasGuard && input.Guard != f.Guard && CanChangeGuard(f))
            {
                f.Guard = input.Guard;
                f.GuardHeldFrames = 0;
            }

            // The parry button feints your own heavy, or otherwise arms a parry.
            if ((pressed & InputButtons.Parry) != 0)
            {
                if (CanFeint(f, form))
                {
                    f.Focus -= Tuning.FeintFocusCost;
                    Emit(MatchEventType.Feint, i, 1 - i, f.Move);
                    EndAction(ref f);
                }
                else if (CanGuard(f) && s.Frame >= f.ParryCooldownUntil)
                {
                    f.LastParryFrame = s.Frame;
                    f.ParryCooldownUntil = s.Frame + Tuning.ParryCooldown;
                }
                used |= InputButtons.Parry;
            }

            switch (f.Action)
            {
                case FighterAction.Neutral:
                    if (TryStartFromNeutral(s, i, ref f, form, pressed, input)) used |= pressed;
                    break;

                case FighterAction.BlockStun:
                    if ((pressed & InputButtons.Heavy) != 0 && s.Frame <= f.RetaliateUntil && form.Has(MoveId.Retaliate))
                    {
                        StartAttack(s, i, ref f, form, MoveId.Retaliate, false);
                        used |= pressed;
                    }
                    break;

                case FighterAction.Attack:
                    if ((pressed & AttackButtons) != 0 && CanChain(f, form))
                    {
                        StartAttack(s, i, ref f, form, ChooseAttack(f, form, pressed, input, true), true);
                        used |= pressed;
                    }
                    break;

                case FighterAction.Dodge:
                    if ((pressed & InputButtons.StanceSwitch) != 0 && form.StanceSwitchDuringSidestep && f.Dodge != DodgeKind.Back)
                    {
                        f.Stance = f.Stance.Flipped();
                        Emit(MatchEventType.StanceSwitched, i, -1, MoveId.None);
                        used |= InputButtons.StanceSwitch;
                    }
                    break;

                case FighterAction.Jump:
                    if ((pressed & (InputButtons.Light | InputButtons.Heavy)) != 0
                        && f.ActionFrame >= Tuning.JumpAttackEarliest && f.ActionFrame <= Tuning.JumpAttackLatest)
                    {
                        StartAttack(s, i, ref f, form, MoveId.JumpAttack, false);
                        used |= pressed;
                    }
                    break;

                case FighterAction.Grabbed:
                    if ((pressed & InputButtons.GuardBreak) != 0)
                    {
                        f.TechPressed = true;
                        used |= InputButtons.GuardBreak;
                    }
                    break;
            }

            // Remember presses that could not be used yet, for a few frames.
            var fresh = input.Buttons & InputButtons.Bufferable & ~used;
            var kept = buffered & ~used;
            if (fresh != InputButtons.None)
            {
                f.Buffer = fresh | kept;
                f.BufferAge = Tuning.InputBufferFrames;
            }
            else
            {
                f.Buffer = kept;
                if (kept == InputButtons.None) f.BufferAge = 0;
            }
        }

        bool TryStartFromNeutral(MatchState s, int i, ref FighterState f, FormDef form, InputButtons pressed, InputFrame input)
        {
            if ((pressed & (InputButtons.Light | InputButtons.Thrust)) != 0 && s.Frame <= f.RiposteUntil && form.Has(MoveId.Riposte))
            {
                StartAttack(s, i, ref f, form, MoveId.Riposte, false);
                return true;
            }
            if ((pressed & InputButtons.Heavy) != 0 && s.Frame <= f.RetaliateUntil && form.Has(MoveId.Retaliate))
            {
                StartAttack(s, i, ref f, form, MoveId.Retaliate, false);
                return true;
            }
            if ((pressed & InputButtons.StanceSwitch) != 0)
            {
                StartAction(ref f, FighterAction.StanceSwitch);
                return true;
            }
            if ((pressed & InputButtons.Dodge) != 0 && f.Focus >= Tuning.DodgeFocusCost)
            {
                f.Focus -= Tuning.DodgeFocusCost;
                StartAction(ref f, FighterAction.Dodge);
                f.Dodge = input.MoveX <= -50 ? DodgeKind.SideLeft : (input.MoveX >= 50 ? DodgeKind.SideRight : DodgeKind.Back);
                Emit(MatchEventType.Dodge, i, -1, MoveId.None);
                return true;
            }
            if ((pressed & InputButtons.Jump) != 0 && f.Focus >= Tuning.JumpFocusCost)
            {
                f.Focus -= Tuning.JumpFocusCost;
                StartAction(ref f, FighterAction.Jump);
                Emit(MatchEventType.Jump, i, -1, MoveId.None);
                return true;
            }
            if ((pressed & InputButtons.GuardBreak) != 0)
            {
                StartAttack(s, i, ref f, form, MoveId.GuardBreak, false);
                return true;
            }
            if ((pressed & AttackButtons) != 0)
            {
                StartAttack(s, i, ref f, form, ChooseAttack(f, form, pressed, input, false), false);
                return true;
            }
            return false;
        }

        /// <summary>Picks the move for an attack button from the current guard direction.</summary>
        static MoveId ChooseAttack(FighterState f, FormDef form, InputButtons pressed, InputFrame input, bool chaining)
        {
            if ((pressed & InputButtons.Thrust) != 0)
                return !chaining && input.MoveY >= 50 && form.Has(MoveId.Lunge) ? MoveId.Lunge : MoveId.Thrust;
            if (f.Guard == Dir.Low) return MoveId.Low;
            if ((pressed & InputButtons.Heavy) != 0)
                return f.Guard == Dir.High && form.Has(MoveId.Smash) ? MoveId.Smash : MoveId.Heavy;
            return MoveId.Light;
        }

        void StartAttack(MatchState s, int i, ref FighterState f, FormDef form, MoveId id, bool chain)
        {
            var m = form[id];
            int stringIndex = chain ? f.StringIndex + 1 : 0;
            StartAction(ref f, FighterAction.Attack);
            f.Move = id;
            f.AttackDir = m.HasFixedDir ? m.FixedDir : (f.Guard == Dir.Low ? Dir.High : f.Guard);
            f.AttackFacing = f.Facing;
            f.AttackStartup = chain ? m.ChainStartup : m.Startup;
            f.StringIndex = stringIndex;
            f.Connected = false;
            f.Focus = f.Focus > m.FocusCost ? f.Focus - m.FocusCost : 0;
            f.RiposteUntil = 0;
            f.RetaliateUntil = 0;
            Emit(MatchEventType.AttackStarted, i, 1 - i, id);
        }

        static void StartAction(ref FighterState f, FighterAction action)
        {
            f.Action = action;
            f.ActionFrame = 0;
            f.Move = MoveId.None;
            f.StringIndex = 0;
        }

        static void EndAction(ref FighterState f)
        {
            StartAction(ref f, FighterAction.Neutral);
        }

        static void SetStun(ref FighterState f, FighterAction action, int frames)
        {
            StartAction(ref f, action);
            f.StunFrames = frames;
        }

        static bool CanChangeGuard(FighterState f)
        {
            switch (f.Action)
            {
                case FighterAction.Neutral:
                case FighterAction.BlockStun:
                case FighterAction.StanceSwitch:
                case FighterAction.Dodge:
                case FighterAction.Jump:
                    return true;
                default:
                    return false;
            }
        }

        static bool CanGuard(FighterState f)
        {
            return f.Action == FighterAction.Neutral || f.Action == FighterAction.BlockStun || f.Action == FighterAction.StanceSwitch;
        }

        static bool CanFeint(FighterState f, FormDef form)
        {
            if (f.Action != FighterAction.Attack) return false;
            return form[f.Move].Feintable
                && f.ActionFrame <= f.AttackStartup - Tuning.FeintLockFrames
                && f.Focus >= Tuning.FeintFocusCost;
        }

        static bool CanChain(FighterState f, FormDef form)
        {
            var m = form[f.Move];
            if (m.IsGuardBreak || f.Move == MoveId.JumpAttack || f.Move == MoveId.Riposte || f.Move == MoveId.Retaliate) return false;
            if (f.StringIndex >= Tuning.MaxStringLength - 1) return false;
            int lastActive = f.AttackStartup + m.Active;
            return f.ActionFrame > lastActive && f.ActionFrame <= lastActive + Tuning.ChainWindow;
        }

        // ---------------------------------------------------------------- Movement

        void Advance(MatchState s, int i, InputFrame input)
        {
            ref var f = ref s.Fighters[i];
            var form = Forms.Get(f.Form);
            f.ActionFrame++;

            switch (f.Action)
            {
                case FighterAction.Neutral:
                    Walk(ref f, input);
                    break;

                case FighterAction.Attack:
                {
                    var m = form[f.Move];
                    if (m.LungeMm > 0 && f.ActionFrame <= f.AttackStartup)
                        f.Pos += f.AttackFacing.ScaleUnit(StepShare(m.LungeMm, f.ActionFrame, f.AttackStartup));
                    if (f.ActionFrame == f.AttackStartup + m.Active + 1 && !f.Connected)
                        Emit(MatchEventType.Whiff, i, 1 - i, f.Move);
                    if (f.ActionFrame >= f.AttackStartup + m.Active + m.Recovery)
                        EndAction(ref f);
                    break;
                }

                case FighterAction.Dodge:
                {
                    Vec2 dir = f.Dodge == DodgeKind.Back ? -f.Facing
                        : (f.Dodge == DodgeKind.SideRight ? f.Facing.RightOf() : -f.Facing.RightOf());
                    f.Pos += dir.ScaleUnit(StepShare(Tuning.DodgeDistanceMm, f.ActionFrame, Tuning.DodgeFrames));
                    if (f.ActionFrame >= Tuning.DodgeFrames) EndAction(ref f);
                    break;
                }

                case FighterAction.Jump:
                    if (f.ActionFrame >= Tuning.JumpFrames) EndAction(ref f);
                    break;

                case FighterAction.StanceSwitch:
                    if (f.ActionFrame >= Tuning.StanceSwitchFrames)
                    {
                        f.Stance = f.Stance.Flipped();
                        EndAction(ref f);
                        Emit(MatchEventType.StanceSwitched, i, -1, MoveId.None);
                    }
                    break;

                case FighterAction.Stagger:
                case FighterAction.BlockStun:
                    if (f.ActionFrame >= f.StunFrames) EndAction(ref f);
                    break;
            }
        }

        static void Walk(ref FighterState f, InputFrame input)
        {
            int forward = Tuning.WalkSpeedMm * input.MoveY / 100;
            int strafe = Tuning.StrafeSpeedMm * input.MoveX / 100;
            if (f.Wounds > 0)
            {
                forward = forward * Tuning.WoundedSpeedPercent / 100;
                strafe = strafe * Tuning.WoundedSpeedPercent / 100;
            }
            f.Pos += f.Facing.ScaleUnit(forward) + f.Facing.RightOf().ScaleUnit(strafe);
        }

        /// <summary>The part of a total distance covered on one frame, so the frames add up exactly.</summary>
        static int StepShare(int total, int frame, int frames)
        {
            if (frame > frames) return 0;
            return total * frame / frames - total * (frame - 1) / frames;
        }

        static void Separate(MatchState s)
        {
            ref var a = ref s.Fighters[0];
            ref var b = ref s.Fighters[1];
            var delta = b.Pos - a.Pos;
            int distance = delta.Length;
            if (distance < Tuning.MinDistanceMm)
            {
                var n = distance == 0 ? a.Facing : delta.Normalized();
                int push = Tuning.MinDistanceMm - distance;
                int pushA = push / 2;
                a.Pos -= n.ScaleUnit(pushA);
                b.Pos += n.ScaleUnit(push - pushA);
            }
            ClampToArena(ref a);
            ClampToArena(ref b);
        }

        static void ClampToArena(ref FighterState f)
        {
            f.Pos = new Vec2(
                FixedMath.Clamp(f.Pos.X, -Tuning.ArenaHalfSizeMm, Tuning.ArenaHalfSizeMm),
                FixedMath.Clamp(f.Pos.Z, -Tuning.ArenaHalfSizeMm, Tuning.ArenaHalfSizeMm));
        }

        static void PushBack(ref FighterState f, int mm)
        {
            f.Pos -= f.Facing.ScaleUnit(mm);
            ClampToArena(ref f);
        }

        // ---------------------------------------------------------------- Hits

        public static HitShape ShapeOf(MoveDef m, Dir attackDir)
        {
            if (m.HasFixedDir || m.Shape == HitShape.Thrust || m.Shape == HitShape.Low) return m.Shape;
            return attackDir == Dir.High ? HitShape.Vertical : HitShape.Horizontal;
        }

        public static bool IsAirborne(FighterState f)
        {
            if (f.Action == FighterAction.Jump) return f.ActionFrame >= Tuning.JumpAirStart && f.ActionFrame <= Tuning.JumpAirEnd;
            return f.Action == FighterAction.Attack && f.Move == MoveId.JumpAttack && f.ActionFrame <= Tuning.JumpAttackAirFrames;
        }

        public static bool IsInvulnerable(FighterState f)
        {
            return f.Action == FighterAction.Dodge
                && f.ActionFrame >= Tuning.DodgeInvulnStart
                && f.ActionFrame <= Forms.Get(f.Form).DodgeInvulnEnd;
        }

        public static bool IsActive(FighterState f)
        {
            if (f.Action != FighterAction.Attack) return false;
            var m = Forms.Get(f.Form)[f.Move];
            return f.ActionFrame > f.AttackStartup && f.ActionFrame <= f.AttackStartup + m.Active;
        }

        static bool InReach(FighterState a, FighterState d, MoveDef m, HitShape shape)
        {
            var rel = d.Pos - a.Pos;
            int forward = rel.DotUnit(a.AttackFacing);
            int lateral = FixedMath.Abs(rel.DotUnit(a.AttackFacing.RightOf()));
            switch (shape)
            {
                case HitShape.Vertical:
                case HitShape.Thrust:
                    return forward > 0 && forward <= m.RangeMm && lateral <= Tuning.NarrowHalfWidthMm;
                default:
                    return forward >= -Tuning.HorizontalBehindMm && forward <= m.RangeMm && lateral <= Tuning.HorizontalHalfWidthMm;
            }
        }

        void ResolveHits(MatchState s)
        {
            var outcome0 = Evaluate(s, 0, 1);
            var outcome1 = Evaluate(s, 1, 0);

            if (outcome0 != Outcome.None && outcome1 != Outcome.None)
            {
                // Both blades arrive together: they meet and nobody scores.
                ref var a = ref s.Fighters[0];
                ref var b = ref s.Fighters[1];
                SetStun(ref a, FighterAction.Stagger, Tuning.ClashStagger);
                SetStun(ref b, FighterAction.Stagger, Tuning.ClashStagger);
                PushBack(ref a, Tuning.ClashPushbackMm);
                PushBack(ref b, Tuning.ClashPushbackMm);
                Emit(MatchEventType.Clash, 0, 1, MoveId.None);
                return;
            }
            if (outcome0 != Outcome.None) Apply(s, 0, 1, outcome0);
            if (outcome1 != Outcome.None) Apply(s, 1, 0, outcome1);
        }

        static Outcome Evaluate(MatchState s, int ai, int di)
        {
            var a = s.Fighters[ai];
            var d = s.Fighters[di];
            if (a.Connected || !IsActive(a)) return Outcome.None;

            var m = Forms.Get(a.Form)[a.Move];
            if (m.IsGuardBreak) return Outcome.None;

            var shape = ShapeOf(m, a.AttackDir);
            if (!InReach(a, d, m, shape)) return Outcome.None;
            if (IsInvulnerable(d)) return Outcome.None;
            if (IsAirborne(d)) return shape == HitShape.Low ? Outcome.None : Outcome.Hit;

            if (CanGuard(d))
            {
                bool thrust = shape == HitShape.Thrust;
                Dir needed = shape == HitShape.Low ? Dir.Low : a.AttackDir.GuardNeededAgainst();
                bool offSide = !thrust && needed == d.Stance.OffSide();
                bool guardMatches = thrust || d.Guard == needed;
                int raiseFrames = Tuning.GuardSwitchFrames + (offSide ? Forms.Get(d.Form).BackBlockExtraFrames : 0);

                if (guardMatches && d.GuardHeldFrames >= raiseFrames)
                {
                    int sinceParry = s.Frame - d.LastParryFrame;
                    if (!offSide && sinceParry >= 0 && sinceParry <= Tuning.ParryWindow) return Outcome.Parry;
                    return offSide ? Outcome.BackBlock : Outcome.Block;
                }
            }
            return Outcome.Hit;
        }

        void Apply(MatchState s, int ai, int di, Outcome outcome)
        {
            ref var a = ref s.Fighters[ai];
            ref var d = ref s.Fighters[di];
            var m = Forms.Get(a.Form)[a.Move];
            var defenderForm = Forms.Get(d.Form);
            var move = a.Move;
            a.Connected = true;

            // With no focus left, a parry only blocks.
            if (outcome == Outcome.Parry && d.Focus <= 0) outcome = Outcome.Block;

            switch (outcome)
            {
                case Outcome.Block:
                case Outcome.BackBlock:
                {
                    int drain = m.BlockFocusDamage * (outcome == Outcome.BackBlock ? Tuning.BackBlockFocusMultiplier : 1);
                    d.Focus = d.Focus > drain ? d.Focus - drain : 0;
                    SetStun(ref d, FighterAction.BlockStun, m.IsHeavy ? Tuning.HeavyBlockStun : Tuning.LightBlockStun);
                    if (m.IsHeavy && defenderForm.Has(MoveId.Retaliate)) d.RetaliateUntil = s.Frame + Tuning.RetaliateWindow;
                    Emit(outcome == Outcome.Block ? MatchEventType.Block : MatchEventType.BackBlock, ai, di, move);
                    break;
                }

                case Outcome.Parry:
                    SetStun(ref a, FighterAction.Stagger, Tuning.ParryStagger);
                    if (d.Action == FighterAction.BlockStun) EndAction(ref d);
                    if (defenderForm.Has(MoveId.Riposte)) d.RiposteUntil = s.Frame + Tuning.RiposteWindow;
                    Emit(MatchEventType.Parry, ai, di, move);
                    break;

                case Outcome.Hit:
                    if (ShapeOf(m, a.AttackDir) == HitShape.Low)
                    {
                        d.Wounds++;
                        if (d.Wounds >= Tuning.WoundsToLoseRound) d.LostRound = true;
                        SetStun(ref d, FighterAction.Stagger, Tuning.WoundStagger);
                        Emit(MatchEventType.Wound, ai, di, move);
                    }
                    else
                    {
                        d.CleanHitsTaken++;
                        if (d.CleanHitsTaken >= Config.CleanHitsToWin) d.LostRound = true;
                        SetStun(ref d, FighterAction.Stagger, Tuning.CleanHitStagger);
                        Emit(MatchEventType.CleanHit, ai, di, move);
                    }
                    break;
            }
        }

        // ---------------------------------------------------------------- Guard breaks

        void ResolveGuardBreaks(MatchState s)
        {
            for (int i = 0; i < 2; i++)
            {
                ref var holder = ref s.Fighters[i];
                if (holder.Action != FighterAction.Holding) continue;
                ref var target = ref s.Fighters[1 - i];
                if (target.TechPressed)
                {
                    EndAction(ref holder);
                    EndAction(ref target);
                    PushBack(ref holder, Tuning.TechPushbackMm);
                    PushBack(ref target, Tuning.TechPushbackMm);
                    Emit(MatchEventType.GuardBreakTech, 1 - i, i, MoveId.None);
                }
                else if (holder.ActionFrame >= Tuning.GuardBreakTechWindow)
                {
                    EndAction(ref holder);
                    SetStun(ref target, FighterAction.Stagger, Tuning.GuardBreakStagger);
                    Emit(MatchEventType.GuardBroken, i, 1 - i, MoveId.None);
                }
            }

            bool connects0 = GuardBreakConnects(s, 0, 1);
            bool connects1 = GuardBreakConnects(s, 1, 0);
            if (connects0 && connects1)
            {
                ref var a = ref s.Fighters[0];
                ref var b = ref s.Fighters[1];
                EndAction(ref a);
                EndAction(ref b);
                PushBack(ref a, Tuning.TechPushbackMm);
                PushBack(ref b, Tuning.TechPushbackMm);
                Emit(MatchEventType.GuardBreakTech, 0, 1, MoveId.None);
            }
            else if (connects0)
            {
                ConnectGuardBreak(s, 0, 1);
            }
            else if (connects1)
            {
                ConnectGuardBreak(s, 1, 0);
            }
        }

        static bool GuardBreakConnects(MatchState s, int ai, int di)
        {
            var a = s.Fighters[ai];
            var d = s.Fighters[di];
            if (a.Connected || !IsActive(a)) return false;
            var m = Forms.Get(a.Form)[a.Move];
            if (!m.IsGuardBreak) return false;
            if (IsInvulnerable(d) || IsAirborne(d) || IsActive(d)) return false;
            if (d.Action == FighterAction.Grabbed || d.Action == FighterAction.Holding) return false;

            var rel = d.Pos - a.Pos;
            int forward = rel.DotUnit(a.AttackFacing);
            int lateral = FixedMath.Abs(rel.DotUnit(a.AttackFacing.RightOf()));
            return forward > 0 && forward <= m.RangeMm && lateral <= Tuning.NarrowHalfWidthMm * 2;
        }

        void ConnectGuardBreak(MatchState s, int ai, int di)
        {
            ref var a = ref s.Fighters[ai];
            ref var d = ref s.Fighters[di];
            a.Connected = true;
            StartAction(ref a, FighterAction.Holding);
            StartAction(ref d, FighterAction.Grabbed);
            d.TechPressed = false;
            Emit(MatchEventType.GuardBreakConnect, ai, di, MoveId.GuardBreak);
        }

        // ---------------------------------------------------------------- End of frame

        static void EndOfFrame(MatchState s, int i)
        {
            ref var f = ref s.Fighters[i];
            if (f.GuardHeldFrames < 100000) f.GuardHeldFrames++;
            if (f.Action == FighterAction.Neutral && f.Focus < Tuning.FocusMax)
            {
                f.Focus += Tuning.FocusRegenPerFrame;
                if (f.Focus > Tuning.FocusMax) f.Focus = Tuning.FocusMax;
            }
            if (f.BufferAge > 0)
            {
                f.BufferAge--;
                if (f.BufferAge == 0) f.Buffer = InputButtons.None;
            }
        }

        void Emit(MatchEventType type, int fighter, int target, MoveId move)
        {
            Events.Add(new MatchEvent(type, fighter, target, move));
        }
    }
}
