using UnityEngine;
namespace Agos.Controller
{
    [CreateAssetMenu(menuName="Agos/Surface Feedback Profile")]
    public sealed class SurfaceFeedbackProfile : ScriptableObject
    {
        [System.Serializable] public struct Entry
        {
            public PhysicsMaterial material;
            public AudioClip footstep,landing;
        }
        public Entry[] surfaces;
        public Entry fallback;
        public Entry Resolve(Collider surface)
        {
            if(surface && surfaces!=null)foreach(var entry in surfaces)if(entry.material==surface.sharedMaterial)return entry;
            return fallback;
        }
    }
}
