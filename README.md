# True Strike

A short, intense lightsaber-style dueling game: For Honor's directional guard meets 3D-fighter movement.
Two warrior orders, the Wardens and the Ashen, fight with sacred blades in seven animal-style forms.

This repository holds the combat prototype: Heron against Tiger, two players on one PC, in a grey arena.

## Play the prototype

1. **Install Unity.** Get [Unity Hub](https://unity.com/download), then install a **Unity 6** editor from the Installs tab.
2. **Get the code.** Clone this repository, for example with [GitHub Desktop](https://desktop.github.com/).
3. **Open the project.** In Unity Hub, choose **Add > Add project from disk** and pick the `unity` folder inside the repository.
   If Unity asks about the editor version, continue with the Unity 6 version you installed.
4. **Allow the Input System.** If Unity asks to enable the new Input System backends, click **Yes**. The editor restarts.
   This is what makes gamepads work; without it you can still play with keyboard and mouse.
5. **Start a duel.** In Unity's menu bar, click **True Strike > Open Prototype Scene**, then press **Play** at the top of the editor.

The game picks controls by what's plugged in:

| Gamepads connected | Player 1 | Player 2 | Screen |
| --- | --- | --- | --- |
| None | Keyboard and mouse | Practice dummy | Full screen |
| One | Keyboard and mouse | Gamepad | Split screen |
| Two | Gamepad 1 | Gamepad 2 | Split screen |

Press **F1** in game for the full control list and the debug tools.

### Controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move and circle | WASD | Left stick |
| Guard high, low, left, right | Mouse flick or arrow keys | Right stick |
| Light attack | Left click | RT |
| Heavy attack | Right click | RB |
| Thrust (Heron: hold forward to lunge) | E | X |
| Parry, or feint during your heavy | Q | LB |
| Dodge (sideways with A/D, otherwise back) | Space | B |
| Jump (attack in the air for a jump attack) | C | A |
| Guard break, or escape one | F | Y |
| Switch stance (and camera shoulder) | Tab | LT |

### Debug tools

| Key | What it does |
| --- | --- |
| F1 | Show or hide the help panel |
| F2 | Attack hints: names the guard you need against an incoming attack |
| F3 | Practice dummy behaviour: fixed guards, random guard, or reading your attacks |
| F4 | Frame data for both fighters |
| F5 | Restart the match |
| F6 | Switch between one and two clean hits to win a round |

Every match is logged to a CSV file for playtest analysis; the help panel shows where.

## Animations

The fighters are capsules until you add Mixamo clips. [docs/animation-setup.md](docs/animation-setup.md)
lists what to download and how to name it. Then use **True Strike > Build Animation Sets**.

## How the code is laid out

| Folder | What's in it |
| --- | --- |
| `unity/Assets/TrueStrike/Core` | The combat rules, in plain C# with integer math only. Same inputs always give the same match, which online play and replays will rely on. |
| `unity/Assets/TrueStrike/Game` | The Unity side: fighters, cameras, controls, HUD. It reads the simulation and never changes it. |
| `unity/Assets/TrueStrike/Editor` | The True Strike menu in the Unity editor. |
| `tests/TrueStrike.Core.Tests` | Automated tests for every combat rule. |
| `tools/TrueStrike.Core` | Builds the combat rules outside Unity so the tests can run anywhere. |

All combat numbers (frame data, ranges, focus costs) are in `Core/Forms.cs` and `Core/Tuning.cs`. They are starting values to tune in playtests.

## Run the tests

With the [.NET 8 SDK](https://dotnet.microsoft.com/download) installed:

```
dotnet test tests/TrueStrike.Core.Tests
```

The same tests run on every pull request.
