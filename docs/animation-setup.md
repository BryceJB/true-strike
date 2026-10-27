# Animation setup

The fighters are animated with free Mixamo clips. The game doesn't play them freely: every
frame it sets each clip's time from the simulation, so an attack's wind-up lasts exactly the
move's startup frames and the blade lands on the first active frame. Change a move's frame data
and its animation speeds up or slows down to match.

Without any clips the prototype still runs with the capsule mannequins.

## 1. Download from Mixamo

Sign in at [mixamo.com](https://www.mixamo.com) with a free Adobe account. Pick one character
(Y Bot or X Bot is fine for now) and use it for every download.

Download settings for every file:

- Format: **FBX for Unity (.fbx)**
- Skin: **With Skin**
- Frames per second: **30**, keyframe reduction: **none**
- Tick **In Place** whenever the animation offers it

Rename each file to its **role** (the first column) and put it in the folder shown. The
search terms are starting points: pick whatever reads best for the form.

### `Assets/TrueStrike/Animations/Mixamo/`

| File | What it is |
|---|---|
| `Character.fbx` | The character itself, downloaded in T-pose with no animation |

### `Assets/TrueStrike/Animations/Mixamo/Shared/` (both forms)

| Role | Mixamo search | Needed for first test |
|---|---|---|
| `Idle` | "great sword idle", "sword and shield idle" | yes |
| `WalkForward` | "great sword walk" | yes |
| `WalkBack` | "great sword walk" with the back variant, or "walking backwards" | |
| `StrafeRight` | "great sword strafe" | yes |
| `GuardHigh` | "sword and shield block idle", "great sword blocking" | yes |
| `GuardLow` | a low block pose | yes |
| `GuardRight` | a side block pose | yes |
| `BackBlockRight` | a block with the sword across the body | |
| `BlockImpact` | "sword and shield block", "great sword impact" | |
| `Stagger` | "sword and shield impact", "stumble backwards" | |
| `HitReact` | "hit reaction", "standing react large" | yes |
| `Death` | "sword and shield death", "dying" | yes |
| `DodgeRight` | "standing dodge right", "dodging right" | yes |
| `Backstep` | "standing dodge backward" | |
| `Jump` | "jump" (in place) | yes |
| `StanceSwitch` | "great sword 180 turn" or a short step | |
| `Grabbed` | "shoved reaction" | |

Anything ending in `Right` gets a mirrored `Left` copy automatically, so you only need
`StrafeLeft`, `GuardLeft` and the rest if the mirrored version looks wrong.

### `Assets/TrueStrike/Animations/Mixamo/Heron/` (light, fencing-style)

| Role | Mixamo search | Needed for first test |
|---|---|---|
| `Light_Right` | "stable sword outward slash" | yes |
| `Light_High` | "standing melee attack downward" | yes |
| `Heavy_Right` | "standing melee attack horizontal" | |
| `Heavy_High` | "sword and shield slash" | yes |
| `Thrust` | "sword thrust", "stab" | yes |
| `Lunge` | a lunging stab | |
| `Low` | "standing melee attack 360 low" | |
| `GuardBreak` | "sword and shield kick" | |
| `JumpAttack` | "standing melee run jump attack" | |
| `Riposte` | a quick slash | |

### `Assets/TrueStrike/Animations/Mixamo/Tiger/` (heavy, two-handed)

| Role | Mixamo search | Needed for first test |
|---|---|---|
| `Light_Right` | "great sword slash" | yes |
| `Light_High` | "great sword slash" (overhead) | yes |
| `Heavy_Right` | "great sword high spin attack" | |
| `Heavy_High` | "great sword jump attack" (in place) | yes |
| `Smash` | a big overhead chop | |
| `Thrust` | "great sword thrust" | yes |
| `Low` | "great sword slide attack", a leg sweep | |
| `GuardBreak` | "great sword kick", a shoulder charge | |
| `JumpAttack` | "great sword jump attack" | |
| `Retaliate` | a fast counter slash | |

A form folder can also hold its own `Idle`, `GuardHigh` and so on, which win over `Shared`.
Attacks that come from the left use `Light_Left`, `Heavy_Left` and so on, or the mirrored
`_Right` clip when there isn't one. A move with no clip borrows a similar one (a Smash uses
the Heavy, a Lunge uses the Thrust) until it gets its own.

## 2. Build the animation sets

1. In Unity, click **True Strike > Build Animation Sets**. Unity sets the files up as humanoid,
   in-place clips, then writes one set per form to `Animations/Resources/TrueStrikeAnims/`.
2. Press Play.

Run the menu again after adding or swapping files.

## 3. Fine-tune

Select `Heron` or `Tiger` in `Animations/Resources/TrueStrikeAnims/`. You can change these in the Inspector:

- **Impact Time** for each attack: the second in the clip where the blade lands. It is guessed
  from when the sword hand moves fastest. If a hit looks early or late, change it here. This works while the game runs.
- **Trimming a clip** (for example one hit out of a combo): select its FBX in `Mixamo/`, open the Animation tab, change Start and End, click Apply, then run Build Animation Sets again. The trim is kept on later imports.
- **Grip Position / Grip Rotation** if the blade sits wrong in the hand. These apply the next time you press Play.

These files stay on your machine and are not committed, because Mixamo's terms don't allow
sharing the raw files.
