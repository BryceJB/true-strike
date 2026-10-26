using System.Text;
using TrueStrike.Core;
using UnityEngine;

namespace TrueStrike.Game
{
    /// <summary>
    /// Prototype heads-up display and debug tools, drawn with Unity's simple immediate-mode GUI.
    /// F1 help, F2 attack indicators, F3 dummy behaviour, F4 frame data, F5 restart, F6 hits rule.
    /// </summary>
    public sealed class DuelHud : MonoBehaviour
    {
        public MatchRunner Runner;
        public MatchLog Log;
        public PracticeDummy Dummy;
        public bool SplitScreen;

        bool _showHelp = true;
        bool _showIndicators = true;
        bool _showFrameData;

        GUIStyle _label;
        GUIStyle _big;
        GUIStyle _banner;
        GUIStyle _box;
        Texture2D _white;

        static readonly Color FocusColor = new Color(0.3f, 0.8f, 1f);
        static readonly Color WoundColor = new Color(1f, 0.35f, 0.25f);

        void Update()
        {
            if (DevKeys.Pressed(DevKeys.Key.Help)) _showHelp = !_showHelp;
            if (DevKeys.Pressed(DevKeys.Key.AttackIndicators)) _showIndicators = !_showIndicators;
            if (DevKeys.Pressed(DevKeys.Key.FrameData)) _showFrameData = !_showFrameData;
            if (DevKeys.Pressed(DevKeys.Key.DummyMode) && Dummy != null) Dummy.NextMode();
            if (DevKeys.Pressed(DevKeys.Key.Restart)) Runner.Restart();
            if (DevKeys.Pressed(DevKeys.Key.HitsRule))
            {
                Runner.CleanHitsToWin = Runner.CleanHitsToWin == 1 ? 2 : 1;
                Runner.Restart();
            }
        }

