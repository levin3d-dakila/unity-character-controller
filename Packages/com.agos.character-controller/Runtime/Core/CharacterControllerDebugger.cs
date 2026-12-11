using UnityEngine;
namespace Agos.Controller
{
    [RequireComponent(typeof(CharacterControllerCore))]
    public sealed class CharacterControllerDebugger : MonoBehaviour
    {
        public bool overlay, vectors=true;
        CharacterControllerCore core;
        CharacterController capsule;
        readonly Vector3[] contacts=new Vector3[8];
        int contactFrame=-1,contactCount;
        void Awake(){core=GetComponent<CharacterControllerCore>();capsule=GetComponent<CharacterController>();}
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if(!vectors)return;
            if(contactFrame!=Time.frameCount){contactCount=0;contactFrame=Time.frameCount;}
            if(contactCount<contacts.Length)contacts[contactCount++]=hit.point;
        }
        void OnDrawGizmosSelected()
        {
            if(!enabled || !vectors || !core || !core.Settings)return;
            Vector3 p=transform.position+Vector3.up*.25f;
            Gizmos.color=Color.magenta;Gizmos.DrawRay(p,core.RawIntent);
            Gizmos.color=Color.white;Gizmos.DrawRay(p,core.transform.forward);
            Gizmos.color=Color.yellow;Gizmos.DrawRay(p,core.Desired*.25f);
            Gizmos.color=Color.green;Gizmos.DrawRay(p,core.Velocity*.25f);
            Gizmos.color=Color.red;Gizmos.DrawRay(p,core.Acceleration*.025f);
            if(core.StepAhead){Gizmos.color=Color.blue;Gizmos.DrawWireSphere(core.StepPoint,.06f);}
            Gizmos.color=Color.cyan;Gizmos.DrawRay(p,core.GroundNormal);
            Gizmos.DrawWireSphere(p+Vector3.ProjectOnPlane(core.Velocity,Vector3.up)*core.Settings.movement.stoppingSeconds*.5f,.08f);
            if(capsule)Gizmos.DrawWireCube(capsule.bounds.center,capsule.bounds.size);
            var terrain=core.Settings.grounding;
            float radius=Mathf.Clamp(terrain.probeRadius,.01f,terrain.radius);
            var start=transform.position+Vector3.up*(radius+.05f);
            var end=start-Vector3.up*(.05f+Mathf.Max(terrain.snapDistance,terrain.probeDistance));
            Gizmos.DrawWireSphere(start,radius);Gizmos.DrawLine(start,end);Gizmos.DrawWireSphere(end,radius);
            if(contactFrame>=Time.frameCount-1)
            {
                Gizmos.color=Color.red;
                for(int i=0;i<contactCount;i++)Gizmos.DrawWireSphere(contacts[i],.035f);
            }
        }
        void OnGUI()
        {
            if(!overlay || !core || !core.Settings)return;
            GUILayout.Label($"{core.profile?.name}   {core.Settings.movement.facing}   {core.Velocity.magnitude:F2} m/s   {core.Acceleration.magnitude:F1} m/s²");
            var state=!core.Grounded?(core.Velocity.y>0?"Rising":"Falling"):core.Reversing?"Reversing":core.Pivoting?"Pivoting":core.Velocity.sqrMagnitude<.01f?"Idle":core.CurrentGait.ToString();
            GUILayout.Label($"{state}   Target {core.Desired.magnitude:F2} m/s   Vertical {core.Velocity.y:F2} m/s   Landing {core.LandingImpact:F2} m/s");
            GUILayout.Label($"Ground {core.Grounded}   Slope {Vector3.Angle(Vector3.up,core.GroundNormal):F0}°   Jump buffer {core.JumpBuffer:F2}s   Coyote {core.CoyoteRemaining:F2}s   Modifiers {core.Modifiers.Count}");
        }
    }
}
