# ParkSmart

A 3D car parking simulator built in Unity, where a reinforcement learning agent (Unity ML-Agents, PPO) learns to park a car. The project compares how the PPO entropy coefficient (beta) affects training.

![Gameplay](docs/screenshots/gameplay.PNG)

## Features
- 3D parking environment with a controllable car
- Collision detection and parking position and angle checks
- ML-Agents `ParkingAgent` trained with PPO
- Trained model included at `Assets/Resources/ParkingAgent.onnx`
- Three training configurations that differ in beta

## Requirements
- Unity 2022 (open the project folder in Unity Hub)
- Python 3.10 with `mlagents` (only needed for training)

## Run the project
1. Clone the repo: `git clone https://github.com/hamza9900a/ParkSmart.git`
2. Open the folder in Unity Hub and let Unity import the assets.
3. Open the parking scene and press Play. The agent uses the trained model in `Assets/Resources`.

A prebuilt Windows version is on the [Releases](../../releases) page.

## Controls (manual play)
- W / Up: accelerate
- S / Down: reverse or brake
- A / D or Left / Right: steer
- Space: handbrake
- R: restart
- Esc: pause

## Training
```bash
python -m venv .venv
.venv\Scripts\activate
pip install mlagents
mlagents-learn config\experiment_low_beta.yaml --run-id=low_beta
```
Press Play in the Unity editor when prompted. View progress with:
```bash
tensorboard --logdir config\results
```

## Experiment: entropy coefficient (beta)
Beta controls how strongly PPO rewards exploration. Three configs were compared. Each used 100,000 steps and was run once.

| Config | Beta | Final reward (smoothed) | Final reward (raw) |
|---|---|---|---|
| `experiment_low_beta.yaml` | 0.002 | -0.81 | -0.198 |
| `experiment_medium_beta.yaml` | 0.005 | -0.98 | -0.365 |
| `experiment_high_beta.yaml` | 0.010 | -1.62 | -0.761 |

![Cumulative reward](docs/results/cumulative_reward.png)
![Entropy](docs/results/entropy.png)

### Findings
- Lower beta ended with the highest reward, and higher beta ended with the lowest.
- Entropy was similar across the three runs.
- Beta used the default linear decay, so the values above are starting values.

### Limitations
- One run per setting, so differences may be due to random seed.
- Training stopped at 100,000 steps and rewards were still negative.
- No parking success rate was recorded. Only reward was compared.

## Trained models
`docs/models/low_beta.onnx`, `medium_beta.onnx`, `high_beta.onnx`

## Project structure
```text
Assets/        Unity scripts, scenes, and resources
config/        PPO training configs
docs/          Screenshots, result graphs, trained models
ProjectSettings/
```
