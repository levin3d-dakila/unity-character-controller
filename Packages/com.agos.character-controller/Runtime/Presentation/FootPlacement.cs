using UnityEngine;
namespace Agos.Controller
{
    // Attach to a Humanoid Animator with IK Pass enabled. Rig-independent movement works without this component.
    [RequireComponent(typeof(Animator))]
    public sealed class FootPlacement : MonoBehaviour
    {
        public CharacterControllerCore core;
        public LayerMask terrain=~0;
        [Range(0,1)]public float weight=.7f, pelvisCompensation=.5f;
        public float lift=.25f, reach=.55f, soleHeight=.08f, maxPelvisOffset=.18f;
        [Tooltip("Drive Lock/Release foot methods from the contact and lift events of each walk cycle.")] public bool footLocking;
        [Min(0),Tooltip("Maximum stride correction in metres before releasing a planted foot.")] public float maxStrideCorrection=.3f;
        struct Plant { public bool requested; public Transform support; public Vector3 anchor; }
        Plant leftPlant,rightPlant;
        public void LockLeftFoot()=>leftPlant.requested=true;
        public void ReleaseLeftFoot()=>leftPlant=default;
        public void LockRightFoot()=>rightPlant.requested=true;
        public void ReleaseRightFoot()=>rightPlant=default;
        void OnDisable(){leftPlant=rightPlant=default;}
        Animator animator;
        void Awake()=>animator=GetComponent<Animator>();
        void OnAnimatorIK(int layer)
        {
            if(layer!=0 || !animator.isHuman || !core)return;
            float left=Foot(AvatarIKGoal.LeftFoot,HumanBodyBones.LeftFoot,ref leftPlant),right=Foot(AvatarIKGoal.RightFoot,HumanBodyBones.RightFoot,ref rightPlant);
            animator.bodyPosition+=Vector3.up*(Mathf.Clamp(Mathf.Min(left,right),-maxPelvisOffset,maxPelvisOffset)*pelvisCompensation);
        }
        float Foot(AvatarIKGoal goal,HumanBodyBones bone,ref Plant plant)
        {
            var foot=animator.GetBoneTransform(bone);
            bool found=false;RaycastHit hit=default;
            if(core.Grounded && foot)found=Physics.Raycast(foot.position+Vector3.up*lift,Vector3.down,out hit,reach,terrain,QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(core.transform);
            animator.SetIKPositionWeight(goal,found?weight:0);animator.SetIKRotationWeight(goal,found?weight:0);
            if(!found){plant=default;return 0;}
            Vector3 point=hit.point+hit.normal*soleHeight;
            if(footLocking && plant.requested)
            {
                if(plant.support!=hit.transform){plant.support=hit.transform;plant.anchor=plant.support.InverseTransformPoint(point);}
                Vector3 planted=plant.support.TransformPoint(plant.anchor);
                if((planted-point).sqrMagnitude<=maxStrideCorrection*maxStrideCorrection)point=planted;
                else plant=default;
            }
            animator.SetIKPosition(goal,point);
            animator.SetIKRotation(goal,Quaternion.FromToRotation(Vector3.up,hit.normal)*foot.rotation);
            return (point.y-foot.position.y)*weight;
        }
    }
}