        void EnsureStyles()
        {
            if (_label != null) return;
            _white = Texture2D.whiteTexture;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            _label.normal.textColor = Color.white;
            _big = new GUIStyle(_label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _banner = new GUIStyle(_big) { fontSize = 46 };
            _box = new GUIStyle(GUI.skin.box) { fontSize = 14, alignment = TextAnchor.UpperLeft, richText = true, wordWrap = true };
            _box.normal.textColor = Color.white;
        }

        void OnGUI()
        {
            EnsureStyles();
            var s = Runner.State;
            float w = Screen.width;
            float h = Screen.height;

            if (SplitScreen)
            {
                DrawPlayer(s, 0, new Rect(0f, 0f, w / 2f, h));
                DrawPlayer(s, 1, new Rect(w / 2f, 0f, w / 2f, h));
                Fill(new Rect(w / 2f - 1f, 0f, 2f, h), new Color(0f, 0f, 0f, 0.6f));
            }
            else
            {
                DrawPlayer(s, 0, new Rect(0f, 0f, w, h));
                DrawCompactInfo(s, 1, new Rect(w - 340f, 10f, 330f, 120f));
            }

            DrawCentre(s, w, h);
            DrawEvents(new Rect(10f, h - 190f, 360f, 180f));
            if (_showHelp) DrawHelp(new Rect(w / 2f - 330f, h / 2f - 230f, 660f, 460f));
        }

        void DrawPlayer(MatchState s, int i, Rect area)
        {
            var f = s.Fighters[i];
            var form = Forms.Get(f.Form);
            var input = Runner.Inputs[i];
            float x = area.x + 16f;
            float y = area.y + 14f;

            GUI.Label(new Rect(x, y, area.width, 24f), "<b>P" + (i + 1) + "  " + form.Name + "</b>   <size=12>" + (input != null ? input.Description : "") + "</size>", _label);
            y += 26f;
            Bar(new Rect(x, y, 220f, 12f), f.Focus / (float)Tuning.FocusMax, FocusColor);
            GUI.Label(new Rect(x + 228f, y - 5f, 120f, 22f), "<size=12>focus</size>", _label);
            y += 18f;
            GUI.Label(new Rect(x, y, area.width, 22f), "Stance: " + (f.Stance == Stance.Right ? "right" : "left") + " shoulder    Guard: <b>" + GuardText(f) + "</b>", _label);
            y += 22f;
            string hits = Runner.CleanHitsToWin > 1 ? "    Hits taken: " + f.CleanHitsTaken + "/" + Runner.CleanHitsToWin : "";
            GUI.Label(new Rect(x, y, area.width, 22f), "Wounds: " + Pips(f.Wounds, Tuning.WoundsToLoseRound) + hits, _label);
            y += 22f;

            if (_showFrameData) GUI.Label(new Rect(x, y, area.width, 22f), "<size=13>" + FrameData(f) + "</size>", _label);

            if (_showIndicators && s.Phase == RoundPhase.Fighting) DrawIncoming(s, i, area);
        }

        void DrawCompactInfo(MatchState s, int i, Rect area)
        {
            var f = s.Fighters[i];
            var input = Runner.Inputs[i];
            Fill(area, new Color(0f, 0f, 0f, 0.35f));
            var text = "<b>P" + (i + 1) + "  " + Forms.Get(f.Form).Name + "</b>  <size=12>" + (input != null ? input.Description : "") + "</size>\n"
                + "Guard: " + GuardText(f) + "   Wounds: " + Pips(f.Wounds, Tuning.WoundsToLoseRound);
            GUI.Label(new Rect(area.x + 8f, area.y + 6f, area.width - 16f, 50f), text, _label);
            Bar(new Rect(area.x + 8f, area.y + 60f, 200f, 10f), f.Focus / (float)Tuning.FocusMax, FocusColor);
            if (_showFrameData) GUI.Label(new Rect(area.x + 8f, area.y + 76f, area.width - 16f, 40f), "<size=12>" + FrameData(f) + "</size>", _label);
        }

        /// <summary>Practice aid: names the guard you need against an attack that is winding up.</summary>
        void DrawIncoming(MatchState s, int i, Rect area)
        {
            var attacker = s.Fighters[1 - i];
            if (attacker.Action != FighterAction.Attack || attacker.ActionFrame > attacker.AttackStartup) return;
            var move = Forms.Get(attacker.Form)[attacker.Move];
            string text;
            if (move.IsGuardBreak) text = "GUARD BREAK - dodge or attack";
            else
            {
                var shape = Simulation.ShapeOf(move, attacker.AttackDir);
                switch (shape)
                {
                    case HitShape.Thrust: text = "THRUST - any guard, or sidestep"; break;
                    case HitShape.Low: text = "LOW - guard low or jump"; break;
                    default:
                        var needed = attacker.AttackDir.GuardNeededAgainst();
                        bool offSide = needed == s.Fighters[i].Stance.OffSide();
                        text = "Incoming " + needed.ToString().ToUpper() + (offSide ? " (back block)" : "") + (shape == HitShape.Vertical ? " - or sidestep" : "");
                        break;
                }
            }
            GUI.Label(new Rect(area.x, area.y + area.height * 0.62f, area.width, 40f), text, _big);
        }

        void DrawCentre(MatchState s, float w, float h)
        {
            GUI.Label(new Rect(w / 2f - 150f, 8f, 300f, 36f), s.Score[0] + "  -  " + s.Score[1], _big);
            int secondsLeft = Mathf.Max(0, (Tuning.RoundTimeLimitFrames - s.RoundFrame) / Tuning.FramesPerSecond);
            GUI.Label(new Rect(w / 2f - 150f, 40f, 300f, 24f), "<size=14>Round " + s.Round + "   " + secondsLeft + "s   first to " + Runner.Sim.Config.RoundsToWin + "</size>", new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });

            string banner = null;
            switch (s.Phase)
            {
                case RoundPhase.Countdown:
                    banner = s.PhaseFrame < Tuning.CountdownFrames * 2 / 3 ? "Round " + s.Round : "Fight!";
                    break;
                case RoundPhase.Fighting:
                    if (s.PhaseFrame < 30) banner = "Fight!";
                    break;
                case RoundPhase.RoundOver:
                    banner = s.LastRoundWinner < 0 ? "Draw" : "P" + (s.LastRoundWinner + 1) + " takes the round";
                    break;
                case RoundPhase.MatchOver:
                    banner = "P" + (s.Score[0] > s.Score[1] ? 1 : 2) + " wins the duel!\n<size=20>F5 to fight again</size>";
                    break;
            }
            if (banner != null) GUI.Label(new Rect(0f, h * 0.25f, w, 120f), banner, _banner);
        }

