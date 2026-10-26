using TrueStrike.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TrueStrike.Game
{
    /// <summary>Something that produces a player's input each simulation frame.</summary>
    public interface IInputSource
    {
        string Description { get; }

        /// <summary>Called every screen frame, so presses between simulation frames are not lost.</summary>
        void Poll();

        /// <summary>Called once per simulation frame. Returns and clears the presses collected so far.</summary>
        InputFrame Consume(MatchState state, int fighter);
    }

    /// <summary>Collects presses between simulation frames and turns sticks into guard directions.</summary>
    public abstract class PolledInput : IInputSource
    {
        const float GuardStickThreshold = 0.6f;

        InputButtons _pressed;
        Vector2 _move;
        bool _hasGuard;
        Dir _guard;

        public abstract string Description { get; }

        public void Poll()
        {
            _pressed |= ReadPresses();
            _move = ReadMove();
            if (TryReadGuard(out var guard))
            {
                _guard = guard;
                _hasGuard = true;
            }
        }

        public InputFrame Consume(MatchState state, int fighter)
        {
            var frame = new InputFrame
            {
                MoveX = (sbyte)Mathf.RoundToInt(Mathf.Clamp(_move.x, -1f, 1f) * 100f),
                MoveY = (sbyte)Mathf.RoundToInt(Mathf.Clamp(_move.y, -1f, 1f) * 100f),
                HasGuard = _hasGuard,
                Guard = _guard,
                Buttons = _pressed,
            };
            _pressed = InputButtons.None;
            _hasGuard = false;
            return frame;
        }

        protected abstract InputButtons ReadPresses();
        protected abstract Vector2 ReadMove();
        protected abstract bool TryReadGuard(out Dir guard);

        /// <summary>Picks a guard direction from a stick, or none if it is near the centre.</summary>
        protected static bool StickToGuard(Vector2 stick, float threshold, out Dir guard)
        {
            guard = Dir.High;
            if (stick.magnitude < threshold) return false;
            if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) guard = stick.x > 0 ? Dir.Right : Dir.Left;
            else guard = stick.y > 0 ? Dir.High : Dir.Low;
            return true;
        }

        protected static bool StickToGuard(Vector2 stick, out Dir guard)
        {
            return StickToGuard(stick, GuardStickThreshold, out guard);
        }
    }

    /// <summary>
    /// Keyboard and mouse: WASD to move, mouse flicks or arrow keys to guard,
    /// left and right click for light and heavy.
    /// </summary>
    public sealed class KeyboardMouseInput : PolledInput
    {
        /// <summary>Mouse travel, in pixels, that counts as a guard flick.</summary>
        public float MouseFlickPixels = 40f;

        Vector2 _mouseTravel;

        public override string Description { get { return "Keyboard and mouse"; } }

#if ENABLE_INPUT_SYSTEM
        protected override InputButtons ReadPresses()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var b = InputButtons.None;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) b |= InputButtons.Light;
                if (mouse.rightButton.wasPressedThisFrame) b |= InputButtons.Heavy;
                if (mouse.middleButton.wasPressedThisFrame) b |= InputButtons.Thrust;
            }
            if (kb != null)
            {
                if (kb.jKey.wasPressedThisFrame) b |= InputButtons.Light;
                if (kb.kKey.wasPressedThisFrame) b |= InputButtons.Heavy;
                if (kb.eKey.wasPressedThisFrame) b |= InputButtons.Thrust;
                if (kb.qKey.wasPressedThisFrame) b |= InputButtons.Parry;
                if (kb.spaceKey.wasPressedThisFrame) b |= InputButtons.Dodge;
                if (kb.cKey.wasPressedThisFrame) b |= InputButtons.Jump;
                if (kb.fKey.wasPressedThisFrame) b |= InputButtons.GuardBreak;
                if (kb.tabKey.wasPressedThisFrame) b |= InputButtons.StanceSwitch;
            }
            return b;
        }

        protected override Vector2 ReadMove()
        {
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
        }

        protected override bool TryReadGuard(out Dir guard)
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed) { guard = Dir.High; return true; }
                if (kb.downArrowKey.isPressed) { guard = Dir.Low; return true; }
                if (kb.leftArrowKey.isPressed) { guard = Dir.Left; return true; }
                if (kb.rightArrowKey.isPressed) { guard = Dir.Right; return true; }
            }
            var mouse = Mouse.current;
            return MouseFlick(mouse != null ? mouse.delta.ReadValue() : Vector2.zero, out guard);
        }
#else
        protected override InputButtons ReadPresses()
        {
            var b = InputButtons.None;
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.J)) b |= InputButtons.Light;
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.K)) b |= InputButtons.Heavy;
            if (Input.GetMouseButtonDown(2) || Input.GetKeyDown(KeyCode.E)) b |= InputButtons.Thrust;
            if (Input.GetKeyDown(KeyCode.Q)) b |= InputButtons.Parry;
            if (Input.GetKeyDown(KeyCode.Space)) b |= InputButtons.Dodge;
            if (Input.GetKeyDown(KeyCode.C)) b |= InputButtons.Jump;
            if (Input.GetKeyDown(KeyCode.F)) b |= InputButtons.GuardBreak;
            if (Input.GetKeyDown(KeyCode.Tab)) b |= InputButtons.StanceSwitch;
            return b;
        }

        protected override Vector2 ReadMove()
        {
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            return new Vector2(x, y);
        }

        protected override bool TryReadGuard(out Dir guard)
        {
            if (Input.GetKey(KeyCode.UpArrow)) { guard = Dir.High; return true; }
            if (Input.GetKey(KeyCode.DownArrow)) { guard = Dir.Low; return true; }
            if (Input.GetKey(KeyCode.LeftArrow)) { guard = Dir.Left; return true; }
            if (Input.GetKey(KeyCode.RightArrow)) { guard = Dir.Right; return true; }
            return MouseFlick(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f, out guard);
        }
