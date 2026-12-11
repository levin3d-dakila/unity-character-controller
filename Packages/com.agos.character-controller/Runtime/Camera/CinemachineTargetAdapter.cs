using UnityEngine;
namespace Agos.Controller
{
    // Use this transform as a Cinemachine Tracking Target. Cinemachine owns the output camera.
    [DefaultExecutionOrder(100)]
    public sealed class CinemachineTargetAdapter : MonoBehaviour
    {
        public CharacterControllerCore character;
        public float height=1.5f, lookAheadSeconds=.06f, dampingSeconds=.08f;
        Vector3 lead,rate;
        void LateUpdate()
        {
            if(!character || transform==character.transform)return;
            var goal=Vector3.ProjectOnPlane(character.Velocity,Vector3.up)*lookAheadSeconds;
            lead=Vector3.SmoothDamp(lead,goal,ref rate,dampingSeconds);
            transform.SetPositionAndRotation(character.transform.position+Vector3.up*height+lead,character.transform.rotation);
        }
    }
}
