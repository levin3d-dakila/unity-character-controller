using UnityEngine;
using UnityEngine.Events;

namespace Agos.Controller
{
    [System.Serializable] public struct MovementEvent
    {
        public string kind;
        public Vector3 position, velocity, acceleration;
        public float impact;
        public Collider surface;
    }
    [RequireComponent(typeof(CharacterControllerCore))]
    public sealed class CharacterFeedback : MonoBehaviour
    {
        public UnityEvent<MovementEvent> feedback = new UnityEvent<MovementEvent>();
        public float stepDistance=1.6f;
        public bool animationFootsteps;
        CharacterControllerCore core;
        bool moving,sprint,reversing,grounded;
        Collider surface;
        float stride;
        void Awake()=>core=GetComponent<CharacterControllerCore>();
        void OnEnable(){core.Jumped+=Jump;core.Landed+=Land;}
        void OnDisable(){core.Jumped-=Jump;core.Landed-=Land;}
        void Emit(string kind)=>feedback.Invoke(new MovementEvent{kind=kind,position=transform.position,velocity=core.Velocity,
            acceleration=core.Acceleration,impact=core.LandingImpact,surface=core.Surface});
        void Jump()=>Emit("Jumped");
        void Land(){Emit("Landed");if(core.LandingImpact>=core.Settings.jumping.hardLandingSpeed)Emit("HardLanded");}
        public void Footstep()=>Emit("Footstep");
        void LateUpdate()
        {
            float speed=Vector3.ProjectOnPlane(core.Velocity,Vector3.up).magnitude;
            bool next=speed>.08f;
            if(next!=moving){moving=next;Emit(next?"MovementStarted":"MovementStopped");}
            next=moving && core.CurrentGait==Gait.Sprint;
            if(next!=sprint){sprint=next;Emit(next?"SprintStarted":"SprintEnded");}
            if(core.Reversing && !reversing)Emit("DirectionReversed");
            reversing=core.Reversing;
            if(core.Grounded!=grounded){grounded=core.Grounded;Emit("GroundedChanged");}
            if(surface!=core.Surface){surface=core.Surface;Emit("SurfaceChanged");}
            if(grounded && moving && !animationFootsteps){stride+=speed*Time.deltaTime;if(stride>=Mathf.Max(.1f,stepDistance)){stride%=Mathf.Max(.1f,stepDistance);Footstep();}}
            else stride=0;
        }
    }
}
