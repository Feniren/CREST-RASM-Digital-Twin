# ASRS Module 2: Implementation Verification Checklist

**Project:** Unity SmartCIM 4.0 ASRS
**Module:** M2, ASRS Startup and Operation (safety parts, power-up, SCORBASE online, homing, manual movement, Pick and
Place, conveyor round trip)
**Review date:** 2026-11-24
**Unity scene / branch / commit:** `Assets/Scenes/ASRSModule2.unity` / `Station1Rack` / `3c2eae0`
**Reviewer:** Claude (file review of scripts, prefabs and the serialized scene; compile-checked outside Unity)

> This replaces `03_Module2_Startup_Plan.md` for the ASRS Module 2 scene. That file is the original two-station plan
> (arm + ProMill 8000 / CNCBase) and does not describe what was built.

> **How this was answered:** this is a file review. A box is **checked** when the functionality exists in the scripts and
> is wired in the scene or prefab data. Unchecked items are marked:
>
> - **TODO**: missing or still broken.
> - **NOT FILE-VERIFIABLE**: depends on how it looks or runs in Play Mode or on the headset.
> - **CHANGED BY DESIGN**: the build deliberately differs from the earlier version. The item is reworded to match the
>   decision and then checked, with the original noted.

> **Scene data comes from builder commands**, so the scene file is never hand-edited. Both are safe to re-run:
> - **ASRS → Module 2 → Build Module 2 In Current Scene** sets up everything below: Lesson Panel, quiz step, step titles,
>   Pick and Place text, real-part targets, completion text.
> - **ASRS → Module 2 → Update Quiz Questions** rewrites only the quiz question pool.
>
> **Never run the old ASRS → Build Module 2 Lesson Content** (`ASRS_Module2_Sequence_Builder`). It resets the lesson to
> its original 10 steps and undoes all of the above.

### Step sequence

| # | Step | Action ID | Advances on |
|---|---|---|---|
| 1 | Emergency Stop: Controller | — | E-Stop marker near the Controller-USB selected |
| 2 | Emergency Stop: ASRS | — | E-Stop marker on the rack housing selected |
| 3 | Pneumatic Gripper | — | Real gripper (`RackHand`) pointed at and selected |
| 4 | RFID Sensor | — | Real RFID sensor pointed at and selected |
| 5 | Power On the Laptop | `laptop_power_on` | Laptop switched on (reveals the SCORBASE panel and keypad) |
| 6 | Power On the Controller-USB | `controller_power_on` | Controller-USB power switch on |
| 7 | Go Online | `scorbase_online` | SCORBASE reads ONLINE |
| 8 | Search Home | `scorbase_home` | All axes, then Robot, checked off; arm ends facing slots 1–36 |
| 9 | Manual Movement | `manual_movement_used` | Any Z / Y / X jog button |
| 10 | Pick and Place: This Side | `test_move` | Source Index 1 → Target Index 25 (both ASRS Slot), OK |
| 11 | Pick and Place: Far Side | `test_move_other_side` | Source Index 37 → Target Index 26, OK (pick from the other side of the rack) |
| 12 | Conveyor Round Trip | `conveyor_returned` | A slotted table on the belt is read by the RFID sensor and stored by the arm |
| 13 | Module 2 Check (quiz) | `M2_QuizPassed` | Pass, then Continue |

**Rack layout used by the lesson:** slots 1–36 are rows 1–6 (010001–060006), the side the arm faces after Search Home.
Slots 37–72 are rows 7–12 (070001–120006), the far side. Slot N maps to a table ID through
`ASRSArmTester.IndexToTableId`. **Row 5 (slots 25–30) starts empty** (`Item_ASRS.Start`), so it is the drop area for
steps 10–11.

**Score:** 42 of 52 items checked. Of the 10 unchecked:
- 5 are TODO: the Play-mode freeze, the RFID RETRIEVE deadlock, one inaccurate quiz question, step pictures, no menu entry.
- 4 are NOT FILE-VERIFIABLE: the arm turn in Play Mode, keypad and Pick and Place feel, the Console, Quest 3 interaction.
- 1 is an open decision: whether the E-Stop steps should use the real buttons.

