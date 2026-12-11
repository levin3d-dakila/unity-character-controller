using UnityEngine;
namespace Agos.Controller
{
    [CreateAssetMenu(menuName="Agos/Character Animation Profile")]
    public sealed class CharacterAnimationProfile : ScriptableObject
    {
        public string speed="Speed", input="Input", forward="Forward", lateral="Lateral",vertical="Vertical",
            acceleration="Acceleration", impact="Impact",turn="Turn", turnRate="TurnRate", speedRatio="SpeedRatio",
            stride="Stride", grounded="Grounded", falling="Falling", sprint="Sprint", crouch="Crouch",
            reversal="Reversal", pivot="Pivot", braking="Braking", targetFacing="TargetFacing";
        public string moveX="MovementX",moveZ="MovementZ",facingX="FacingX",facingZ="FacingZ";
        public float startTransition=.04f,stopTransition=.065f,turnTransition=.06f,pivotThreshold=65;
        public float playbackSpeed=1;
        public float blendSeconds=.07f, directionalSeconds=.05f, landingBlend=.12f, strideSpeed=4, maxPlayback=1.6f;
        [Range(0,1)] public float rootMotionWeight;
    }
}
