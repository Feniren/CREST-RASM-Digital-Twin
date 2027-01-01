# NC demo — NC programs driving the Intellitek mill

Reads `.nc` programs (ProMill 8000 / CNCBase dialect), plans them, drives the three axes of the
`IntellitekMill_Training` prefab in closed loop, and carves a `Mill_Stock` block per program that
is then set down on an output table under its category. The interpreter is the piece the Digital
Twin's mill station reuses; the job loop is the shape that station will take. Design notes:
`docs/VR_Modules/06_CNCBase_Mockup/05_NC_Interpretation.md`.

The demo scenes are left out of `main` for now. To bring them back:
`git checkout 61401f1 -- "Assets/Members/Colin/NC_Demo/Scenes" "Assets/Members/Colin/NC_Demo/Scenes.meta"` (a commit on the `Colin-Lathe-NC` branch).

## Layout

| Folder | Assembly | Contents |
| --- | --- | --- |
| `NC/` | `NC` (asmdef, no project references) | Parser, planner, cursor, kinematics, program library, machine settings/profile |
| `NC/Tests/Editor/` | `NC.Tests` | 43 EditMode tests, including the shipped programs planning clean |
| `Scripts/` | Assembly-CSharp | Glue that touches `AxisMovement`, `Mill_Doors_Physics` and the Carving components |
| `Editor/` | Assembly-CSharp-Editor | `NC Demo/7 Validate Scene`, `NC Demo/8 Debug - …` |
| `Machine/` | asset | `ProMill_8000.asset` (`NC_Machine_Profile`) |
| `Prefabs/` | assets | `NC_Epoxy_Stock.prefab` (the block: the Digital Twin's epoxy block, 150 x 50 x 100 mm, as a `Mill_Stock` + `Item_Epoxy_Block`), `NC_Stock.prefab` (plain 100 mm block, no longer referenced), `NC_Part_Label.prefab` (table label) |
| `Materials/` | asset | `Epoxy_Stock.mat` - `Assets/Materials/Epoxy.mat` with depth write forced on, so a carved interior sorts; the shared material is untouched |
| `Input/` | asset | `NC_Demo_Input.inputactions` (demo keys; generated wrapper in `Scripts/`) |
| `Scenes/` | scene | `NC_Mill_Demo.unity` — authored; there is no builder |

Programs live in `Assets/StreamingAssets/NC/*.nc` and run in file-name order. The first comment
lines `; KEY: value` fill the program header; `; CATEGORY:` picks the table row.

## Data flow

```mermaid
flowchart LR
    F[".nc files<br/>StreamingAssets/NC"] --> L[NC_Program_Library]
    L --> P[NC_Parser] --> PL["NC_Planner<br/>(NC_Machine_Settings)"] --> C["NC_Cursor<br/>time-based samples"]
    J[NC_Job_Controller] --> R[NC_Runner] --> C
    R --> K[NC_Mill_Link] --> A["AxisMovement ×3<br/>(mill prefab)"]
    R --> T[Carving_Tool] --> S[Mill_Stock]
    J --> O[NC_Output_Table]
```

`NC_Program_Library` is the only file IO. `NC_Kinematics` converts program millimetres to world
metres through the work origin and computes the per-drive delta (`NC_Mill_Link` applies it).

## The axis mapping, declared once

Each `AxisMovement` on the mill moves along one of its **own local** axes (`Axis`) and exposes that
direction in world space (`WorldDirection`); `NC_Mill_Link` names its drives by machine axis —
`Table_X`, `Saddle_Y`, `Spindle_Z` — and projects the tip error onto each drive's direction. Nothing
else in the NC code names an axis, and nothing depends on how the mill instance is rotated in the
scene: the prefab's values — table (machine X) = model X, saddle (machine Y) = model Z, spindle
(machine Z) = model Y — hold everywhere, with no per-scene overrides. `Work_Origin` (a child of
`Stock_Mount`, so it rides the stock drives) is rotated 90° about Y so its local +X is program X
and local +Z is program Y.

Until 2026-09-17 `AxisMovement` moved along a *world* axis. With the model root at Y 270 inside the
wrapper, the prefab's values were wrong wherever the wrapper sat at identity, which is why this
scene carried two `axis` overrides and Module 1 ran its table across its width. Both are gone; the
local-axis drive is the fix.

## Machine settings

`NC_Machine_Settings` (serializable, on the `NC_Machine_Profile` asset) holds rapid rate, the
default feed used when a program never sets `F`, arc tolerance, G83 peck clearance and the
M00/M01 pause. The defaults are the ProMill user-guide figures; the rapid/feed values are still
unverified against the lab machine (`04_CNCBase_Reference.md` §5.1), which is why they are an
asset rather than constants. Every `NC_Plan` carries the settings it was planned with.

## Supported codes

- Motion G00–G03 (I/J or R arcs, helical Z), G04 dwell (`F` = seconds), G28 home, G90/G91,
  G70/G71 and G20/G21, G80–G83 canned cycles with R/Q/P and G98/G99, M00/M01, M02/M30,
  M03/M04/M05 + S, M06 + T.
- Accepted with an **Info** notice and no effect: G43/G49 (tool length comes from the tool
  definition), G54–G59 (the work origin is the only datum), M08/M09.
- **Warning** and no motion: anything else, G18/G19, G41/G42, `$` absolute arc centres.
- **Dialect hints** (Warning): an I/J arc that alarms as incremental but fits as an absolute
  centre, which is how Intelitek's CNCBase samples are written. On the lathe, a bare G90/G91,
  which is Intelitek's native lathe dialect where X is a radius. Covered by
  `NC_Intelitek_Sample_Tests` against `SUPERMAN_MET.NC` and `PAWN_MET.NC`.
- **Alarm** (planned, then the run retracts and homes): arc radius mismatch, impossible R arcs,
  a cycle whose Z is not below R, and at run time a soft limit (a `MoveBy` the drive clamped).

## Running the demo

Open `Scenes/NC_Mill_Demo.unity`, press Play; the job loop starts on its own. Keys (bindings in
`Input/NC_Demo_Input.inputactions`): **Space** pause, **N** skip file, **R** restart, **[ ]** feed
override (×0.5 / ×2, clamped 25–1000 %), **1/2/3** camera views. Click the Game view first.

Editor menus:

- `NC Demo/7 Validate Scene` — every reference, three distinct drive axes, `Work_Origin` at the
  stock's front-left-top corner, rack/slot pairing, table rows, and that every shipped program
  plans without warnings using only tools the rack has.
- `NC Demo/8 Debug - Feed Override 1000% / 100%`, `Skip File`, `Restart`, `Next View` — the
  keyboard actions, callable over MCP in Play mode.

Tests: Test Runner → EditMode → `NC.Tests`.

## Components

| Component | Where | Role |
| --- | --- | --- |
| `NC_Job_Controller` | `NC_Demo` object | Doors → stock in → run → doors → table, for every program. Reusable. |
| `NC_Runner` | `NC_Demo` | Runs one plan: samples, alarms, tool changes, homing. Reusable. |
| `NC_Mill_Link` | `NC_Demo` | The drives, holder and work origin; closed-loop tip positioning. Reusable. |
| `NC_Tool_Rack` | `Tool_Rack` | T-number → `Carving_Tool`, park slots, teleport tool changes. |
| `NC_Output_Table` | `Output_Table_Top` | Authored rows/slots + label prefab. Demo furniture. |
| `NC_Demo_Readout` | `HUD` | CNCBase-style text readout (TMP, 10×/s). The CNCBase panel will replace it. |
| `NC_Demo_Controls` | `NC_Demo` | Keyboard and camera views. Demo only. |
| `NC_Mill_Station` | `ManufacturingLine` → `IntellitekMill_Training/NC_Mill` | The Digital Twin mill's side of `Job_NC_Program`: loads a program by file name, then plate block off → fresh stock in the vise → cut → carved part back on the plate. |

## For the Digital Twin

- The line's mill is `IntellitekMill_Training` inside `ManufacturingLine.prefab`, with the same rig
  as this scene (`Tool_Holder`, `Stock_Mount/Work_Origin`, `Tool_Rack`, `NC_Mill` with link, runner
  and `NC_Mill_Station`) added under the instance. `Job_NC_Program` (`Assets/Scripts/Job System/`)
  carries the file name and arms the mill's RFID sensor; the station swaps a plain block for
  `NC_Epoxy_Workpiece.prefab` (item root with rigidbody and collider, `Mill_Stock` child at -Size/2),
  or puts a part it cut before back in the vise with its cut, and holds
  `Item_CNC_Machine.ProcessingItem` for the whole cycle, which keeps the belt stopped at the sensor.
  One job so far: `Assets/Game_Objects/Job/JobNCPocket.prefab` (`01_pocket.nc`, in `JobLibrary.asset`),
  queued by the Job Select panel's NC Pocket button. `NC Demo/8 Debug - Queue Mill Job (Next Program)`
  queues any program in Play mode.
- The per-part datum: here `Work_Origin` is authored once under the mount because every program
  cuts the same block in the same vise. A slotted-table workflow needs the origin per part
  (front-left-top corner of the part as mounted); a child transform on the part prefab, assigned
  to `NC_Mill_Link` when the part is loaded, is the natural replacement.
- Tool changes and stock loading are teleports by design; animation is a separate step.
- `NC_Epoxy_Stock.prefab` is a plain prefab, not a variant of `Assets/Game_Objects/Item/Item_Epoxy_Block.prefab`: that prefab is rooted on `EpoxyBlock.fbx`, whose root node is scaled 100 with the pivot at the block centre, while `Mill_Stock` expects unit scale with its origin at the min corner. Promoting carving to the shared item means a unit-scale child at -Size/2 carrying `Mill_Stock`, and the job controller and output table would then have to handle a `Mill_Stock` that is not the prefab root.
- `Mill_Stock` is disabled once a part is finished so its mesh stops being checked for remesh.

## Lathe (NC_Lathe_Demo)

`Scenes/NC_Lathe_Demo.unity` runs the same job loop on the ProTurn 9000. The four programs live in `StreamingAssets/NC_Lathe/`. The scene shares `NC_Runner`, `NC_Job_Controller` (`Planner = Lathe`, `Doors` empty), `NC_Demo_Readout`, `NC_Demo_Controls`, `NC_Output_Table` and `NC Demo/7 Validate Scene` with the mill. The runner, job and readout talk to the machine only through `I_NC_Link` and `I_NC_Tool_Changer` (`Scripts/I_NC_Machine.cs`).

### Dialect (`NC/NC_Lathe_Planner.cs`)
Fanuc group-A style:
- **Coordinates:** X is a diameter and U/W are incremental. There is no G90/G91.
- **Motion:** G00–G03 in XZ, with arcs given by I/K or R and broken into chords of ≤ 0.01 mm sagitta. Viewed with Z to the right and X up, G02 is clockwise.
- **Other G codes:** G04 (X/U seconds, P milliseconds), G18, G20/G21, G28, G40.
- **Spindle and feed:** G50 S clamps the rpm. G96/G97 select constant surface speed (m/min) or direct rpm. G98/G99 select feed per minute or per rev (per rev is the default). `NC_Machine_Settings.Max_Rpm` caps everything.
- **Turret and M codes:** T0101 indexes the turret directly (no M06). M00/M01, M02/M30 and M03/M04/M05 are supported.
- **Unsupported:** canned cycles (G70–G76, G90/G92/G94) and nose-radius compensation raise warnings.

Plans carry the radius in `x`. `Work_Position_Mm` is in the same frame, and the readout doubles it for display.

### Frames (`Lathe_NC` in the scene)
- `Lathe_NC`: local +Z is the spindle axis (toward the tailstock) and local +X is radial toward the turret (the operator side).
- `Spindle` spins about local Z and carries `Stock_Mount`, where `NC_Lathe_Stock` (Ø32 × 70 mm) is instantiated. Spinning doesn't change the carve, because `Lathe_Stock` carves in (z, r).
- `Work_Origin` is static, on the axis at the stock's free face. Program Z0 is the face and the chuck is at Z−70.
- `Carriage_Z → Cross_X → Turret` both carry the tool and position it in closed loop, as on the mill.
- The programmed point is the imaginary tool tip. For a round-nose insert, the tool transform sits R further along +Z. Grooving tools are programmed at the centre of their width.
- The validator checks the frames, and it checks that every station, once presented, puts its tip on centre height with the tool radial.

### Placeholders
- The CAD `Lathe Variant` is a static shell. Its `ToolTurret` and the CAD workpiece in the chuck are disabled as scene overrides.
- The turret, the four tools (`Carving/Tools/Turn_*`, `Groove_*`), the slide block and the three chuck jaws are primitives until real models exist.
- Indexing is an instant turn of `Turret`.
- The `ProTurn_9000` profile's rapid and feed figures are unverified, like the mill's.
