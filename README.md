# Basic-Car-Simulator

A basic driving simulator developed in **Unity 2022.3.62f2** for Windows PC, featuring a live instrument cluster, realistic gear/RPM physics, and an interactive driving training system.

## Demo & Build
*  [**Demo Video**](https://youtu.be/Itmfw8kNBgI)
* **Windows Build (.exe):** Available in the [Releases](../../releases) section.

---

## Features
* **Functional Dashboard:**
  * Analog Speedometer (`0–270 km/h`) + digital readout
  * Analog RPM meter (`0–8000 RPM`) driven by wheel RPM and gear ratios
  * Fuel & Engine Temperature (`50–130°C`) gauges
  * Gear indicator (`R, N, 1–5`), blinking Left/Right turn signals, Handbrake, Headlight, and Engine Check indicators
* **Driving System:**
  * `WheelCollider`-based front-wheel drive physics, braking, and steering wheel rotation
  * Engine start/stop, manual gear shifting, handbrake, headlights, and collision detection
  * Built using the **Unity New Input System** (event-driven)
* **Driving Training System:**
  * Sequential 5-step checklist: Start Engine → Test Indicators & Headlights → Shift to Gear 1 & Release Handbrake → Drive & Steer Through Checkpoints → Park & Engage Handbrake
  * Live UI instructions, checklist tracking, and collision warnings

---

## Controls
| Action | Key |
| :--- | :--- |
| Look Around (FPP) | `Mouse` |
| Accelerate / Brake | `W` / `S` |
| Steer Left / Right | `A` / `D` |
| Engine Start / Stop | `I` |
| Gear Up / Down | `E` / `Q` |
| Handbrake | `Space` |
| Left / Right Indicator | `C` / `V` |
| Headlights | `L` |
| Restart | `R` |

---

## Core Scripts (`Assets/Scripts/`)
* `DashboardController.cs` — Controls all gauge needles, digital readouts, and blinking/status icons.
* `CarController.cs` — Handles `WheelCollider` physics, gear ratios, steering wheel rotation, and New Input System events.
* `PlayerController.cs` — Clamped first-person driver camera look.
* `TrainingManager.cs` & `TrainingZone.cs` — Event-driven training checklist, trigger checkpoints, parking validation, and collision feedback.

---

## How to Open in Unity
1. Clone this repository.
2. Open **Unity Hub** and add the cloned folder using **Unity 2022.3.62f2**.
3. Open the main scene inside `Assets/Scenes/` and press **Play**.
