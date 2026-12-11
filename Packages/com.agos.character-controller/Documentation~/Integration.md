# Integration

## Simulation ownership

The standalone controller uses world Y up. CharacterActionInput samples devices in Update at order −200. CharacterActions resolves a pending dash at −150. CharacterControllerCore consumes one frame at −100, filters radial input, resolves modifiers, probes support, steps planar and vertical motion, calls its motor, then computes actual velocity and facing. Animation follows measured velocity. Procedural pivots and feedback run after simulation. The camera follows in LateUpdate at +150.

Use one position writer per actor. Implement ICharacterMotor for a custom 3D motor or call PlanarMotion.Step directly from a host simulation. Step returns integrated displacement in metres and retains terminal velocity and turn progress in the actor's PlanarMotion struct. A single large tick can contain acceleration and full-speed travel. For manual ticking of a CharacterControllerCore, disable its MonoBehaviour after Awake and call Simulate with your own clock.

A translating or rotating support carries the character by its local contact anchor. Airborne launch optionally inherits support velocity. The capsule motor uses the Unity CharacterController for steps, walls and ceilings. GroundMask controls terrain probes. The physics layer collision matrix controls capsule movement. ObstacleMask filters clearance and corner tests. Exclude visual meshes, triggers and nonblocking props from ground probes.

## Input, facing and AI

Submit a CharacterInput with move in the unit disk, look as a per-sample delta, world aim, desired gait and jump edges. The reader retains a press across multiple submissions and consumes it once. Network and replay providers should retain the host's own command ordering and timestamps. Supply a neutral frame when relinquishing control.

Movement, Camera, Aim and Target facing turn the gameplay root. Independent and External leave rotation to the caller. Set Settings.movement.facing at runtime and assign facingTarget or frame.aim as appropriate. MovementReference selects the coordinate basis independently. A target provider owns acquisition and selection.

## Actions and root motion

Use MotionModifier.Default to begin with unit speed and gravity scales. Set a modifier using an owner token. Speed and gravity scales multiply and locks combine. Forced velocity uses highest priority, with the most recent entry winning equal priorities. Remove the token on cancellation, completion or component disable.

```csharp
var slow = MotionModifier.Default;
slow.speedScale = .5f;
core.Modifiers.Set(this, slow);
// When the status ends
core.Modifiers.Remove(this);
```

CharacterActions.TryDash takes an owner, priority, world direction, distance, duration, optional cumulative progress curve and interruptibility. BufferDash retains a request for the profile's input buffer interval. Cancel requires its owner. Use a forced velocity modifier for knockback or authored travel. AddDisplacement queues a world delta for the next collision sweep. CancelMovement clears planar momentum and queued displacement.

For a committed animation, enable the Animator's root motion, enable acceptRootMotion on CharacterAnimationDriver, set the profile weight, and lock ordinary locomotion for the action's lifetime. OnAnimatorMove forwards translation to the motor on its next simulation tick. Gameplay-facing rotation remains independently controlled.

## Animation, camera and feedback

Map optional float and bool parameter names to your Animator Controller. Use Speed or SpeedRatio for a 1D tree, or Lateral and Forward for a 2D directional tree. Stride can drive a locomotion state's speed multiplier. Keep attack clip playback independent. Use the pivot, reversal, braking, turn rate and landing signals for your own transition conditions. The driver caches parameter types when the Animator Controller changes. Missing mappings are skipped.

CharacterProceduralMotion and SecondaryMotionSpring write offsets relative to the rest pose of an unanimated child transform. Put that transform between an animated socket and the accessory. FootPlacement is optional humanoid IK. Enable IK Pass, assign a terrain layer and use LockLeftFoot, ReleaseLeftFoot, LockRightFoot and ReleaseRightFoot as contact/lift animation events. Place an animation-event relay on the animated model if the feedback component lives on the parent.

CharacterFeedback.feedback emits a MovementEvent containing the event kind, surface collider, position, velocity, acceleration and landing impact. Listen for MovementStarted, MovementStopped, SprintStarted, SprintEnded, DirectionReversed, Footstep, Jumped, Landed, HardLanded, GroundedChanged and SurfaceChanged. Enable animationFootsteps when clips call Footstep. SurfaceAudio maps physics materials to sounds. UnityEvent or code listeners can implement VFX, haptics and gameplay-specific audio.

For an external camera, select External mode or omit CharacterCameraRig. A CinemachineTargetAdapter on a separate tracking target supplies a damped position and heading. Assign it as the Cinemachine tracking target and let Cinemachine own the output camera, collision and blending. No Cinemachine API dependency is needed.

## Profile ownership

The core clones its movement profile per character at runtime. Use its Inspector to apply a different asset, revert runtime settings, save a new profile or explicitly commit to the assigned asset. Override Movement stores planar values on a specific instance or prefab. Camera and animation assets are referenced configuration. Duplicate them to author character-specific presentation. The setup wizard creates a fresh controller prefab and copies the supplied model hierarchy into it.
