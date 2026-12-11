using UnityEngine;

namespace Agos.Controller
{
    public enum MovementReference { World, Camera, Character }
    [CreateAssetMenu(menuName="Agos/Character Movement Profile")]
    public sealed class CharacterMovementProfile : ScriptableObject
    {
        [Tooltip("Top speed in m/s, response times in seconds, turning speeds in degrees/s.")] public MovementSettings movement = new MovementSettings();
        [System.Serializable] public class InputSettings
        {
            public MovementReference reference = MovementReference.Camera;
            [Range(0,.95f)] public float deadzone = .08f;
            [Range(.05f,1)] public float outerDeadzone = 1;
            public AnimationCurve response = AnimationCurve.Linear(0,0,1,1);
            [Min(0)] public float smoothingSeconds, bufferSeconds = .12f;
            public Vector2 lookSensitivity = Vector2.one;
            public float lookAcceleration;
            public bool invertX, invertY;
        }
        [System.Serializable] public class Gaits
        {
            [Tooltip("Fractions of the profile's run speed.")] public float walk = .45f, jog = .75f, sprint = 1.35f, crouch = .4f, air = 1;
        }
        [System.Serializable] public class Terrain
        {
            public float height = 1.8f, crouchHeight = 1.1f, radius = .32f, skin = .035f;
            public float probeDistance = .14f, probeRadius = .27f, snapDistance = .25f, snapSpeed = 7;
            [Range(0,89)] public float walkableSlope = 50;
            public float stepHeight=.32f, steepSlide=4;
            [Tooltip("Distance in metres to probe ahead for an upcoming stair riser.")] public float stepDetectionDistance=.18f;
            [Tooltip("Visual step transition speed in m/s. Zero follows the capsule immediately.")] public float stepTransitionSpeed=4;
            [Tooltip("Maximum horizontal search (m) when a rising capsule clips a ceiling corner.")] public float jumpCornerCorrection=.08f;
            public LayerMask groundMask = ~0, obstacleMask = ~0;
            public AnimationCurve uphill = AnimationCurve.Linear(0,1,1,.85f), downhill = AnimationCurve.Linear(0,1,1,1);
        }
        [System.Serializable] public class Air
        {
            public bool jumpEnabled = true, inheritPlatformVelocity = true;
            public float height = 1.4f, apexSeconds = .35f, gravityScale = 1, fallMultiplier = 1.5f, releaseMultiplier = 2;
            public float apexMultiplier = 1, apexThreshold = .5f, maxFallSpeed = 35, coyoteSeconds = .1f, bufferSeconds = .12f;
            public int extraJumps;
            [Range(0,1)] public float steering = .65f;
            [Min(0),Tooltip("Air acceleration and braking rate relative to the ground response.")] public float acceleration=1, deceleration=1;
            [Min(0),Tooltip("Steering multiplier for reversing airborne velocity.")] public float reversal=1;
            public float landingRecovery, hardLandingSpeed = 7;
        }
        [System.Serializable] public class Presentation
        {
            [Tooltip("Optional profile for a camera rig following this character.")] public CharacterCameraProfile camera;
            [Min(0),Tooltip("Scale applied to visual acceleration lean, banking and landing compression.")] public float weight=1;
        }
        public Presentation presentation = new Presentation();
        public InputSettings input = new InputSettings();
        [System.Serializable] public class Turning
        {
            [Tooltip("Degrees/s maximum at rest and while travelling. Zero uses the movement profile turn rate.")] public float stationaryRate, movingRate;
            [Tooltip("Degrees/s². Zero responds immediately.")] public float acceleration, deceleration;
            [Min(0)]public float smoothingSeconds;
        }
        public Turning rotation=new Turning();
        public Gaits gaits = new Gaits();
        public Terrain grounding = new Terrain();
        public Air jumping = new Air();
    }
}
