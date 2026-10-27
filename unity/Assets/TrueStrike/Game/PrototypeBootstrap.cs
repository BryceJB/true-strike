using TrueStrike.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace TrueStrike.Game
{
    /// <summary>
    /// Builds the whole greybox prototype when you press Play: arena, light, two fighters,
    /// cameras, controls and the HUD. Put it on one empty object in an otherwise empty scene
    /// (the menu item True Strike > Open Prototype Scene does this for you).
    /// </summary>
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        public FormId Player1Form = FormId.Heron;
        public FormId Player2Form = FormId.Tiger;
        public Color WardenBlade = new Color(0.25f, 0.65f, 1f);
        public Color AshenBlade = new Color(1f, 0.3f, 0.15f);

        void Start()
        {
            foreach (var existing in FindObjectsByType<Camera>(FindObjectsSortMode.None)) existing.gameObject.SetActive(false);

            BuildLight();
            BuildArena();

            var runner = new GameObject("Match").AddComponent<MatchRunner>();
            runner.Player1Form = Player1Form;
            runner.Player2Form = Player2Form;
            runner.Restart();

            var dummy = AssignInputs(runner, out bool splitScreen);

            var p1 = BuildFighter(runner, 0, new Color(0.62f, 0.66f, 0.72f), WardenBlade);
            var p2 = BuildFighter(runner, 1, new Color(0.72f, 0.58f, 0.42f), AshenBlade);

            BuildCamera(runner, 0, p1, p2, splitScreen ? new Rect(0f, 0f, 0.5f, 1f) : new Rect(0f, 0f, 1f, 1f), true);
            if (splitScreen) BuildCamera(runner, 1, p2, p1, new Rect(0.5f, 0f, 0.5f, 1f), false);

            var log = gameObject.AddComponent<MatchLog>();
            log.Runner = runner;

            var hud = gameObject.AddComponent<DuelHud>();
            hud.Runner = runner;
            hud.Log = log;
            hud.Dummy = dummy;
            hud.SplitScreen = splitScreen;
        }

        /// <summary>
        /// Two gamepads: one each. One gamepad: keyboard for P1, gamepad for P2.
        /// No gamepads: keyboard for P1 against a practice dummy.
        /// </summary>
        static PracticeDummy AssignInputs(MatchRunner runner, out bool splitScreen)
        {
            int pads = 0;
#if ENABLE_INPUT_SYSTEM
            pads = Gamepad.all.Count;
            if (pads >= 2)
            {
                runner.Inputs[0] = new GamepadInput(0);
                runner.Inputs[1] = new GamepadInput(1);
                splitScreen = true;
                return null;
            }
            if (pads == 1)
            {
                runner.Inputs[0] = new KeyboardMouseInput();
                runner.Inputs[1] = new GamepadInput(0);
                splitScreen = true;
                return null;
            }
#else
            Debug.Log("True Strike: gamepads need the Input System package. Using keyboard and mouse against the practice dummy.");
#endif
            var dummy = new PracticeDummy();
            runner.Inputs[0] = new KeyboardMouseInput();
            runner.Inputs[1] = dummy;
            splitScreen = pads > 1;
            return dummy;
        }

        static void BuildLight()
        {
            if (FindFirstObjectByType<Light>() != null) return;
            var light = new GameObject("Sun").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static void BuildArena()
        {
            float size = Tuning.ArenaHalfSizeMm * 2 / 1000f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Arena floor";
            floor.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
            floor.GetComponent<Renderer>().sharedMaterial = Materials.Checker(new Color(0.42f, 0.43f, 0.46f), new Color(0.36f, 0.37f, 0.4f), size);

            var edge = Materials.Lit(new Color(0.2f, 0.2f, 0.22f));
            float half = size / 2f;
            Wall(new Vector3(0f, 0.1f, half), new Vector3(size, 0.2f, 0.1f), edge);
            Wall(new Vector3(0f, 0.1f, -half), new Vector3(size, 0.2f, 0.1f), edge);
            Wall(new Vector3(half, 0.1f, 0f), new Vector3(0.1f, 0.2f, size), edge);
            Wall(new Vector3(-half, 0.1f, 0f), new Vector3(0.1f, 0.2f, size), edge);
        }

        static void Wall(Vector3 pos, Vector3 scale, Material material)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Arena edge";
            wall.transform.position = pos;
            wall.transform.localScale = scale;
            wall.GetComponent<Renderer>().sharedMaterial = material;
        }

        static FighterView BuildFighter(MatchRunner runner, int index, Color body, Color blade)
        {
            var view = new GameObject("P" + (index + 1)).AddComponent<FighterView>();
            view.Index = index;
            view.Runner = runner;
            view.BodyColor = body;
            view.BladeColor = blade;
            // Filled in by True Strike > Build Animation Sets. Without one the fighter is a capsule.
            view.Anims = Resources.Load<FighterAnimSet>(FighterAnimSet.ResourceFolder + "/" + runner.State.Fighters[index].Form);
            view.transform.position = MatchRunner.ToWorld(runner.State.Fighters[index].Pos);
            return view;
        }

        static void BuildCamera(MatchRunner runner, int index, FighterView self, FighterView opponent, Rect viewport, bool listener)
        {
            var go = new GameObject("Camera P" + (index + 1));
            var cam = go.AddComponent<Camera>();
            cam.rect = viewport;
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            if (listener) go.AddComponent<AudioListener>();
            var duel = go.AddComponent<DuelCamera>();
            duel.Runner = runner;
            duel.Self = self;
            duel.Opponent = opponent;
            duel.Index = index;
        }
    }
}
