# 🥽 Immersive Digital Twins — Multi-User MR/VR

> Bachelor's Thesis · Systems & Computing Engineering · Universidad de los Andes  
> Imagine Research Group · Bogotá, Colombia

A multi-user Mixed Reality and Virtual Reality system that connects immersive digital twins of real institutional spaces. Users in different physical locations can share a virtual environment, see each other's avatars, and interact — with their physical positions accurately reflected in the virtual world.

---

## 📋 Table of Contents

- [Overview](#overview)
- [Spaces](#spaces)
- [Tech Stack](#tech-stack)
- [Architecture](#architecture)
- [Physical-Virtual Calibration Protocol](#physical-virtual-calibration-protocol)
- [Getting Started](#getting-started)
- [Project Status](#project-status)

---

## Overview

This project explores the technical viability of connecting multiple physical spaces through their digital twin representations. The core idea: people in different real locations can meet inside a shared virtual environment, with their avatars accurately placed relative to their physical positions.

Key challenges addressed:
- **Dual VR/MR support** on Meta Quest without restarting the app
- **Multi-user avatar synchronization** across different physical spaces
- **Physical-virtual spatial calibration** without external tracking hardware
- **Teleport offset tracking** so remote users' physical positions remain visible even after virtual teleportation

---

## Spaces

| Space | Type | Status |
|---|---|---|
| Corferias (convention center, Bogotá) | Digital twin | ✅ Active |
| Colivri Lab (U. Andes) | Digital twin (adapted) | ✅ Active |
| Gaming Room | Reconstructed space | ✅ Active |
| 1930s Historical Space | Reconstructed space | ✅ Active |
| 2010s Historical Space | Reconstructed space | ✅ Active |

---

## Tech Stack

| Layer | Technology |
|---|---|
| Engine | Unity (URP) |
| Target platform | Android ARM64 — Meta Quest 2 & 3 |
| VR mode | OpenXR |
| MR/Passthrough mode | Meta OVR SDK |
| Multi-user networking | [Ubiq](https://ubiq.online/) (UCL) |
| Build | Android ARM64 |

---

## Architecture

### Dual VR/MR Rig (`RigSwitcher.cs`)
The app supports two rigs running simultaneously. The user can switch between pure VR (OpenXR) and Mixed Reality with passthrough (Meta OVR SDK) at runtime. On switch, position is synced between rigs on the X/Z plane. Exposes `IsInMR`, `ActiveRigTransform`, and `ActiveCameraTransform`.

### Dual Avatar Input (`HeadAndHandsAvatarInputDual.cs`)
Implements Ubiq's `IHeadAndHandsInput`. Reads head and hand positions from whichever rig is currently active — OVRCameraRig anchors in MR mode, XRInputModalityManager in VR mode.

### Teleport Offset System
Tracks the delta between a user's virtual position (after teleporting) and their real physical location in the room.

- `FixerLocalTeleportFrameOffset.cs` — detects local teleports (delta > threshold), accumulates physical offset
- `FixerTeleportMath.cs` — pure spatial math: horizontal projection, minimum distance check, optional cardinal axis snapping
- `TeleportPointFollower.cs` — a teleport point that follows the user at a configurable cardinal distance (e.g. 6m west)
- `FixerRemotePhysicalCubeVisualizer.cs` — visualizes the estimated **physical** positions of remote users as colored capsules, compensating their teleport offsets; includes a grace period to avoid false positives on connect

### Scene Persistence
- `PersistentSceneObjects` — keeps the XR rig, Ubiq network objects, and other core systems alive across scene loads
- `SceneLoaderFixed` — prevents duplicate scene loads
- `XROriginPersist` — persists XR origin across scenes

---

## Physical-Virtual Calibration Protocol

One of the core contributions of this project. Aligns the physical room with the virtual space so that multiple simultaneous users can see each other's avatars within a hand-width (~8–10 cm) of their real physical position — without any external tracking hardware.

### The Problem
In a multi-user digital twin, every user's physical body and virtual avatar must be spatially aligned. A 5° yaw error at 6 m distance already produces ~30 cm of positional offset — enough to break presence and cause physical collision risk. Meta Quest provides no runtime API to align its Guardian tracking origin with an arbitrary real-world reference frame.

### The 4-Step Protocol

**Step 1 — Rig Anchoring**  
The XR rig is fixed at world origin `(0, 0, -2.25)` across all scenes via persistent Unity objects. This ensures a consistent reference frame regardless of which twin space is loaded.

**Step 2 — Virtual-Physical Centering**  
The 3D virtual model is aligned so its geometric center matches the physical center of the real space. This minimizes cumulative positional drift as users move away from the origin — the single most impactful step.

**Step 3 — Physical Chair Placement**  
A chair is placed in the real space at the exact position and facing direction of the virtual rig origin. Sitting naturally induces a forward-facing posture, acting as a *proprioceptive anchor* that reduces rotational error passively without demanding user attention.

**Step 4 — Yaw Orientation Gesture**  
In the menu scene, a reference cube marks the intended forward direction. The user sits, extends their right arm toward the cube, and holds button A for ~0.8 s to confirm their orientation axis before entering any twin space.

### Results
| | Before Protocol | After Protocol |
|---|---|---|
| Avatar offset | High discordance — visually noticeable across all users | < 1 hand width (~8–10 cm) |
| External hardware required | — | None |
| Non-expert setup | Difficult | Yes, with brief guide |

Validated across all 5 spaces listed above.

---

## Getting Started

> ⚠️ This project requires Unity with the Meta XR SDK and a Meta Quest 2 or 3 device.

### Prerequisites
- Unity (URP, version used in project)
- Meta XR SDK (OVR)
- OpenXR plugin
- [Ubiq](https://ubiq.online/) package
- Android Build Support for Unity
- Meta Quest 2 or 3 with Developer Mode enabled

### Setup
1. Clone the repository
   ```bash
   git clone https://github.com/<your-username>/<repo-name>.git
   ```
2. Open the project in Unity
3. Connect your Meta Quest via USB and enable Developer Mode
4. Build and run to device via **File → Build Settings → Android**

### Calibration Setup (physical space)
Before running a multi-user session in a real space:
1. Identify the physical center of the room
2. Place a chair at that position, facing the same direction as the virtual rig forward
3. Put on the headset while seated in the chair
4. In the menu scene, extend your right arm toward the reference cube and hold **button A** for ~0.8 s
5. Load your target twin space

---

## Project Status

| Area | Status |
|---|---|
| Dual VR/MR rig switching | ✅ Complete |
| Multi-user avatar sync (Ubiq) | ✅ Complete |
| Teleport offset tracking | ✅ Complete |
| Physical-virtual calibration protocol | ✅ Complete (qualitative validation) |
| Remote physical position visualizer | ✅ Complete |
| Corferias digital twin | ✅ Complete |
| Colivri digital twin | ✅ Complete |
| Formal user study (IPQ, SUS, error metrics) | 🔲 Planned |
| Automatic calibration (QR / Spatial Anchors) | 🔲 Planned |
| Asymmetric VR+MR cross-space sessions | 🔲 Planned |
| Dynamic in-session recalibration | 🔲 Planned |

---

## References

[1] Zhao et al. (2025). *MetaTwin: A Collaborative XR Platform for Seamless Physical-Virtual Synchronization*. Proceedings of the ACM on Interactive, Mobile, Wearable and Ubiquitous Technologies. https://doi.org/10.1145/3749533

---

*Universidad de los Andes — Imagine Research Group — Bogotá, Colombia*
