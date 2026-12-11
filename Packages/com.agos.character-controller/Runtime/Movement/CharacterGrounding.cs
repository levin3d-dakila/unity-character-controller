using UnityEngine;

namespace Agos.Controller
{
    public sealed class CharacterGrounding : MonoBehaviour
    {
        readonly RaycastHit[] hits = new RaycastHit[16];
        public RaycastHit Surface { get; private set; }
        public Vector3 StepPoint { get; private set; }
        public bool StepAhead { get; private set; }
        public void ProbeStep(Vector3 direction,CharacterMovementProfile.Terrain terrain)
        {
            StepAhead=false;
            if(terrain.stepHeight<=0 || terrain.stepDetectionDistance<=0 || direction.sqrMagnitude<.00001f)return;
            var start=transform.position+Vector3.up*.04f;
            float distance=terrain.radius+terrain.stepDetectionDistance;
            if(!Physics.Raycast(start,direction.normalized,out var riser,distance,terrain.obstacleMask,QueryTriggerInteraction.Ignore) ||
                riser.transform.IsChildOf(transform) || Vector3.Angle(Vector3.up,riser.normal)<terrain.walkableSlope)return;
            var top=riser.point+direction.normalized*.05f;top.y=transform.position.y+terrain.stepHeight+.04f;
            if(!Physics.Raycast(top,Vector3.down,out var surface,terrain.stepHeight+.04f,terrain.groundMask,QueryTriggerInteraction.Ignore))return;
            if(surface.point.y<=transform.position.y+.02f || Vector3.Angle(surface.normal,Vector3.up)>terrain.walkableSlope)return;
            StepAhead=true;StepPoint=surface.point;
        }
        public bool Probe(CharacterMovementProfile.Terrain terrain)
        {
            float radius = Mathf.Clamp(terrain.probeRadius,.01f,terrain.radius);
            Vector3 start = transform.position + Vector3.up*(radius+.05f);
            int count = Physics.SphereCastNonAlloc(start,radius,Vector3.down,hits,
                .05f + Mathf.Max(terrain.snapDistance,terrain.probeDistance),terrain.groundMask,QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            Surface = default;
            for(int i=0;i<count;i++)
            {
                var hit = hits[i];
                if (hit.distance <= 0 || hit.distance >= nearest || hit.transform.IsChildOf(transform)) continue;
                nearest = hit.distance;
                Surface = hit;
            }
            return Surface.collider && Vector3.Angle(Surface.normal,Vector3.up) <= terrain.walkableSlope;
        }
    }
}