        void DrawEvents(Rect area)
        {
            var sb = new StringBuilder();
            for (int i = Runner.RecentEvents.Count - 1; i >= 0; i--)
            {
                var e = Runner.RecentEvents[i];
                if (e.Type == MatchEventType.AttackStarted) continue;
                sb.AppendLine(e.ToString());
            }
            GUI.Label(area, "<size=13>" + sb + "</size>", _label);
        }

        void DrawHelp(Rect area)
        {
            string logPath = Log != null && Log.CurrentFile != null ? Log.CurrentFile : "(not writing)";
            string text =
                "<b><size=18>True Strike prototype</size></b>   <size=12>F1 hides this</size>\n\n" +
                "<b>Keyboard and mouse</b>\n" +
                "WASD move (strafing circles your opponent)   Mouse flick or arrow keys: guard high, low, left, right\n" +
                "Left click light   Right click heavy   E thrust (hold W for Heron's lunge)   Q parry, or feint during a heavy\n" +
                "Space dodge (with A/D sidestep, otherwise backstep)   C jump (attack in the air)   F guard break, or escape one   Tab switch stance\n\n" +
                "<b>Gamepad</b>\n" +
                "Left stick move   Right stick guard   RT light   RB heavy   X thrust   LB parry / feint\n" +
                "B dodge   A jump   Y guard break / escape   LT switch stance\n\n" +
                "<b>Rules</b>  Guard the side the attack comes from. Your off side needs a slower back block and can't parry.\n" +
                "Sidestep beats verticals and thrusts, horizontals catch sidesteps, jump clears low sweeps.\n\n" +
                "<b>Tools</b>  F2 attack hints: " + OnOff(_showIndicators) + "   F3 dummy: " + (Dummy != null ? Dummy.Current.ToString() : "n/a") +
                "   F4 frame data: " + OnOff(_showFrameData) + "\nF5 restart   F6 clean hits to win a round: " + Runner.CleanHitsToWin + "\n\n" +
                "<size=12>Match log: " + logPath + "</size>";
            GUI.Box(area, text, _box);
        }

        static string OnOff(bool on)
        {
            return on ? "on" : "off";
        }

        static string GuardText(FighterState f)
        {
            string text = f.Guard.ToString().ToUpper();
            return f.Guard == f.Stance.OffSide() ? text + " (back block)" : text;
        }

        static string Pips(int count, int max)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < max; i++) sb.Append(i < count ? "<color=#ff5a40>X</color> " : "o ");
            return sb.ToString();
        }

        static string FrameData(FighterState f)
        {
            if (f.Action != FighterAction.Attack) return f.Action + " frame " + f.ActionFrame;
            var move = Forms.Get(f.Form)[f.Move];
            string phase = f.ActionFrame <= f.AttackStartup ? "startup" : (f.ActionFrame <= f.AttackStartup + move.Active ? "ACTIVE" : "recovery");
            return move.Name + " " + f.AttackDir + "  frame " + f.ActionFrame + "/" + (f.AttackStartup + move.Active + move.Recovery) + "  " + phase
                + (f.StringIndex > 0 ? "  string " + (f.StringIndex + 1) : "");
        }

        void Bar(Rect r, float fill, Color color)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.5f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), color);
        }

        void Fill(Rect r, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }
    }
}
