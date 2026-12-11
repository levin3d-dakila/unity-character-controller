using UnityEngine;
namespace Agos.Controller
{
    // Place this on the character and assign a dedicated offset pivot above its animated model.
    public sealed class CharacterProceduralMotion : MonoBehaviour
    {
        public CharacterControllerCore core;
        public Transform pivot;
        public bool accelerationLean=true;
        public float forwardLean=.28f, brakingLean=.4f, lateralLean=.32f, maxLean=12, responseSeconds=.09f, recoverySeconds=.12f;
        public AnimationCurve leanResponse=AnimationCurve.Linear(0,0,1,1);
        public float bankingStrength=.012f, maxBank=8, bankingSeconds=.08f, bankRecoverySeconds=.12f;
        public float brakingOvershoot=.04f, brakingFrequency=3, brakingDamping=.75f;
        public float landingCompression=.018f, maxCompression=.16f, landingFrequency=4, landingDamping=.8f;
        public AnimationCurve impactResponse=AnimationCurve.Linear(0,0,1,1);
        Vector3 origin,lean,rate;
        Quaternion rotation;
        float compression,compressionVelocity,brake,brakeVelocity,bank,bankRate,lastYaw;
        bool valid,previousStep;
        float stepOffset;
        void OnEnable()
        {
            valid=core && pivot && pivot!=core.transform && pivot.IsChildOf(core.transform);
            if(!valid)return;
            origin=pivot.localPosition;rotation=pivot.localRotation;lastYaw=core.transform.eulerAngles.y;core.Landed+=Land;
        }
        void OnDisable()
        {
            if(valid){core.Landed-=Land;if(pivot){pivot.localPosition=origin;pivot.localRotation=rotation;}}
            valid=false;lean=rate=Vector3.zero;bank=bankRate=brake=brakeVelocity=compression=compressionVelocity=0;
        }
        void Land()
        {
            float ratio=core.LandingImpact*landingCompression*core.Settings.presentation.weight/Mathf.Max(.001f,maxCompression);
            compression=maxCompression*Mathf.Clamp01(impactResponse.Evaluate(Mathf.Clamp01(ratio)));compressionVelocity=0;
        }
        static void Spring(ref float value,ref float velocity,float goal,float frequency,float damping,float dt)
        {
            float w=2*Mathf.PI*Mathf.Max(.1f,frequency);
            velocity=(velocity+(goal-value)*(w*w*dt))/(1+2*Mathf.Max(.05f,damping)*w*dt+w*w*dt*dt);
            value+=velocity*dt;
        }
        void LateUpdate()
        {
            if(!valid)return;
            float dt=Time.deltaTime;if(dt<=0)return;
            float weight=core.Settings.presentation.weight;
            Vector3 a=core.transform.InverseTransformDirection(core.Acceleration)*weight;
            var goal=accelerationLean?new Vector3(a.z*(a.z<0?brakingLean:forwardLean),0,-a.x*lateralLean):Vector3.zero;
            float fraction=Mathf.Clamp01(goal.magnitude/Mathf.Max(.01f,maxLean));
            goal=goal.normalized*maxLean*Mathf.Clamp01(leanResponse.Evaluate(fraction));
            lean=Vector3.SmoothDamp(lean,goal,ref rate,goal.sqrMagnitude<lean.sqrMagnitude?recoverySeconds:responseSeconds);
            float yaw=core.transform.eulerAngles.y;
            float targetBank=Mathf.Clamp(-Mathf.DeltaAngle(lastYaw,yaw)/dt*bankingStrength*weight,-maxBank,maxBank);lastYaw=yaw;
            bank=Mathf.SmoothDamp(bank,targetBank,ref bankRate,Mathf.Abs(bank)>Mathf.Abs(targetBank)?bankRecoverySeconds:bankingSeconds);
            float braking=Vector3.Dot(core.Velocity,core.Acceleration)<0?a.z*brakingOvershoot:0;
            Spring(ref brake,ref brakeVelocity,braking,brakingFrequency,brakingDamping,dt);
            Spring(ref compression,ref compressionVelocity,0,landingFrequency,landingDamping,dt);
            pivot.localRotation=rotation*Quaternion.Euler(lean+new Vector3(brake,0,bank));
            var terrain=core.Settings.grounding;
            if(core.Grounded && (previousStep || core.StepAhead) && terrain.stepTransitionSpeed>0)
                stepOffset=Mathf.Min(terrain.stepHeight,stepOffset+Mathf.Max(0,core.Velocity.y)*dt);
            stepOffset=terrain.stepTransitionSpeed<=0?0:Mathf.MoveTowards(stepOffset,0,terrain.stepTransitionSpeed*dt);
            previousStep=core.StepAhead;
            pivot.localPosition=origin-Vector3.up*(stepOffset+Mathf.Clamp(compression,-maxCompression,maxCompression));
        }
    }
}