### What changed on 2026-11-24 (commit `3c2eae0`)

- **Arm turn from Safe Position fixed.** The rotation clips start at their own first frame, so Search Home snapped the
  arm to the 37–72 side and then swung it back. `ASRSArmController.RotateY` now blends from Safe Position to the end
  pose of the needed side (`CrossFadeInFixedTime`), and reports the turn done when the blend finishes.
- **Keypad works.** `Numeric_Keypad` was never wired. It now finds the SCORBASE panel itself, types into **Source Index**
  by default, follows whichever of Source Index / Target Index / Speed was last clicked, and **Enter presses OK** (on
  Speed, Enter only applies the speed). Fast repeated digits such as "11" are not dropped.
- **Pick and Place steps rewritten.** The old text asked the trainee to type a table ID into Source ID (a read-only
  box) and to rotate the arm by hand. Steps 10–11 now give slot numbers that work with the rack as loaded, and SCORBASE
  turns the arm by itself. Step 11 has its own action ID (`test_move_other_side`) and only completes on a pick from the
  opposite side of the rack to the previous pick.
- **Real parts instead of highlights.** The gripper and RFID steps target the real objects through
  `Lesson_Part_Pointer`, with no marker or highlight. Their old marker objects are switched off. The E-Stop steps keep
  their markers (see D).
- **Early actions no longer soft-lock a step.** Power, Go Online, Search Home and jog are re-reported to the lesson,
  so a trainee who does them before their step is reached sees the step complete as soon as it comes up.
- **Gripper fixes** (`ASRS_Gripper_Controller`):
  - OK on an empty source slot is refused with a message, instead of completing the step and doing nothing.
  - An occupied target slot is refused with a hint to use row 5.
  - Target Index is only read when the target is ASRS Slot.
  - Delivering to the conveyor no longer freezes the belt when a table is already in the scanner.
  - The arm waits until it has actually arrived before reaching in, and no longer makes an extra turn before each pick.
- **Debug keys off.** `ASRSArmTester`'s keyboard shortcuts (Space, number keys, R, arrows, H, T) are off by default.
  Space is also a movement key and was stopping the arm. Tick **Enable Debug Keys** to use them.
- **Lesson Panel media box hides** when a step has no picture or video, instead of showing a placeholder.
- **Builder selection.** After building, the SequenceManager is selected instead of the quiz (see the freeze in C).

### What changed on 2026-11-23 (commit `07e48dc`)

- **Module 1 architecture.** The Module 1 **Lesson Panel** (title, info, instructions, media box, Hint / Next) replaces
  the old AboutCanvas, and **ASRS_Module1_Quiz** runs as the last lesson step. The old `Quiz_Manager` is switched off and
  cleared from the SequenceManager. The SCORBASE panel and numeric keypad are kept as they were.
- **Step titles** added to every step.
- **Completion text** rewritten for the new ending.

## A. Lesson structure

- [ ] Module 2 is selectable and starts correctly. **TODO.** The scene starts correctly when opened directly, but no
  menu or loader outside `Assets/Members/Alan` references `ASRSModule2`. Same open decision as Module 1.
- [x] The Lesson Panel shows each step's title, info text and instructions (Module 1 `LessonPanel.prefab`, built by
  `Lesson_Panel_Builder`).
- [x] Steps advance through `SequenceManager` with no skipped step. A `NotifyAction` that doesn't match the current
  step is ignored and logged under `[ASRS][Module2]`.
- [x] State steps can't soft-lock. Power (`ASRS_Power_Interactable.Update`), Go Online and Search Home
  (`ASRS_Scorbase_Panel.ReportStateToLesson`) re-report every frame while their step is current; jog reports on every
  press.
