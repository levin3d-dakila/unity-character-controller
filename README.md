# Reusable Unity Character Controller

A Unity 6 locomotion package and playable test course. The controller separates requested movement, collision-constrained displacement and visual response so a designer can tune how a character starts, turns and stops without rebuilding its input or animation setup.

![The playground walker accelerates, jumps, turns and stops with the package camera following](docs/walker.gif)

## Run the playground

1. Clone the repository and add its **root folder** to Unity Hub. Open it with **Unity 6000.6.3f1**. Package Manager resolves the official Input System and Test Framework packages on first import.
2. Choose **Tools → Character Framework → Open Playground**. The command imports the package sample into `Assets/Samples/` and opens its scene. Press **Play**.
3. Run along the distance markers and release movement. Switch between **Arcade Responsive** and **Heavy Character** and repeat. Compare braking distance, facing, visual lean and camera recovery. The course also has stairs, slopes, a low ceiling and moving supports.

| Action | Playground control |
| --- | --- |
| Move | WASD or left stick |
| Jump, vary jump height | Tap or hold Space or the south face button |
| Orbit in an orbit-capable profile | Right mouse drag or right stick |
| Sprint / crouch | Left Shift / Left Ctrl |
| Change movement and camera tuning | On-screen profile buttons |

![An overhead view of the primitive course with distance markers, stairs, ramps and translating platforms](docs/playground.png)

## Runtime and architecture

- **Movement.** A C# planar solver integrates acceleration, stopping, reversals and corner response from timed curves. The Unity motor handles capsule collision, clearance and steps. Grounding and jump settings cover slopes, moving supports, buffered input, coyote time and variable jump height.
- **Input and facing.** The core accepts command frames independent of their source. An optional Input System assembly maps device actions. Movement reference and facing mode can be selected independently.
- **Presentation.** The Animator driver maps measured motion to configured parameters. The sample’s two original clips blend on measured planar speed. A separate pivot supplies lean and landing compression. Camera profiles control follow, orbit, shoulder, fixed-angle, top-down and first-person views. The rig can also yield to an external camera.
- **Tuning.** Seven movement presets pair handling with camera profiles. Inspector foldouts group input, movement, rotation, gaits, terrain, jumping and presentation. The debugger can display measured values and draw intent, velocity and ground normals.

```mermaid
flowchart LR
    Device["Input adapter or game code"] --> Reader["CharacterInputReader"]
    Profile["Movement profile"] --> Core["CharacterControllerCore"]
    Reader --> Core
    Core --> Solver["PlanarMotion · integrated displacement"]
    Solver --> Motor["ICharacterMotor · capsule implementation"]
    Motor --> Measured["Measured motion and contacts"]
    Measured --> Visual["Animator driver and visual pivot"]
    Measured --> Camera["LateUpdate camera rig"]
    Measured --> Events["Feedback events"]
```

The package lives in `Packages/com.agos.character-controller/`. Its runtime, optional input adapter, editor tools and tests have separate assemblies. `PlanarMotion` uses `System.Numerics` and can run outside a Unity component. The demo host uses the built-in render pipeline, the Unity Input System, Unity Test Framework and NUnit.

## Integrate into another project

1. In a Unity 6 project, use **Package Manager → Install package from disk** and select [the package manifest](Packages/com.agos.character-controller/package.json). For an embedded copy, place that package folder under the destination’s `Packages/`.
2. Choose **Tools → Character Framework → Setup Character**. Select an optional model and movement profile, save the new prefab under `Assets/`, then put an instance on a floor collider. Its root represents foot level.
3. With Input System installed and active, the wizard attaches the action adapter. Assign action references for project-specific controls. An AI or custom provider can submit `CharacterInput` to `CharacterInputReader` each update. Use one input provider per actor.
4. Add `CharacterCameraRig` to a camera. Assign the character core, its root as target, and a camera profile. Assign the camera transform to the core for camera-relative movement. Models with an Animator can use `CharacterAnimationDriver` and the Locomotion parameter profile.

For a first tuning pass, duplicate a movement profile into `Assets/` and change stopping time. Select the live character to compare a private runtime copy with the assigned profile. Saving or committing runtime changes is explicit. Collision masks and capsule dimensions should match the destination project. See the [tuning guide](Packages/com.agos.character-controller/Documentation~/Tuning.md) and [integration guide](Packages/com.agos.character-controller/Documentation~/Integration.md).

## Validation

After opening the playground once, open **Window → General → Test Runner** and run the `Agos.Controller.Tests` namespace in Edit Mode and Play Mode. The project enables package tests in its manifest. The Input System tests use synthetic keyboard and gamepad devices.

| Suite | Coverage |
| --- | --- |
| Edit Mode · 6 cases | Analog response, reversal, cornering, allocation and timed acceleration/braking at 30, 60 and 120 simulated frames/s |
| Play Mode · 9 cases | Capsule collision, independent profiles, moving supports, stairs, slopes, clearance, buffered/coyote jumps, camera obstruction, device actions and the imported walker’s animation |

The clean-checkout validation used Unity 6000.6.3f1 on Windows. All 15 cases passed. A separate empty project installed the package from disk and generated a configured prefab with the optional Input System absent.

To build the demonstration, import the playground first. Its scene is selected in the host’s build scene list. The Windows x64 standalone build was verified from the same clean checkout.

## Limits and next improvements

The capsule assumes world-Y gravity, an upright root and unit root scale. The demo uses primitive meshes and built-in materials. Humanoid foot IK needs a rig with an IK-enabled Animator layer and contact events. The Cinemachine adapter supplies a tracking target. Physical controller feel, individual Cinemachine versions and target-device performance require separate testing.

Useful next steps are a physical gamepad tuning pass, a comparison of stopping distance across the seven presets and a rigged example for the existing foot-placement hooks.

## Development workflow

Development used an agentic AI-assisted programming workflow. Human direction set movement goals, architecture decisions and the implementation plan. Agents assisted with implementation, iteration, testing and refinement. The playground and measured response tests provide repeatable checks for human tuning decisions.
