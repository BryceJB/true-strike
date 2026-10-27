using TrueStrike.Core;
using UnityEngine;

namespace TrueStrike.Game
{
    /// <summary>
    /// Draws one fighter with a glowing blade. It only reads the simulation and never changes it.
    /// With an animation set it shows the animated character; without one, a capsule mannequin
    /// whose sword hand is posed in code.
    /// </summary>
    public sealed class FighterView : MonoBehaviour
    {
        /// <summary>Where the sword hand is and which way the blade points, in the fighter's own space.</summary>
        struct Pose
        {
            public Vector3 Hand;
            public Vector3 Blade;

            public Pose(float hx, float hy, float hz, float bx, float by, float bz)
            {
                Hand = new Vector3(hx, hy, hz);
                Blade = new Vector3(bx, by, bz).normalized;
            }

            public static Pose Lerp(Pose a, Pose b, float t)
            {
                return new Pose { Hand = Vector3.Lerp(a.Hand, b.Hand, t), Blade = Vector3.Slerp(a.Blade, b.Blade, t) };
            }
        }

        const float BladeLength = 1.1f;
        const float JumpHeight = 0.7f;
        const float GuardPoseSpeed = 18f;

        public int Index;
        public MatchRunner Runner;
        public Color BodyColor = Color.gray;
        public Color BladeColor = Color.cyan;
        public FighterAnimSet Anims;

        Transform _body;
        Transform _hand;
        Renderer _bodyRenderer;
        Material _bodyMaterial;
        FighterAnimator _animator;
        Renderer[] _characterRenderers;
        MaterialPropertyBlock _tint;
        Pose _shownGuard;
        float _flash;
        Color _flashColor;

        public Vector3 Position { get { return transform.position; } }

        void Start()
        {
            if (!BuildCharacter()) BuildMannequin();
            Runner.EventRaised += OnMatchEvent;
            var f = Runner.State.Fighters[Index];
            _shownGuard = GuardPose(f.Guard, f.Stance);
        }

        void OnDestroy()
        {
            if (Runner != null) Runner.EventRaised -= OnMatchEvent;
            if (_animator != null) _animator.Destroy();
        }

        bool BuildCharacter()
        {
            if (Anims == null || Anims.Character == null) return false;

            var character = Instantiate(Anims.Character, transform, false);
            character.name = "Character";
            character.transform.localScale = Vector3.one * Anims.CharacterScale;
            var animator = character.GetComponent<Animator>() ?? character.AddComponent<Animator>();
            if (animator.avatar == null || !animator.avatar.isHuman)
            {
                Debug.LogWarning("True Strike: " + Anims.name + "'s character isn't set up as Humanoid. Using the capsule instead.");
                Destroy(character);
                return false;
            }

            _animator = new FighterAnimator(Anims, animator);
            _characterRenderers = character.GetComponentsInChildren<Renderer>();
            _tint = new MaterialPropertyBlock();

            // Seat the hilt in the palm with the blade coming out past the thumb, whatever the rig's bone axes.
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            var middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var thumb = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            _hand = new GameObject("Hand").transform;
            _hand.SetParent(hand, false);
            Vector3 fingers = middle != null ? hand.InverseTransformPoint(middle.position) : Vector3.up * 0.08f;
            Vector3 thumbSide = thumb != null ? hand.InverseTransformPoint(thumb.position) : Vector3.forward;
            Vector3 blade = Vector3.ProjectOnPlane(thumbSide, fingers).normalized;
            if (blade.sqrMagnitude < 0.5f) blade = Vector3.forward;
            // Slide the hilt back so the fist sits mid-grip, leaving room for a second hand.
            Vector3 pommelRoom = hand.InverseTransformVector(hand.TransformDirection(blade) * 0.1f);
            _hand.localPosition = fingers * 0.55f - pommelRoom + Anims.GripPosition;
            _hand.localRotation = Quaternion.Euler(Anims.GripRotation) * Quaternion.FromToRotation(Vector3.up, blade);
            // The hilt and blade are built in world units; undo the rig's scale.
            _hand.localScale = new Vector3(1f / hand.lossyScale.x, 1f / hand.lossyScale.y, 1f / hand.lossyScale.z);
            BuildBlade();
            return true;
        }

        void BuildMannequin()
        {
            _body = Primitive(PrimitiveType.Capsule, transform, new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 0.9f, 0.4f)).transform;
            _bodyRenderer = _body.GetComponent<Renderer>();
            _bodyMaterial = Materials.Lit(BodyColor);
            _bodyRenderer.sharedMaterial = _bodyMaterial;

            var head = Primitive(PrimitiveType.Sphere, _body, new Vector3(0f, 0.75f, 0f), new Vector3(0.6f, 0.3f, 0.75f));
            head.GetComponent<Renderer>().sharedMaterial = _bodyMaterial;

