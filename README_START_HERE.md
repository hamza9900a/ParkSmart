# ParkSmart: Player vs AI
Unity 2022.3.62f3 / Windows / Built-in Render Pipeline / ML-Agents Release 20

## IMPORTANT STATUS
This is generated SOURCE, not a compiled Windows executable. It has NOT been
compiled, played, trained, benchmarked or validated in Unity by its author.
A first local compilation and smoke test are required. No pretrained model is
included. Solo is implemented without Python; AI buttons deliberately remain
locked until a trained compatible model is imported. There are no third-party
art assets: all environment geometry is built procedurally at runtime.

## 1. Open the new project (do not overwrite your old project)
1. Extract the ZIP to a NEW directory, for example D:\ParkSmart_Project.
2. Unity Hub > Add > Add project from disk. Select the folder containing Assets,
   Packages, ProjectSettings, config and tools.
3. Open using Unity 2022.3.62f3. Internet is required for initial Unity packages.
4. Wait for package import and compilation. ML-Agents is pinned to 2.3.0-exp.3.
5. The editor script creates Assets/Scenes/ParkSmart.unity automatically.
   If needed use ParkSmart > Create or Rebuild Game Scene.
6. Open that scene and click Play. Geometry appears ONLY during Play.
7. Click PLAY SOLO. Select one of the three challenges before starting.

If Unity cannot resolve 2.3.0-exp.3, open Window > Package Manager > + > Add
package by name: com.unity.ml-agents / version 2.3.0-exp.3. Do not upgrade to
current ML-Agents: its Python/model dependencies differ. Stop and report errors
rather than mixing releases. An empty viewport outside Play is expected.

## 2. Controls and rules
W/up: accelerate forward. S/down: reverse. A/D or left/right: steer.
SPACE: brake. R: reset this attempt. ESC: menu.
Forward and reverse have different speed limits. Reverse steering follows the
vehicle direction. This is an arcade Rigidbody controller, not WheelCollider
simulation. Wheels are decorative; the body has one collision box.
Park in the mint outlined bay, nose toward the far curb (+world Z).
Hold still for 1.5 simulated seconds, speed below 0.3 m/s, heading within 12 deg.
Centre tolerances: easy +/-0.85 m lateral; other levels +/-0.55 m; +/-0.95 m
longitudinal. Five obstacle impacts, timeout or leaving the lot ends the round.
A 0.65-second impact debounce prevents several penalties from one impact.
Holding against an obstacle is not counted continuously.
Easy: 100 s. Medium: 85 s. Hard: 70 s. Hard starts beside/beyond the bay,
facing sideways, so reversing and repositioning are required.
R restarts without recording a failure; do not use retries during formal tests.

## 3. Visual and game features
Stylized procedural lot, low-poly cars, lane stripes, planters, streetlights,
city silhouettes, warm directional shadows, elevated smoothed camera.
OnGUI menu/HUD/results designed for 1280x720 (scales to window size).
Three layouts, manual driving, AI inference, sequential player-vs-AI mode.
No audio soundtrack, traffic, pedestrians, online multiplayer or mobile support.
Training shares the gameplay scene; this is a one-agent training environment.

## 4. Python setup
Install 64-bit Python 3.9 (with py launcher). Run tools/setup_windows.bat.
The script uses an isolated NEW .venv, Torch CPU wheel index, NumPy 1.21.2,
ML-Agents 0.30.0, protobuf 3.19.6. Do not copy your old .venv.
These are legacy dependencies for compatibility: do not expose their local
services to the public internet. TensorBoard is for local use only.
If it fails, send the FIRST error and tools/diagnostics.bat output.
Do not run train until setup reports Setup complete.
Manual driving does not require Python, but Unity ML-Agents package is required
for this integrated project's C# scripts to compile.

## 5. Train
1. Open Unity project and wait until compilation finishes. Stop Play.
2. Run tools/train_baseline.bat. Each launch has a unique timestamped run ID.
3. When terminal says Listening on port 5004, immediately press Play in Unity.
4. The scene detects the connected Python communicator and enters RL training
   automatically, instead of displaying the menu. HUD says RL TRAINING.
5. Leave Play active. Run In Background is enabled by editor and runtime code.
6. Run tools/tensorboard.bat; open http://localhost:6006.
7. Summaries every 10,000 steps; default total 1,000,000, not a promised skill level.
8. Stop early with Ctrl+C ONCE in terminal and wait for export before stopping
   Unity Play. If a prompt asks to terminate batch job after export, answer it.
