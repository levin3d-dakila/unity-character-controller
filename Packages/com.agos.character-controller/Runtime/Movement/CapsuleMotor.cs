using UnityEngine;

namespace Agos.Controller
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CapsuleMotor : MonoBehaviour, ICharacterMotor
    {
        CharacterController capsule;
        CharacterMovementProfile.Terrain terrain;
        readonly Collider[] overlaps=new Collider[12];
        bool ClearAt(Vector3 feet,float radius,float height)
        {
            float shell=Mathf.Max(.01f,radius-capsule.skinWidth);
            int count=Physics.OverlapCapsuleNonAlloc(feet+Vector3.up*radius,feet+Vector3.up*(height-radius),shell,overlaps,terrain.obstacleMask,QueryTriggerInteraction.Ignore);
            if(count==overlaps.Length)return false;
            for(int i=0;i<count;i++)if(!overlaps[i].transform.IsChildOf(transform))return false;
            return true;
        }
        CollisionFlags contacts;
        public bool Grounded => (contacts & CollisionFlags.Below) != 0;
        public bool HitCeiling => (contacts & CollisionFlags.Above) != 0;
        void Awake() => capsule = GetComponent<CharacterController>();
        public Vector3 Move(Vector3 delta)
        {
            Vector3 start = transform.position;
            contacts = capsule.Move(delta);
            if(HitCeiling && delta.y>0 && terrain!=null && terrain.jumpCornerCorrection>0)
            {
                float rise=Mathf.Max(0,delta.y-(transform.position.y-start.y));
                for(int i=0;i<4 && rise>.001f;i++)
                {
                    Vector3 side=(i==0?Vector3.right:i==1?Vector3.left:i==2?Vector3.forward:Vector3.back)*terrain.jumpCornerCorrection;
                    if(!ClearAt(transform.position+side+Vector3.up*rise,capsule.radius,capsule.height))continue;
                    contacts=capsule.Move(side+Vector3.up*rise);break;
                }
            }
            return transform.position - start;
        }
        public bool Resize(float requested, CharacterMovementProfile.Terrain terrain)
        {
            this.terrain=terrain;
            float radius = Mathf.Max(.02f,terrain.radius), height = Mathf.Max(2*radius, requested);
            if (height > capsule.height && Physics.SphereCast(transform.position + Vector3.up*(capsule.height-radius),
                radius*.95f, Vector3.up, out _, height-capsule.height, terrain.obstacleMask, QueryTriggerInteraction.Ignore)) return false;
            float step=Mathf.Clamp(terrain.stepHeight,0,Mathf.Min(height,capsule.height));
            float skin=Mathf.Max(.001f,terrain.skin);
            if(Mathf.Approximately(capsule.height,height) && Mathf.Approximately(capsule.radius,radius) &&
                capsule.center==Vector3.up*(height*.5f) && Mathf.Approximately(capsule.stepOffset,step) &&
                Mathf.Approximately(capsule.skinWidth,skin) && Mathf.Approximately(capsule.slopeLimit,terrain.walkableSlope) &&
                capsule.minMoveDistance==0)return true;
            capsule.stepOffset = step;
            capsule.radius = radius;
            capsule.height = height;
            capsule.center = Vector3.up*(height*.5f);
            capsule.skinWidth = Mathf.Max(.001f,terrain.skin);
            capsule.slopeLimit = terrain.walkableSlope;
            capsule.minMoveDistance = 0;
            return true;
        }
    }
}
