using System.Collections.Generic;
using TrueStrike.Core;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TrueStrike.Game
{
    /// <summary>
    /// Plays a fighter's animation clips straight from the simulation state. Clip times are set
    /// from the frame data every frame instead of being left to play freely, so an attack's wind-up
    /// always lasts exactly its startup frames and the blade lands on the first active frame.
    /// Legs walk and strafe on the base layer while the upper body holds the guard.
    /// </summary>
    public sealed class FighterAnimator
    {
        const float ActionFadeSeconds = 0.06f;
        const float GuardFadeSeconds = Tuning.GuardSwitchFrames / (float)Tuning.FramesPerSecond;
        const float LocomotionFadeSeconds = 0.15f;

        static readonly string[] LocomotionRoles = { "Idle", "WalkForward", "WalkBack", "StrafeLeft", "StrafeRight" };
        static readonly string[] GuardRoles = { "GuardHigh", "GuardLow", "GuardLeft", "GuardRight", "BackBlockLeft", "BackBlockRight" };

        readonly FighterAnimSet _set;
        readonly Animator _animator;
        PlayableGraph _graph;
        AnimationLayerMixerPlayable _layers;
        AnimationMixerPlayable _base;
        AnimationMixerPlayable _locomotion;
        AnimationMixerPlayable _guards;

        readonly AnimationClipPlayable[] _locomotionClips = new AnimationClipPlayable[LocomotionRoles.Length];
        readonly float[] _locomotionWeights = new float[LocomotionRoles.Length];
        readonly float[] _locomotionTargets = new float[LocomotionRoles.Length];
        readonly AnimationClipPlayable[] _guardClips = new AnimationClipPlayable[GuardRoles.Length];
        readonly float[] _guardWeights = new float[GuardRoles.Length];

        /// <summary>Base mixer input for each action clip. Input 0 is locomotion.</summary>
        readonly Dictionary<AnimationClip, int> _actionInputs = new Dictionary<AnimationClip, int>();
        readonly List<float> _baseWeights = new List<float>();

        float _guardLayerWeight = 1f;
        float _clock;
        float _deathTime = -1f;

        public FighterAnimator(FighterAnimSet set, Animator animator)
        {
            _set = set;
            _animator = animator;
            Build();
        }

        public void Destroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }

        void Build()
        {
            _animator.applyRootMotion = false;
            _animator.runtimeAnimatorController = null;

            _graph = PlayableGraph.Create("Fighter " + _set.name);
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(_graph, "Animation", _animator);

            _locomotion = AnimationMixerPlayable.Create(_graph, LocomotionRoles.Length);
            var idle = _set.Find("Idle");
            for (int i = 0; i < LocomotionRoles.Length; i++)
            {
                var clip = _set.Find(LocomotionRoles[i]) ?? idle;
                _locomotionClips[i] = Connect(_locomotion, i, clip);
            }
            _locomotionWeights[0] = 1f;

            _guards = AnimationMixerPlayable.Create(_graph, GuardRoles.Length);
            for (int i = 0; i < GuardRoles.Length; i++)
            {
                var clip = _set.Find(GuardRoles[i]);
                if (clip == null && i >= 4) clip = _set.Find(GuardRoles[i - 2]);
                _guardClips[i] = Connect(_guards, i, clip ?? idle);
            }
            _guardWeights[2] = 1f;

            // Every other clip is a full-body action with its own input on the base mixer.
            var actionClips = new List<AnimationClip>();
            foreach (var clip in _set.Clips)
            {
                if (clip == null || clip.Animation == null || _actionInputs.ContainsKey(clip.Animation)) continue;
                _actionInputs[clip.Animation] = actionClips.Count + 1;
                actionClips.Add(clip.Animation);
            }

            _base = AnimationMixerPlayable.Create(_graph, actionClips.Count + 1);
            _graph.Connect(_locomotion, 0, _base, 0);
            _baseWeights.Add(1f);
            for (int i = 0; i < actionClips.Count; i++)
            {
                var playable = AnimationClipPlayable.Create(_graph, actionClips[i]);
                playable.Pause();
                _graph.Connect(playable, 0, _base, i + 1);
                _baseWeights.Add(0f);
            }

            _layers = AnimationLayerMixerPlayable.Create(_graph, 2);
            _graph.Connect(_base, 0, _layers, 0);
            _graph.Connect(_guards, 0, _layers, 1);
            _layers.SetInputWeight(0, 1f);
            _layers.SetLayerMaskFromAvatarMask(1, UpperBodyMask());
            output.SetSourcePlayable(_layers);
        }

        AnimationClipPlayable Connect(AnimationMixerPlayable mixer, int input, FighterAnimSet.Clip clip)
        {
            if (clip == null) return default(AnimationClipPlayable);
            var playable = AnimationClipPlayable.Create(_graph, clip.Animation);
            playable.Pause();
            _graph.Connect(playable, 0, mixer, input);
            return playable;
        }

        static AvatarMask UpperBodyMask()
        {
            var mask = new AvatarMask();
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
            {
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head
                    || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                    || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers
                    || part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            return mask;
        }

        /// <summary>
        /// Poses the character for this screen frame. Returns true when a clip is showing the
        /// current action, so the view knows not to add its own jump height or lean.
        /// </summary>
        public bool Evaluate(FighterState prev, FighterState cur, float blend, float deltaTime)
        {
            _clock += deltaTime;

            float time;
            var action = PickAction(cur, blend, deltaTime, out time);
            int target = 0;
            if (action != null)
            {
                target = _actionInputs[action.Animation];
                var playable = (AnimationClipPlayable)_base.GetInput(target);
                playable.SetTime(time);
            }
            FadeBase(target, deltaTime);

            UpdateLocomotion(prev, cur, deltaTime);
            UpdateGuard(cur, action == null, deltaTime);

            _graph.Evaluate(0f);
            return action != null;
        }

        // ---------------------------------------------------------------- Actions

        FighterAnimSet.Clip PickAction(FighterState f, float blend, float deltaTime, out float time)
        {
            time = 0f;
            float frame = Mathf.Max(0f, f.ActionFrame - 1 + blend);

            if (f.LostRound)
            {
                var death = _set.Find("Death");
                if (death != null)
                {
                    _deathTime = _deathTime < 0f ? 0f : _deathTime + deltaTime;
                    time = Mathf.Min(_deathTime, death.Animation.length - 0.01f);
                    return death;
                }
            }
            else
            {
                _deathTime = -1f;
            }

            FighterAnimSet.Clip clip = null;
            float progress = 0f;
            switch (f.Action)
            {
                case FighterAction.Attack:
                    clip = AttackClip(f);
                    if (clip != null)
                    {
                        time = AttackTime(clip, f, frame);
                        return clip;
                    }
                    return null;
                case FighterAction.Dodge:
                    clip = _set.Find(f.Dodge == DodgeKind.Back ? "Backstep" : (f.Dodge == DodgeKind.SideRight ? "DodgeRight" : "DodgeLeft"));
                    progress = frame / Tuning.DodgeFrames;
                    break;
                case FighterAction.Jump:
                    clip = _set.Find("Jump");
                    progress = frame / Tuning.JumpFrames;
                    break;
                case FighterAction.StanceSwitch:
                    clip = _set.Find("StanceSwitch");
                    progress = frame / Tuning.StanceSwitchFrames;
                    break;
                case FighterAction.BlockStun:
                    clip = _set.Find("BlockImpact");
                    progress = frame / Mathf.Max(1, f.StunFrames);
                    break;
                case FighterAction.Stagger:
                    // Being cut reads differently from being parried or clashing.
                    bool wounded = f.StunFrames == Tuning.WoundStagger || f.StunFrames == Tuning.CleanHitStagger;
                    clip = (wounded ? _set.Find("HitReact") : null) ?? _set.Find("Stagger") ?? _set.Find("HitReact");
                    progress = frame / Mathf.Max(1, f.StunFrames);
                    break;
                case FighterAction.Holding:
                    clip = _set.Find("Holding") ?? _set.Find("GuardBreak");
                    progress = frame / Tuning.GuardBreakTechWindow;
                    break;
                case FighterAction.Grabbed:
                    clip = _set.Find("Grabbed") ?? _set.Find("Stagger");
                    progress = frame / Tuning.GuardBreakTechWindow;
                    break;
            }
            if (clip == null) return null;
            time = Mathf.Clamp01(progress) * clip.Animation.length;
            return clip;
        }

        /// <summary>
        /// Startup frames play the clip up to its impact moment; active and recovery frames play the rest.
        /// </summary>
        static float AttackTime(FighterAnimSet.Clip clip, FighterState f, float frame)
        {
            var move = Forms.Get(f.Form)[f.Move];
            float length = clip.Animation.length;
            float impact = clip.ImpactTime > 0f && clip.ImpactTime < length ? clip.ImpactTime : length * 0.45f;
            float startup = Mathf.Max(1, f.AttackStartup);
            if (frame < startup) return impact * frame / startup;
            float rest = Mathf.Max(1, move.Active + move.Recovery);
            return Mathf.Min(length, impact + (length - impact) * (frame - startup) / rest);
        }

        FighterAnimSet.Clip AttackClip(FighterState f)
        {
            string move = f.Move.ToString();
            string dir = "_" + f.AttackDir;
            var clip = _set.Find(move + dir) ?? _set.Find(move);
            if (clip != null) return clip;

            // Stand-ins until a move has its own clip.
            switch (f.Move)
            {
                case MoveId.Smash: return _set.Find("Heavy" + dir) ?? _set.Find("Heavy_High");
                case MoveId.Lunge: return _set.Find("Thrust");
                case MoveId.JumpAttack: return _set.Find("Heavy_High");
                case MoveId.Low: return _set.Find("Light_Low") ?? _set.Find("Light_Right");
                case MoveId.Heavy: return _set.Find("Light" + dir) ?? _set.Find("Light_Right");
                default: return _set.Find("Light" + dir) ?? _set.Find("Light_Right") ?? _set.Find("Heavy_High");
            }
        }

        void FadeBase(int target, float deltaTime)
        {
            float step = deltaTime / ActionFadeSeconds;
            float total = 0f;
            for (int i = 0; i < _baseWeights.Count; i++)
            {
                _baseWeights[i] = Mathf.MoveTowards(_baseWeights[i], i == target ? 1f : 0f, step);
                total += _baseWeights[i];
            }
            for (int i = 0; i < _baseWeights.Count; i++)
                _base.SetInputWeight(i, total > 0f ? _baseWeights[i] / total : (i == target ? 1f : 0f));
        }

        // ---------------------------------------------------------------- Locomotion and guard

        void UpdateLocomotion(FighterState prev, FighterState cur, float deltaTime)
        {
            float forward = 0f, strafe = 0f;
            if (cur.Action == FighterAction.Neutral)
            {
                var delta = cur.Pos - prev.Pos;
                forward = delta.DotUnit(cur.Facing) / (float)Tuning.WalkSpeedMm;
                strafe = delta.DotUnit(cur.Facing.RightOf()) / (float)Tuning.StrafeSpeedMm;
            }
            forward = Mathf.Clamp(forward, -1f, 1f);
            strafe = Mathf.Clamp(strafe, -1f, 1f);

            float moving = Mathf.Clamp01(Mathf.Abs(forward) + Mathf.Abs(strafe));
            float sum = Mathf.Abs(forward) + Mathf.Abs(strafe);
            var target = _locomotionTargets;
            System.Array.Clear(target, 0, target.Length);
            target[0] = 1f - moving;
            if (sum > 0f)
            {
                target[forward >= 0f ? 1 : 2] = moving * Mathf.Abs(forward) / sum;
                target[strafe <= 0f ? 3 : 4] = moving * Mathf.Abs(strafe) / sum;
            }

            float step = deltaTime / LocomotionFadeSeconds;
            for (int i = 0; i < LocomotionRoles.Length; i++)
            {
                _locomotionWeights[i] = Mathf.MoveTowards(_locomotionWeights[i], target[i], step);
                _locomotion.SetInputWeight(i, _locomotionWeights[i]);
                Loop(_locomotionClips[i]);
            }
        }

        void UpdateGuard(FighterState f, bool showGuard, float deltaTime)
        {
            int target;
            switch (f.Guard)
            {
                case Dir.High: target = 0; break;
                case Dir.Low: target = 1; break;
                default:
                    bool offSide = f.Guard == f.Stance.OffSide();
                    target = (f.Guard == Dir.Left ? 2 : 3) + (offSide ? 2 : 0);
                    break;
            }

            float step = deltaTime / GuardFadeSeconds;
            for (int i = 0; i < GuardRoles.Length; i++)
            {
                _guardWeights[i] = Mathf.MoveTowards(_guardWeights[i], i == target ? 1f : 0f, step);
                _guards.SetInputWeight(i, _guardWeights[i]);
                Loop(_guardClips[i]);
            }

            _guardLayerWeight = Mathf.MoveTowards(_guardLayerWeight, showGuard ? 1f : 0f, deltaTime / ActionFadeSeconds);
            _layers.SetInputWeight(1, _guardLayerWeight);
        }

        void Loop(AnimationClipPlayable playable)
        {
            if (!playable.IsValid()) return;
            var clip = playable.GetAnimationClip();
            if (clip == null || clip.length <= 0f) return;
            playable.SetTime(_clock % clip.length);
        }
    }
}
