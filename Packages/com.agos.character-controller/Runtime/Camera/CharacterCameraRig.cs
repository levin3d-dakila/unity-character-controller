using UnityEngine;
namespace Agos.Controller
{
    [DefaultExecutionOrder(150),RequireComponent(typeof(Camera))]
    public sealed class CharacterCameraRig : MonoBehaviour
    {
        public CharacterControllerCore character;
        public CharacterCameraProfile profile;
        public bool useCharacterProfile=true;
        CharacterCameraProfile Active => useCharacterProfile && character && character.Settings && character.Settings.presentation.camera ?
            character.Settings.presentation.camera : profile;
        public Transform target;
        public float modeBlendSeconds=.22f;
        [Tooltip("Draw the follow target, anticipation and obstruction sweep when the camera is selected.")] public bool debugGizmos;
        Camera lens;
        Vector3 focus,lead,leadRate,impulse,impulseRate,blendPosition;
        Vector2 angularVelocity;
        Quaternion blendRotation;
        float yaw,pitch,lastLook,blendAge,arm,bobPhase;
        bool initialized;
        CameraMode lastMode;
        readonly RaycastHit[] hits=new RaycastHit[20];
        void Awake(){lens=GetComponent<Camera>();}
        void OnEnable(){if(character)character.Landed+=Land;initialized=false;}
        void OnDisable(){if(character)character.Landed-=Land;}
        void Land(){if(Active)AddImpulse(Vector3.down*(character.LandingImpact*Active.landingImpulse));}
        public void AddImpulse(Vector3 localOffset){if(Active)impulse=Vector3.ClampMagnitude(impulse+localOffset,Active.maxImpulse);}
        float Clearance(Vector3 from,Vector3 offset)
        {
            float length=offset.magnitude;if(length<.0001f)return 0;
            int count=Physics.SphereCastNonAlloc(from,Mathf.Max(.01f,Active.collisionRadius),offset/length,hits,length,Active.obstructionMask,QueryTriggerInteraction.Ignore);
            float clear=length;
            for(int i=0;i<count;i++)
                if(!hits[i].transform.IsChildOf(character?character.transform:target))clear=Mathf.Min(clear,Mathf.Max(0,hits[i].distance-.02f));
            return clear;
        }
        void OnDrawGizmosSelected()
        {
            if(!debugGizmos || !initialized || !target || !Active)return;
            var pivot=target.position+Vector3.up*Active.height+Active.offset;
            Gizmos.color=Color.green;Gizmos.DrawWireSphere(pivot,.09f);Gizmos.DrawLine(pivot,pivot+lead);
            Gizmos.color=Color.yellow;Gizmos.DrawWireSphere(pivot+lead,.08f);
            Gizmos.color=Color.cyan;Gizmos.DrawLine(focus,transform.position);
            Gizmos.DrawWireSphere(focus,Active.collisionRadius);Gizmos.DrawWireSphere(transform.position,Active.collisionRadius);
        }
        void LateUpdate()
        {
            if(!target || !Active || Active.mode==CameraMode.External){initialized=false;return;}
            float dt=Time.deltaTime;
            Vector3 pivot=target.position+Vector3.up*Active.height+Active.offset;
            if(!initialized){initialized=true;focus=pivot;yaw=target.eulerAngles.y;pitch=Active.fixedPitch;arm=Active.distance;lastMode=Active.mode;blendAge=modeBlendSeconds;}
            if(lastMode!=Active.mode){lastMode=Active.mode;blendPosition=transform.position;blendRotation=transform.rotation;blendAge=0;}
            Vector2 look=character?character.Look:Vector2.zero;
            bool fixedView=Active.mode==CameraMode.FixedAngle || Active.mode==CameraMode.TopDown;
            if(fixedView){yaw=Active.fixedYaw;pitch=Active.mode==CameraMode.TopDown?89:Active.fixedPitch;}
            else
            {
                if(look.magnitude<Active.rotationDeadzone)look=Vector2.zero;
                var degrees=Vector2.Scale(look,Active.sensitivity);
                if(Active.rotationAcceleration>0 && dt>0){angularVelocity=Vector2.MoveTowards(angularVelocity,degrees/dt,Active.rotationAcceleration*dt);degrees=angularVelocity*dt;}
                yaw+=degrees.x;pitch=Mathf.Clamp(pitch-degrees.y,Active.pitchLimits.x,Active.pitchLimits.y);
                if(look.sqrMagnitude>.0001f)lastLook=Time.time;
                else if(Active.recenter && Time.time-lastLook>Active.recenterDelay)yaw=Mathf.MoveTowardsAngle(yaw,target.eulerAngles.y,Active.recenterSpeed*dt);
            }
            Quaternion rotation=Quaternion.Euler(pitch,yaw,0);
            if(Active.rotationDamping>0)rotation=Quaternion.Slerp(transform.rotation,rotation,1-Mathf.Exp(-dt/Active.rotationDamping));
            Vector3 velocity=character?Vector3.ProjectOnPlane(character.Velocity,Vector3.up):Vector3.zero;
            float ratio=character?Mathf.Clamp01(velocity.magnitude/Mathf.Max(.01f,character.Settings.movement.speed)):0;
            Vector3 anticipation=(velocity.normalized*(ratio*Active.velocityInfluence)+(character?character.RawIntent*Active.inputInfluence:Vector3.zero))*Active.lookAhead;
            lead=Vector3.SmoothDamp(lead,anticipation,ref leadRate,anticipation.sqrMagnitude<lead.sqrMagnitude?Active.anticipationRecovery:Active.anticipationSeconds);
            bool first=Active.mode==CameraMode.FirstPerson;
            Vector3 goal=pivot+(first?Vector3.zero:lead);
            Vector3 lag=goal-focus;
            float gain=Active.positionResponse.Evaluate(Mathf.Clamp01(lag.magnitude/Mathf.Max(.01f,Active.maxLag)));
            if(lag.magnitude>Active.deadzone || first)for(int i=0;i<3;i++)focus[i]=Mathf.Lerp(focus[i],goal[i],first?1:1-Mathf.Exp(-dt*Mathf.Max(0,gain)/Mathf.Max(.0001f,Active.dampingSeconds[i])));
            focus=goal+Vector3.ClampMagnitude(focus-goal,Active.maxLag);
            float side=Active.mode==CameraMode.Shoulder?Active.shoulder:0;
            Vector3 offset=rotation*new Vector3(side,0,first?0:-Mathf.Max(Active.minimumDistance,Active.distance));
            float clear=Clearance(focus,offset);
            if(side!=0 && Active.switchShoulders && clear<offset.magnitude*.7f)
            {
                var other=rotation*new Vector3(-side,0,-Active.distance);
                float alternate=Clearance(focus,other);
                if(alternate>clear+.25f){offset=other;clear=alternate;}
            }
            arm=Mathf.Min(clear,Mathf.MoveTowards(arm,clear,Active.recoverySpeed*dt));
            impulse=Vector3.SmoothDamp(impulse,Vector3.zero,ref impulseRate,Active.impulseRecovery);
            bobPhase+=dt*Active.bobFrequency*ratio*2*Mathf.PI;
            float bob=Active.bob*(character && character.CurrentGait==Gait.Sprint?Active.sprintBobMultiplier:1);
            Vector3 acceleration=character?Quaternion.Inverse(rotation)*character.Acceleration:Vector3.zero;
            Vector3 vibration=Vector3.ClampMagnitude(impulse-acceleration*Active.accelerationImpulse,Active.maxImpulse);
            Vector3 position=focus+offset.normalized*arm+rotation*(vibration+Vector3.up*(Mathf.Sin(bobPhase)*bob*ratio));
            rotation*=Quaternion.Euler(0,0,Mathf.Clamp(-acceleration.x*Active.rollStrength,-Active.maximumRoll,Active.maximumRoll));
            if(blendAge<modeBlendSeconds){blendAge+=dt;float t=Mathf.SmoothStep(0,1,blendAge/modeBlendSeconds);position=Vector3.Lerp(blendPosition,position,t);rotation=Quaternion.Slerp(blendRotation,rotation,t);}
            Vector3 finalOffset=position-focus;
            position=focus+finalOffset.normalized*Clearance(focus,finalOffset);
            transform.SetPositionAndRotation(position,rotation);
            float fov=Active.dynamicFov?Mathf.Lerp(Active.baseFov,character && character.CurrentGait==Gait.Sprint?Active.sprintFov:Active.movementFov,Active.fovResponse.Evaluate(ratio)):Active.baseFov;
            lens.fieldOfView=Mathf.MoveTowards(lens.fieldOfView,fov,(fov<lens.fieldOfView?Active.fovRecovery:Active.fovSpeed)*dt);
        }
    }
}
