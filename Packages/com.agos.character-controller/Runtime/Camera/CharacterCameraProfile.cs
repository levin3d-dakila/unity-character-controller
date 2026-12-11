using UnityEngine;
namespace Agos.Controller
{
    public enum CameraMode { Orbit, Shoulder, FixedAngle, TopDown, FirstPerson, External }
    [CreateAssetMenu(menuName="Agos/Character Camera Profile")]
    public sealed class CharacterCameraProfile : ScriptableObject
    {
        public CameraMode mode;
        public float distance=5, height=1.55f, shoulder=.65f, fixedYaw, fixedPitch=24;
        public Vector3 offset, dampingSeconds=new Vector3(.07f,.12f,.08f);
        public float deadzone=.015f, maxLag=1.5f;
        public Vector2 sensitivity=new Vector2(.13f,.13f), pitchLimits=new Vector2(-70,80);
        public float rotationDamping, recenterDelay=2, recenterSpeed=75;
        public bool recenter;
        [Tooltip("Input threshold and optional angular acceleration in degrees/s².")] public float rotationDeadzone, rotationAcceleration;
        public AnimationCurve positionResponse=AnimationCurve.Linear(0,1,1,1);
        [Min(0)] public float velocityInfluence=1,inputInfluence,anticipationRecovery=.12f;
        [Min(0)] public float sprintBobMultiplier=1.2f, accelerationImpulse, rollStrength, maximumRoll=2;
        public float fovRecovery=12;
        public float lookAhead=.4f, anticipationSeconds=.16f;
        public bool dynamicFov;
        public float baseFov=60, movementFov=63, sprintFov=66, fovSpeed=12;
        public AnimationCurve fovResponse=AnimationCurve.EaseInOut(0,0,1,1);
        public float bob, bobFrequency=1.8f, landingImpulse=.012f, maxImpulse=.18f, impulseRecovery=.12f;
        public LayerMask obstructionMask=~0;
        public float collisionRadius=.18f, minimumDistance=.15f, recoverySpeed=5;
        public bool switchShoulders;
    }
}