#endif

        bool MouseFlick(Vector2 delta, out Dir guard)
        {
            _mouseTravel += delta;
            if (StickToGuard(_mouseTravel, MouseFlickPixels, out guard))
            {
                _mouseTravel = Vector2.zero;
                return true;
            }
            // Let small drifting movements fade so they never add up to a flick.
            _mouseTravel *= 0.85f;
            return false;
        }
    }

#if ENABLE_INPUT_SYSTEM
    /// <summary>
    /// A gamepad: left stick moves, right stick guards, RT light, RB heavy, LB parry,
    /// A jump, B dodge, X thrust, Y guard break, LT switch stance.
    /// </summary>
    public sealed class GamepadInput : PolledInput
    {
        readonly int _index;

        public GamepadInput(int index)
        {
            _index = index;
        }

        public override string Description { get { return "Gamepad " + (_index + 1); } }

        Gamepad Pad { get { return _index < Gamepad.all.Count ? Gamepad.all[_index] : null; } }

        protected override InputButtons ReadPresses()
        {
            var pad = Pad;
            if (pad == null) return InputButtons.None;
            var b = InputButtons.None;
            if (pad.rightTrigger.wasPressedThisFrame) b |= InputButtons.Light;
            if (pad.rightShoulder.wasPressedThisFrame) b |= InputButtons.Heavy;
            if (pad.leftShoulder.wasPressedThisFrame) b |= InputButtons.Parry;
            if (pad.buttonSouth.wasPressedThisFrame) b |= InputButtons.Jump;
            if (pad.buttonEast.wasPressedThisFrame) b |= InputButtons.Dodge;
            if (pad.buttonWest.wasPressedThisFrame) b |= InputButtons.Thrust;
            if (pad.buttonNorth.wasPressedThisFrame) b |= InputButtons.GuardBreak;
            if (pad.leftTrigger.wasPressedThisFrame) b |= InputButtons.StanceSwitch;
            return b;
        }

        protected override Vector2 ReadMove()
        {
            var pad = Pad;
            return pad != null ? pad.leftStick.ReadValue() : Vector2.zero;
        }

        protected override bool TryReadGuard(out Dir guard)
        {
            var pad = Pad;
            guard = Dir.High;
            return pad != null && StickToGuard(pad.rightStick.ReadValue(), out guard);
        }
    }
#endif

    /// <summary>A practice opponent that only guards, so you can test attacks alone.</summary>
    public sealed class PracticeDummy : IInputSource
    {
        public enum Mode
        {
            GuardHigh,
            GuardLeft,
            GuardRight,
            GuardLow,
            /// <summary>Changes guard every two seconds.</summary>
            RandomGuard,
            /// <summary>Guards against whatever attack is coming, as soon as it starts.</summary>
            ReadsAttacks,
        }

        public Mode Current = Mode.RandomGuard;

        static readonly Dir[] Dirs = { Dir.High, Dir.Left, Dir.Right, Dir.Low };
        int _randomIndex;

        public string Description { get { return "Practice dummy (" + Current + ")"; } }

        public void Poll()
        {
        }

        public void NextMode()
        {
            Current = (Mode)(((int)Current + 1) % 6);
        }

        public InputFrame Consume(MatchState state, int fighter)
        {
            var frame = new InputFrame { HasGuard = true };
            switch (Current)
            {
                case Mode.GuardHigh: frame.Guard = Dir.High; break;
                case Mode.GuardLeft: frame.Guard = Dir.Left; break;
                case Mode.GuardRight: frame.Guard = Dir.Right; break;
                case Mode.GuardLow: frame.Guard = Dir.Low; break;
                case Mode.RandomGuard:
                    if (state.Frame % 120 == 0) _randomIndex = (_randomIndex + 1 + state.Frame / 120 % 3) % 4;
                    frame.Guard = Dirs[_randomIndex];
                    break;
                case Mode.ReadsAttacks:
                    var attacker = state.Fighters[1 - fighter];
                    var me = state.Fighters[fighter];
                    frame.Guard = me.Guard;
                    if (attacker.Action == FighterAction.Attack)
                    {
                        var move = Forms.Get(attacker.Form)[attacker.Move];
                        var shape = Simulation.ShapeOf(move, attacker.AttackDir);
                        if (shape == HitShape.Low) frame.Guard = Dir.Low;
                        else if (shape != HitShape.Thrust) frame.Guard = attacker.AttackDir.GuardNeededAgainst();
                    }
                    break;
            }
            return frame;
        }
    }
}
