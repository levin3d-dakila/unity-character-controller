using UnityEngine;
namespace Agos.Controller.Samples
{
    [DefaultExecutionOrder(-250)]
    public sealed class PlaygroundPlatform : MonoBehaviour
    {
        public Vector3 travel;
        public float frequency=.2f, turnSpeed;
        Vector3 start;
        void Awake()=>start=transform.position;
        void Update()
        {
            transform.position=start+travel*Mathf.Sin(Time.time*frequency*2*Mathf.PI);
            transform.Rotate(Vector3.up,turnSpeed*Time.deltaTime,Space.World);
            Physics.SyncTransforms();
        }
    }
}