- [x] Steps with no picture continue normally (`Station_Type_Card.hideBoxWhenNoMedia`).
- [x] Restarting the module resets everything (scene reload).
- [x] Completion text matches the module's ending (quiz passed).

## B. Safety and part identification (steps 1–4)

- [x] Controller E-Stop step explains the E-Stop and completes on selection (marker).
- [x] ASRS E-Stop step explains that every E-Stop halts the whole cell and completes on selection (marker).
- [x] Gripper step uses the real `RackHand`, with no highlight.
- [x] RFID step uses the real RFID sensor, with no highlight.
- [x] The Hint button shows the part for every identification step (`hintTarget` set on all four).
- [ ] E-Stop steps use the real buttons. **Open decision.** The request was read as "real parts, except the E-Stops",
  so they keep markers. Both real models exist (`EButtonUSB`, `E button`); switching is a one-line change in
  `UseRealParts`.

## C. Station start-up (steps 5–9)

- [x] Laptop power reveals the SCORBASE panel and keypad (`RevealOnPowerOn`) and completes `laptop_power_on`.
- [x] Controller-USB power completes `controller_power_on`.
- [x] Go Online switches the status to ONLINE and completes `scorbase_online`. Jog, Search Home and Pick and Place
  are refused while offline.
- [x] Search Home checks off each axis, then Robot, and completes `scorbase_home`.
- [x] The arm turns smoothly from Safe Position to the side it needs, with no snap to the clip's first frame.
- [ ] The turn looks right in Play Mode. **NOT FILE-VERIFIABLE** until the module owner plays it.
- [x] Manual Movement jog buttons (Z, Y, X) move the arm and complete `manual_movement_used`.
- [x] Speed box changes the arm speed (Enter on the keypad applies it).
- [x] Debug keys can't interfere with the lesson (off by default).

## D. Pick and Place (steps 10–11)

- [x] Source and Target dropdowns support ASRS Slot and Conveyor Belt. Workstation gives a clear error.
- [x] Source Index / Target Index accept slot numbers 1–72. Source ID / Target ID read-outs show the matching table IDs.
- [x] The keypad types into the box last clicked, and Enter presses OK.
- [x] OK refuses an empty source slot, an occupied target slot and an unsupported target, with the reason shown in the
  panel's error text (`ASRS_Gripper_Controller.LastError`).
- [x] Step 10 instructions match the rack: slot 1 (stored) → slot 25 (empty).
- [x] Step 11 instructions match the rack: slot 37 (stored, far side) → slot 26 (empty).
- [x] The arm turns by itself to the source side, then to the drop side.
- [x] Step 11 completes only on a pick from the other side of the rack (`test_move_other_side`).
- [x] The arm waits until it has arrived before reaching in (`WaitUntilIdle` checks the arm and the tester).
- [ ] Keypad and Pick and Place feel right in Play Mode and VR. **NOT FILE-VERIFIABLE.**

## E. Conveyor round trip (step 12)

- [x] A slotted table on the belt is read by the RFID sensor and stored by the arm, completing `conveyor_returned`
  (`Item_RFID_Sensor_ASRS`, a shared script).
- [x] Tables pass through untouched before the lesson reaches this step (`HasReachedStep`).
- [x] Delivering to the conveyor from Pick and Place no longer freezes the belt (the gripper waits for the scanner to
  clear, then pauses the belt).
- [ ] The table carrying a RETRIEVE task doesn't freeze the belt. **TODO.** It can stop at the scanner and block the
  belt. The fix is in `Assets/Scripts/Item Scripts/Item_RFID_Sensor_ASRS.cs`, outside Alan's folder, so it needs the
  owner's sign-off.

## F. Quiz (step 13)

- [x] Same quiz system as Module 1 (`ASRS_Module1_Quiz`, `ASRS_Quiz_Session`), on its own panel to the right of the
  Lesson Panel (`Module2_Features/Module2Quiz`).
