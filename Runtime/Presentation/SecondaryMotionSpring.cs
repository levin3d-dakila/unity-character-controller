using UnityEngine;
namespace Agos.Controller
{
    [DefaultExecutionOrder(90)]
    public sealed class SecondaryMotionSpring : MonoBehaviour
    {
        [Tooltip("Unanimated offset pivot under an animated socket.")] public Transform pivot;
        public CharacterControllerCore core;
        [Min(.1f)]public float frequency=3;
        [Min(.05f)]public float damping=.75f;
        public float influence=.12f, limitDegrees=18, recovery=1;
        Quaternion rest;
        Vector3 displacement,velocity;
        bool valid;
        void OnEnable(){valid=core && pivot && pivot!=core.transform && pivot.IsChildOf(core.transform);if(valid)rest=pivot.localRotation;}
        void OnDisable(){if(valid && pivot)pivot.localRotation=rest;displacement=velocity=Vector3.zero;}
        void LateUpdate()
        {
            if(!valid)return;
            var local=core.transform.InverseTransformDirection(core.Acceleration);
            var goal=Vector3.ClampMagnitude(new Vector3(-local.z,0,local.x)*influence,limitDegrees);
            float omega=2*Mathf.PI*Mathf.Clamp(frequency,.1f,30);
            float time=Mathf.Min(.15f,Time.deltaTime)*Mathf.Max(.01f,recovery);
            for(int i=0;i<32 && time>0;i++)
            {
                float dt=Mathf.Min(time,.25f/omega);time-=dt;
                // Implicit damping stays stable when frames are missed.
                velocity=(velocity+(goal-displacement)*(omega*omega*dt))/(1+2*damping*omega*dt+omega*omega*dt*dt);
                displacement=Vector3.ClampMagnitude(displacement+velocity*dt,limitDegrees);
            }
            pivot.localRotation=rest*Quaternion.Euler(displacement);
        }
    }
}
