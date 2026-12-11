using System;
using UnityEngine;
using V2 = System.Numerics.Vector2;

namespace Agos.Controller
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CharacterInputReader),typeof(CharacterGrounding))]
    public sealed class CharacterControllerCore : MonoBehaviour
    {
        public CharacterMovementProfile profile;
        [Tooltip("Component implementing ICharacterMotor. Defaults to the motor on this object.")] public MonoBehaviour motorOverride;
        public Transform movementCamera, facingTarget;
        [Tooltip("Use this character's serialized movement values when applying a profile.")] public bool overrideMovement;
        public MovementSettings instanceMovement=new MovementSettings();
        public CharacterMovementProfile Settings { get; private set; }
        public readonly MotionModifiers Modifiers = new MotionModifiers();
        public Vector3 Velocity { get; private set; }
        public Vector3 Acceleration { get; private set; }
        public Vector3 RawIntent { get; private set; }
        public Vector3 Desired => ToWorld(planar.Desired);
        public Vector3 GroundNormal => ground.Surface.collider ? ground.Surface.normal : Vector3.up;
        public bool StepAhead => ground.StepAhead;
        public Vector3 StepPoint => ground.StepPoint;
        public Collider Surface => ground.Surface.collider;
        public Vector2 Look { get; private set; }
        public float InputMagnitude => filtered.magnitude;
        public bool Grounded { get; private set; }
        public bool Crouching { get; private set; }
        public Gait CurrentGait { get; private set; }
        public bool Reversing => planar.Reversing;
        public bool Pivoting => planar.Pivoting;
        public float LandingImpact { get; private set; }
        public float JumpBuffer => Mathf.Max(0,buffer);
        public float CoyoteRemaining => Mathf.Max(0,coyote);
        public event Action Jumped, Landed;
        CharacterGrounding ground;
        CharacterInputReader reader;
        ICharacterMotor motor;
        PlanarMotion planar;
        Vector3 queuedDisplacement, inherited, platformAnchor, lastAnchorWorld;
        Quaternion platformRotation;
        Transform platform;
        Vector2 filtered;
        float turnRate,vertical, coyote = -1, buffer = -1, recovery;
        int airJumps;
        public void ApplyProfile(CharacterMovementProfile source)
        {
            profile=source;
            if(Settings) Destroy(Settings);
            Settings=source?Instantiate(source):ScriptableObject.CreateInstance<CharacterMovementProfile>();
            if(overrideMovement)Settings.movement=JsonUtility.FromJson<MovementSettings>(JsonUtility.ToJson(instanceMovement));
            Settings.hideFlags=HideFlags.DontSave;
        }
        public void AddDisplacement(Vector3 worldDelta) => queuedDisplacement += worldDelta;
        public void CancelMovement() { planar=default; inherited=queuedDisplacement=Vector3.zero; }
        static V2 Flat(Vector3 v) => new V2(v.x,v.z);
        static Vector3 ToWorld(V2 v) => new Vector3(v.X,0,v.Y);
        void Awake()
        {
            reader=GetComponent<CharacterInputReader>();ground=GetComponent<CharacterGrounding>();
            motor=motorOverride ? motorOverride as ICharacterMotor : GetComponent<ICharacterMotor>();
            if(motor==null){Debug.LogError("Assign an ICharacterMotor to the character.",this);enabled=false;return;}
            ApplyProfile(profile);
            if(!movementCamera && Camera.main)movementCamera=Camera.main.transform;
        }
        void OnDestroy(){if(Settings)Destroy(Settings);}
        void Update() => Simulate(reader.Consume(),Time.deltaTime);

        public void Simulate(CharacterInput frame,float dt)
        {
            if(dt<=0 || motor==null)return;
            var tuning=Settings;var input=tuning.input;var air=tuning.jumping;var terrain=tuning.grounding;
            var modifier=Modifiers.Resolve();
            bool wasGrounded=Grounded;
            Vector3 platformDelta=platform?platform.TransformPoint(platformAnchor)-lastAnchorWorld:Vector3.zero;
            if(platform && !modifier.lockRotation)
            {
                float yaw=Mathf.DeltaAngle(platformRotation.eulerAngles.y,platform.eulerAngles.y);
                transform.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*transform.rotation;
            }
            bool walkable=ground.Probe(terrain);
            bool near=walkable && ground.Surface.distance<=.05f+terrain.probeDistance;
            bool supported=vertical<=0 && (near || (wasGrounded && walkable));
            if(supported){coyote=air.coyoteSeconds;airJumps=0;inherited=Vector3.zero;}
            else coyote-=dt;
            if(frame.jumpPressed)buffer=Mathf.Min(input.bufferSeconds,air.bufferSeconds);
            float gravity=2*Mathf.Max(.01f,air.height)/Mathf.Pow(Mathf.Max(.02f,air.apexSeconds),2)*Mathf.Max(0,air.gravityScale)*modifier.gravityScale;
            bool jumping=air.jumpEnabled && buffer>=0 && !modifier.lockMovement && (supported || coyote>=0 || airJumps<air.extraJumps);
            if(jumping)
            {
                if(!supported && coyote<0)airJumps++;
                buffer=coyote=-1;vertical=Mathf.Sqrt(2*gravity*Mathf.Max(0,air.height));supported=false;
                if(air.inheritPlatformVelocity){inherited=platformDelta/dt;platformDelta=Vector3.zero;}
                Jumped?.Invoke();
            }
            buffer-=dt;
            Crouching=frame.gait==Gait.Crouch || !motor.Resize(terrain.height,terrain);
            if(Crouching)motor.Resize(terrain.crouchHeight,terrain);
            CurrentGait=Crouching?Gait.Crouch:frame.gait;
            float magnitude=frame.move.magnitude;
            float response=input.response.Evaluate(Mathf.InverseLerp(input.deadzone,Mathf.Max(input.deadzone+.001f,input.outerDeadzone),magnitude));
            Vector2 raw=magnitude<=input.deadzone?Vector2.zero:frame.move.normalized*Mathf.Clamp01(response);
            filtered=input.smoothingSeconds>0?Vector2.Lerp(filtered,raw,1-Mathf.Exp(-dt/input.smoothingSeconds)):raw;
            Look=Vector2.Scale(frame.look,new Vector2(input.lookSensitivity.x*(input.invertX?-1:1),input.lookSensitivity.y*(input.invertY?-1:1)))*(1+input.lookAcceleration*frame.look.magnitude);
            Transform basis=input.reference==MovementReference.Camera?movementCamera:input.reference==MovementReference.Character?transform:null;
            Vector3 forward=basis?Vector3.ProjectOnPlane(basis.forward,Vector3.up).normalized:Vector3.forward;
            Vector3 desired=forward*filtered.y+Vector3.Cross(Vector3.up,forward)*filtered.x;
            ground.ProbeStep(supported?desired:Vector3.zero,terrain);
            RawIntent=desired;
            float gait=CurrentGait==Gait.Walk?tuning.gaits.walk:CurrentGait==Gait.Jog?tuning.gaits.jog:CurrentGait==Gait.Sprint?tuning.gaits.sprint:Crouching?tuning.gaits.crouch:1;
            float speed=tuning.movement.speed*gait*modifier.speedScale*(supported?1:tuning.gaits.air);
            recovery=Mathf.Max(0,recovery-dt);
            bool locked=modifier.lockMovement || modifier.forceVelocity || recovery>0;
            if(locked)planar=default;
            float control=supported?1:Mathf.Clamp01(air.steering);
            if(!supported)
            {
                var intent=Flat(desired);
                control*=intent.LengthSquared()<.00001f?air.deceleration:air.acceleration;
                if(V2.Dot(planar.Velocity,intent)<0)control*=air.reversal;
            }
            var travel=locked?Vector3.zero:control<=0?ToWorld(planar.Velocity)*dt:
                ToWorld(planar.Step(tuning.movement,Flat(desired),Flat(transform.forward),speed,dt*control))/control;
            if(supported && travel.sqrMagnitude>0)
            {
                Vector3 tangent=Vector3.ProjectOnPlane(travel,GroundNormal).normalized;
                float slope=Vector3.Angle(GroundNormal,Vector3.up)/Mathf.Max(1,terrain.walkableSlope);
                travel=tangent*travel.magnitude*(tangent.y>=0?terrain.uphill:terrain.downhill).Evaluate(slope);
            }
            if(!walkable && Surface && vertical<=0)travel+=Vector3.ProjectOnPlane(Vector3.down,GroundNormal)*terrain.steepSlide*dt;
            float priorVertical=vertical;
            if(supported)vertical=-Mathf.Max(.1f,terrain.snapSpeed);
            else vertical=Mathf.Max(-air.maxFallSpeed,vertical-gravity*dt*(vertical<0?air.fallMultiplier:!frame.jumpHeld?air.releaseMultiplier:Mathf.Abs(vertical)<air.apexThreshold?air.apexMultiplier:1));
            Vector3 delta=travel+Vector3.up*(supported?vertical:(priorVertical+vertical)*.5f)*dt+inherited*dt;
            if(modifier.forceVelocity)delta=modifier.velocity*dt;
            Vector3 actual=motor.Move(delta+platformDelta+queuedDisplacement);
            queuedDisplacement=Vector3.zero;
            Grounded=!jumping && vertical<=0 && (motor.Grounded || (near && supported));
            if(motor.HitCeiling && vertical>0)vertical=0;
            LandingImpact=!wasGrounded && Grounded?Mathf.Max(0,-priorVertical):0;
            if(Grounded){vertical=0;if(!wasGrounded){recovery=air.landingRecovery;}}
            platform=Grounded && Surface?Surface.transform:null;
            if(platform){lastAnchorWorld=transform.position;platformAnchor=platform.InverseTransformPoint(lastAnchorWorld);platformRotation=platform.rotation;}
            Vector3 measured=actual/dt;
            Acceleration=(measured-Velocity)/dt;Velocity=measured;
            if(Grounded && !wasGrounded)Landed?.Invoke();
            if(!modifier.lockRotation)UpdateFacing(tuning.movement,desired,frame.aim,dt);
        }

        void UpdateFacing(MovementSettings settings,Vector3 movement,Vector3 aim,float dt)
        {
            Vector3 direction;
            switch(settings.facing)
            {
                case FacingMode.Movement: direction=movement;break;
                case FacingMode.Camera: direction=movementCamera?movementCamera.forward:transform.forward;break;
                case FacingMode.Aim: direction=aim;break;
                case FacingMode.Target: direction=facingTarget?facingTarget.position-transform.position:Vector3.zero;break;
                default:return;
            }
            direction.y=0;
            var tuning=Settings.rotation;
            float targetRate=settings.facing==FacingMode.Target?settings.targetTurnDegrees:settings.turnDegrees;
            float gaitRate=planar.Velocity.LengthSquared()>.001f?tuning.movingRate:tuning.stationaryRate;
            if(gaitRate>0 && settings.facing!=FacingMode.Target)targetRate=gaitRate;
            if(direction.sqrMagnitude<.00001f){turnRate=0;return;}
            Quaternion desired=Quaternion.LookRotation(direction);
            float angle=Quaternion.Angle(transform.rotation,desired);
            if(tuning.smoothingSeconds>0)targetRate=Mathf.Min(targetRate,angle/tuning.smoothingSeconds);
            if(tuning.deceleration>0)targetRate=Mathf.Min(targetRate,Mathf.Sqrt(2*tuning.deceleration*angle));
            float rate=targetRate>turnRate?tuning.acceleration:tuning.deceleration;
            turnRate=rate>0?Mathf.MoveTowards(turnRate,targetRate,rate*dt):targetRate;
            transform.rotation=Quaternion.RotateTowards(transform.rotation,desired,turnRate*dt);
        }
    }
}
