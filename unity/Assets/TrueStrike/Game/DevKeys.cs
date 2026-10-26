using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TrueStrike.Game
{
    /// <summary>Function keys for prototype tools, read with whichever input system the project uses.</summary>
    public static class DevKeys
    {
        public enum Key
        {
            Help,
            AttackIndicators,
            DummyMode,
            FrameData,
            Restart,
            HitsRule,
        }

        public static bool Pressed(Key key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return false;
            switch (key)
            {
                case Key.Help: return kb.f1Key.wasPressedThisFrame;
                case Key.AttackIndicators: return kb.f2Key.wasPressedThisFrame;
                case Key.DummyMode: return kb.f3Key.wasPressedThisFrame;
                case Key.FrameData: return kb.f4Key.wasPressedThisFrame;
                case Key.Restart: return kb.f5Key.wasPressedThisFrame;
                case Key.HitsRule: return kb.f6Key.wasPressedThisFrame;
            }
            return false;
#else
            switch (key)
            {
                case Key.Help: return Input.GetKeyDown(KeyCode.F1);
                case Key.AttackIndicators: return Input.GetKeyDown(KeyCode.F2);
                case Key.DummyMode: return Input.GetKeyDown(KeyCode.F3);
                case Key.FrameData: return Input.GetKeyDown(KeyCode.F4);
                case Key.Restart: return Input.GetKeyDown(KeyCode.F5);
                case Key.HitsRule: return Input.GetKeyDown(KeyCode.F6);
            }
            return false;
#endif
        }
    }
}
