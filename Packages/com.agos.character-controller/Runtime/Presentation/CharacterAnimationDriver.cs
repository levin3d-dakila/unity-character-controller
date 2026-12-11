using System.Collections.Generic;
using UnityEngine;
namespace Agos.Controller
{
    [RequireComponent(typeof(Animator))]
    public sealed class CharacterAnimationDriver : MonoBehaviour
    {
        public CharacterControllerCore core;
        public CharacterAnimationProfile profile;
        public bool acceptRootMotion;
        Animator animator;
        readonly Dictionary<string,AnimatorControllerParameterType> mapped=new Dictionary<string,AnimatorControllerParameterType>();
        RuntimeAnimatorController controller;
        float lastYaw,lastSpeed;
        void Awake(){animator=GetComponent<Animator>();if(!core)core=GetComponentInParent<CharacterControllerCore>();lastYaw=core?core.transform.eulerAngles.y:0;}
        void Float(string key,float v,float damping){if(!string.IsNullOrEmpty(key) && mapped.TryGetValue(key,out var type) && type==AnimatorControllerParameterType.Float)animator.SetFloat(key,v,damping,Time.deltaTime);}
        void Flag(string key,bool v){if(!string.IsNullOrEmpty(key) && mapped.TryGetValue(key,out var type) && type==AnimatorControllerParameterType.Bool)animator.SetBool(key,v);}
        void Update()
        {
            if(!core || !profile || !animator.runtimeAnimatorController)return;
            if(controller!=animator.runtimeAnimatorController){controller=animator.runtimeAnimatorController;mapped.Clear();foreach(var p in animator.parameters)mapped[p.name]=p.type;}
            var p0=profile;Vector3 v=core.transform.InverseTransformDirection(core.Velocity);float speed=new Vector2(v.x,v.z).magnitude;
            float yaw=core.transform.eulerAngles.y, delta=Mathf.DeltaAngle(lastYaw,yaw);lastYaw=yaw;
            float blend=lastSpeed<.05f && speed>=.05f?p0.startTransition:core.InputMagnitude<.01f?p0.stopTransition:p0.blendSeconds;
            lastSpeed=speed;Float(p0.speed,speed,blend);
            var direction=Vector3.ProjectOnPlane(core.Velocity,Vector3.up).normalized;
            Float(p0.moveX,direction.x,p0.directionalSeconds);Float(p0.moveZ,direction.z,p0.directionalSeconds);
            Float(p0.facingX,core.transform.forward.x,p0.turnTransition);Float(p0.facingZ,core.transform.forward.z,p0.turnTransition);
            Float(p0.forward,v.z,p0.directionalSeconds);Float(p0.lateral,v.x,p0.directionalSeconds);
            Float(p0.vertical,v.y,0);Float(p0.input,core.InputMagnitude,0);Float(p0.impact,core.LandingImpact,p0.landingBlend);
            Float(p0.acceleration,core.Acceleration.magnitude,p0.blendSeconds);Float(p0.speedRatio,speed/Mathf.Max(.01f,core.Settings.movement.speed),p0.blendSeconds);
            Float(p0.turn,delta,0);Float(p0.turnRate,delta/Mathf.Max(.001f,Time.deltaTime),p0.directionalSeconds);
            Float(p0.stride,Mathf.Min(p0.maxPlayback,p0.playbackSpeed*speed/Mathf.Max(.01f,p0.strideSpeed)),p0.blendSeconds);
            Flag(p0.grounded,core.Grounded);Flag(p0.falling,!core.Grounded && v.y<0);Flag(p0.sprint,core.CurrentGait==Gait.Sprint);
            Flag(p0.crouch,core.Crouching);Flag(p0.reversal,core.Reversing);Flag(p0.pivot,core.Pivoting || (speed>.05f && core.RawIntent.sqrMagnitude>.01f && Vector3.Angle(direction,core.RawIntent)>=p0.pivotThreshold));
            Flag(p0.braking,Vector3.Dot(core.Velocity,core.Acceleration)<-.05f);Flag(p0.targetFacing,core.Settings.movement.facing==FacingMode.Target);
        }
        void OnAnimatorMove(){if(acceptRootMotion && core && profile)core.AddDisplacement(animator.deltaPosition*profile.rootMotionWeight);}
    }
}