9. Record run ID, seed, config, performance, hardware and elapsed training time.

Training is accelerated to time_scale 10. It is CPU-only by default. Training
speed and success are not guaranteed. No machine-learning model is bundled.
The first editor Play without a running trainer may emit Unity's standard
'could not connect ... inference' warning; solo play does not require a trainer.
Always exit Play and restart it AFTER a trainer is listening to enter training.
Do not press Play repeatedly. Do not run two trainers on the same port.

## 6. Import the model and unlock AI modes
Stop Play after model export. Find results/<run-id>/ParkingAgent.onnx.
Copy it to Assets/Resources/ParkingAgent.onnx (exact name and location).
Wait for Unity/Barracuda to import it; press Play again.
The game loads Resources/ParkingAgent automatically. WATCH AI and CHALLENGE AI
unlock. Python is not needed for these modes. No manual inspector assignment.
Do NOT import an old model from the earlier parking project: this project uses
20 observations and 2 continuous actions. Even identical tensor sizes do not
make policies from different observation definitions compatible.
A baseline easy model may fail on medium/hard. Model presence only unlocks the
buttons; it is not a quality check.

## 7. Challenge mode and evaluation
Player goes first. Next the AI uses the same fixed layout and exact start.
Score is zero on failure; on success max(0,1000 - 4*seconds - 100*collisions).
Equal scores produce a draw. Both may fail; that is a draw, not an AI success.
Human can use R, so formal comparisons must prohibit retries or count them as
failures manually. The menu does not implement a secure leaderboard.
Each completed human/AI gameplay attempt appends an evaluation CSV to
Application.persistentDataPath/evaluation.csv, usually:
%USERPROFILE%\AppData\LocalLow\StudentProjects\ParkSmart\evaluation.csv
The CSV 'position_accuracy' is a centre-distance heuristic 100*clamp01(1-d/5),
NOT a percentage of bay overlap. Success separately checks position, angle and speed.
Training episodes are logged to TensorBoard, not this gameplay CSV.

For reporting, evaluate at least 30 attempts per chosen policy/level; report
success fraction, average collisions and time on successful trials. Gameplay
starts/layouts are fixed, so repeat trials measure repeatability, NOT generalization.
To claim generalization, add and document held-out starts/layouts in code.

## 8. Experiments
Baseline: learning_rate=0.0003, beta=0.005.
tools/train_low_lr.bat: learning_rate=0.0001, other settings unchanged.
tools/train_high_beta.bat: beta=0.01, other settings unchanged.
Compare these on EASY with the same seed and step budget. Use more seeds if time
permits. YAML files are included. Medium/hard configs are separate difficulty
runs, not controlled single-hyperparameter comparisons. Only one imported model
at a time is selected by this game's UI. Keep backups of each trained model.
Tools/train_medium.bat and train_hard.bat start FROM SCRATCH. For transfer from
an easy checkpoint, run from project-root Command Prompt (replace IDs):
.venv\Scripts\mlagents-learn.exe config/parking_medium.yaml --run-id=medium_transfer_01 --initialize-from=YOUR_EASY_RUN_ID --seed=1 --timeout-wait=180
For resuming an interrupted run with a saved checkpoint (not an empty folder):
.venv\Scripts\mlagents-learn.exe config/parking_baseline.yaml --run-id=YOUR_RUN_ID --resume --timeout-wait=180
Do not use --force unless you intentionally want to overwrite output.

## 9. Build a Windows game
Only after passing the checklist in TEST_CHECKLIST.md:
File > Build Settings > PC, Mac & Linux Standalone > Windows x86_64.
The scene generator adds ParkSmart.unity to build settings.
Import your trained model first if the build must include AI.
Build to a NEW Builds/Windows folder. Distribute the complete build folder,
not just the .exe. Python is not necessary for a manual/inference build.

## 10. Troubleshooting
Red C# error: send the FIRST full Console error before changing dependencies.
No scene: use ParkSmart menu to generate it. Blank edit scene: runtime geometry.
No input: click Game view; use keyboard. Legacy Input Manager axes are required.
Run In Background: Edit > Project Settings > Player > Resolution and Presentation.
Timeout: stop Play and restart trainer, press Play as soon as Listening appears.
StrictVersion after worker restart: inspect messages BEFORE the exception and
Unity Console. Avoid treating that final exception as proof of a Python version bug.
Do not import old scripts into this fresh project. It uses namespace ParkSmart.
Keep copies of logs and models before attempting dependency changes.