            // A visor shows which way the fighter faces.
            var visor = Primitive(PrimitiveType.Cube, head.transform, new Vector3(0f, 0.05f, 0.42f), new Vector3(0.8f, 0.25f, 0.2f));
            visor.GetComponent<Renderer>().sharedMaterial = Materials.Unlit(BladeColor * 0.8f);

            _hand = new GameObject("Hand").transform;
            _hand.SetParent(transform, false);
            BuildBlade();
        }

        void BuildBlade()
        {
            var hilt = Primitive(PrimitiveType.Cylinder, _hand, new Vector3(0f, 0.12f, 0f), new Vector3(0.05f, 0.14f, 0.05f));
            hilt.GetComponent<Renderer>().sharedMaterial = Materials.Lit(new Color(0.25f, 0.25f, 0.28f));

            var blade = Primitive(PrimitiveType.Cylinder, _hand, new Vector3(0f, 0.26f + BladeLength / 2f, 0f), new Vector3(0.045f, BladeLength / 2f, 0.045f));
            blade.GetComponent<Renderer>().sharedMaterial = Materials.Unlit(Color.Lerp(BladeColor, Color.white, 0.55f));

            var tip = new GameObject("Tip").transform;
            tip.SetParent(_hand, false);
            tip.localPosition = new Vector3(0f, 0.26f + BladeLength * 0.6f, 0f);
            var trail = tip.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.12f;
            trail.widthMultiplier = BladeLength * 0.8f;
            trail.minVertexDistance = 0.02f;
            trail.sharedMaterial = Materials.Trail();
            trail.colorGradient = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(BladeColor, 0f), new GradientColorKey(BladeColor, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) },
            };
        }

        static GameObject Primitive(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            return go;
        }

        void OnMatchEvent(MatchEvent e)
        {
            switch (e.Type)
            {
                case MatchEventType.CleanHit:
                case MatchEventType.Wound:
                    if (e.Target == Index) Flash(new Color(1f, 0.2f, 0.15f));
                    break;
                case MatchEventType.Block:
                case MatchEventType.BackBlock:
                    if (e.Target == Index) Flash(new Color(0.4f, 0.7f, 1f));
                    break;
                case MatchEventType.Parry:
                    if (e.Target == Index) Flash(new Color(1f, 0.95f, 0.4f));
                    break;
                case MatchEventType.Clash:
                    Flash(Color.white);
                    break;
                case MatchEventType.GuardBroken:
                    if (e.Target == Index) Flash(new Color(1f, 0.5f, 0f));
                    break;
            }
        }

        void Flash(Color color)
        {
            _flash = 1f;
            _flashColor = color;
        }

        void LateUpdate()
        {
            var prev = Runner.PreviousState.Fighters[Index];
            var cur = Runner.State.Fighters[Index];
            float blend = Runner.Blend;

            var facing = Vector3.Slerp(MatchRunner.ToWorldDirection(prev.Facing), MatchRunner.ToWorldDirection(cur.Facing), blend);
            if (cur.Action == FighterAction.Attack) facing = MatchRunner.ToWorldDirection(cur.AttackFacing);
            if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing, Vector3.up);

            var pos = Vector3.Lerp(MatchRunner.ToWorld(prev.Pos), MatchRunner.ToWorld(cur.Pos), blend);
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 4f);

            if (_animator != null)
            {
                bool clipShowsAction = _animator.Evaluate(prev, cur, blend, Time.deltaTime);
                pos.y = clipShowsAction ? 0f : Height(cur, blend);
                transform.position = pos;
                foreach (var r in _characterRenderers)
                {
                    r.GetPropertyBlock(_tint);
                    var tint = Color.Lerp(Color.white, _flashColor, _flash * 0.8f);
                    _tint.SetColor("_Color", tint);
                    _tint.SetColor("_BaseColor", tint);
                    r.SetPropertyBlock(_tint);
                }
                return;
            }

            pos.y = Height(cur, blend);
            transform.position = pos;

            _shownGuard = Pose.Lerp(_shownGuard, GuardPose(cur.Guard, cur.Stance), 1f - Mathf.Exp(-GuardPoseSpeed * Time.deltaTime));
            var pose = CurrentPose(cur, blend);
            _hand.localPosition = pose.Hand;
            _hand.localRotation = Quaternion.FromToRotation(Vector3.up, pose.Blade);

            _body.localRotation = Quaternion.Euler(BodyLean(cur), 0f, 0f);
            _bodyMaterial.color = Color.Lerp(BodyColor, _flashColor, _flash * 0.8f);
        }

        static float Height(FighterState f, float blend)
        {
            float frame = f.ActionFrame + blend;
            if (f.Action == FighterAction.Jump)
                return JumpHeight * Mathf.Sin(Mathf.PI * Mathf.Clamp01(frame / Tuning.JumpFrames));
            if (f.Action == FighterAction.Attack && f.Move == MoveId.JumpAttack)
                return JumpHeight * 0.8f * Mathf.Clamp01(1f - frame / (Tuning.JumpAttackAirFrames + 4f));
            return 0f;
        }

        static float BodyLean(FighterState f)
        {
            switch (f.Action)
            {
                case FighterAction.Stagger: return -15f;
                case FighterAction.Grabbed: return -10f;
                case FighterAction.Holding: return 12f;
                case FighterAction.Attack: return f.ActionFrame > f.AttackStartup ? 10f : -4f;
                default: return 0f;
            }
        }

        Pose CurrentPose(FighterState f, float blend)
        {
            float side = f.Stance == Stance.Right ? 1f : -1f;
            switch (f.Action)
            {
                case FighterAction.Attack:
                    return AttackPose(f, blend, side);
                case FighterAction.Stagger:
                case FighterAction.Grabbed:
                    return new Pose(side * 0.4f, 0.9f, 0.1f, side * 0.5f, 0.6f, -0.4f);
                case FighterAction.Holding:
                    return new Pose(side * 0.4f, 1.0f, 0.2f, side * 0.3f, 1f, 0f);
                default:
                    return _shownGuard;
            }
        }

        Pose AttackPose(FighterState f, float blend, float side)
        {
            var move = Forms.Get(f.Form)[f.Move];
            Pose windup, strike;
            StrikePoses(move, f.AttackDir, side, out windup, out strike);

            float frame = f.ActionFrame - 1 + blend;
            float startup = f.AttackStartup;
            float active = move.Active;
            if (frame < startup)
            {
                // Reach the wind-up early in the startup, then hold it so the direction can be read.
                return Pose.Lerp(_shownGuard, windup, Mathf.SmoothStep(0f, 1f, frame / (startup * 0.45f)));
            }
            if (frame < startup + active)
            {
                return Pose.Lerp(windup, strike, Mathf.Clamp01((frame - startup + 1f) / active));
            }
            float recovery = Mathf.Max(1f, move.Recovery);
            return Pose.Lerp(strike, _shownGuard, Mathf.SmoothStep(0f, 1f, (frame - startup - active) / recovery));
        }

        static void StrikePoses(MoveDef move, Dir dir, float side, out Pose windup, out Pose strike)
        {
            if (move.IsGuardBreak)
            {
                windup = new Pose(side * 0.4f, 1.0f, 0.0f, side * 0.3f, 1f, -0.2f);
                strike = new Pose(side * 0.4f, 1.0f, 0.3f, side * 0.3f, 1f, 0f);
                return;
            }
            switch (Simulation.ShapeOf(move, dir))
            {
                case HitShape.Thrust:
                    windup = new Pose(side * 0.3f, 1.2f, -0.15f, 0f, 0.1f, 1f);
                    strike = new Pose(side * 0.1f, 1.25f, 0.8f, 0f, 0f, 1f);
                    return;
                case HitShape.Vertical:
                    windup = new Pose(side * 0.15f, 1.75f, 0.05f, 0f, 0.7f, -0.7f);
                    strike = new Pose(0f, 1.0f, 0.55f, 0f, -0.2f, 1f);
                    return;
                case HitShape.Low:
                    windup = new Pose(side * 0.5f, 0.9f, 0f, side, -0.5f, -0.2f);
                    strike = new Pose(-side * 0.3f, 0.6f, 0.6f, -side * 0.8f, -0.4f, 0.5f);
                    return;
                default:
                {
                    // A horizontal from the attacker's right sweeps across to their left, and vice versa.
                    float from = dir == Dir.Right ? 1f : -1f;
                    windup = new Pose(from * 0.55f, 1.3f, 0.05f, from, 0.3f, -0.2f);
                    strike = new Pose(-from * 0.35f, 1.2f, 0.55f, -from * 0.8f, 0f, 0.6f);
                    return;
                }
            }
        }

        static Pose GuardPose(Dir guard, Stance stance)
        {
            float side = stance == Stance.Right ? 1f : -1f;
            switch (guard)
            {
                case Dir.High:
                    return new Pose(0f, 1.65f, 0.3f, -side, 0.25f, 0.15f);
                case Dir.Low:
                    return new Pose(side * 0.3f, 0.95f, 0.45f, 0f, -0.8f, 0.6f);
                default:
                {
                    float guardSide = guard == Dir.Right ? 1f : -1f;
                    bool offSide = guard == stance.OffSide();
                    if (offSide)
                    {
                        // A back block: the sword arm crosses the body and the blade covers the far side.
                        return new Pose(guardSide * 0.3f, 1.1f, 0.15f, guardSide * 0.45f, 1f, -0.35f);
                    }
                    return new Pose(guardSide * 0.45f, 1.05f, 0.35f, guardSide * 0.15f, 1f, 0.1f);
                }
            }
        }
    }
}