- [x] Each attempt asks **4 questions** drawn from a pool of **8**, with shuffled answers. No rack-cell question.
- [x] Pass mark **3/4**. Fail allows Retry with a new set; pass completes `M2_QuizPassed` once, on Continue.
- [x] The pass message names Module 2 (`moduleName`).
- [x] The pool covers going online, Search Home, E-Stop, gripper, RFID, start-up order, the far side and Manual Movement.
- [ ] Every question matches the lesson. **TODO.** "Why does the arm rotate before it reaches a slot in rows 1–6
  (e.g. 010001)?" assumes the arm faces the 37–72 side, but after Search Home it faces 1–36 (rows 1–6). Reword it to ask
  about slots 37–72, then run **Update Quiz Questions**.
- [ ] The scene plays with the quiz switched on. **TODO.** After the first build, pressing Play froze Unity with memory
  climbing; unticking `Module2_Features` made it load. The cause is not confirmed (the scene data and the quiz
  hierarchy match Module 1's). Leading guess: the Inspector was drawing the selected quiz going into Play. The builder now
  leaves the SequenceManager selected. Click empty Hierarchy space before Play; if it freezes again, bisect inside the
  quiz panel.

## G. Final integration

- [x] Scripts compile cleanly (checked outside Unity after the 2026-11-24 changes).
- [x] No broken Inspector references on Module 2 objects. The keypad's Target Field / Submit Button are empty by design
  and are filled from the SCORBASE panel at runtime.
- [ ] No new runtime errors or repeated notifications in the Console. **NOT FILE-VERIFIABLE.**
- [ ] VR ray interactions, keypad and world-space UI work on Quest 3. **NOT FILE-VERIFIABLE.**
- [x] Module 1 still works. Shared changes are additive (`moduleName` defaults to "Module 1", the media-box change
  applies to both).
- [x] Shared scripts outside `Assets/Members/Alan` are untouched.
- [x] Unity's automatic changes (`Mat_MachinedAluminum.mat`, `OpenXRPackageSettings.asset`,
  `CREST-RASM-Digital-Twin.slnx`, the LiberationSans fallback font) are left out of the commits.
- [x] Work is committed and pushed to `Station1Rack` (`07e48dc`, `3c2eae0`).
- [ ] Steps that should show a picture have one. **TODO.** No Module 2 step has media yet; the box is hidden until one
  is added.

## H. Verification notes / bugs / changes needed

| Area | Verified? | Notes / next action | File, object or Inspector reference |
|---|---|---|---|
| Lesson Panel | Yes | Module 1 panel replaces AboutCanvas | `Lesson_Panel_Builder`, `LessonPanel.prefab` |
| Safety parts | Yes* | E-Stops still on markers (open decision) | Steps[0–1]; `ASRS_Module2_Builder.UseRealParts` |
| Gripper / RFID | Yes | Real parts, no highlight | Steps[2–3] `targets` |
| Power / online / home | Yes | Early actions complete their step | `ASRS_Power_Interactable`, `ASRS_Scorbase_Panel` |
| Arm turn | Yes (files) | Blend from Safe Position; needs a Play Mode look | `ASRSArmController.RotateY` |
| Keypad | Yes (files) | Auto-wired, Enter = OK | `Numeric_Keypad` |
| Pick and Place | Yes | 1 → 25, then 37 → 26; refuses bad slots | Steps[9–10]; `ASRS_Gripper_Controller` |
| Conveyor round trip | **Partly** | RETRIEVE-task table can block the belt | `Item_RFID_Sensor_ASRS.cs` (shared) |
| Quiz | **Partly** | One question to reword; freeze cause unconfirmed | `Module2_Features/Module2Quiz` |
| Step images | **No (TODO)** | None yet | Steps[*] `media` |
| Horizontal drag rail | In progress | `igus` objects in the prefab, being reworked; not committed | `ASRS Variant 1.prefab` |
| End-to-end / Quest 3 | Partly | Desktop flow complete in the files | — |

\* Scene data applied through **Build Module 2 In Current Scene**.
