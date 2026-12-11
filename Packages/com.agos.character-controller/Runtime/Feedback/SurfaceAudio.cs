using UnityEngine;
namespace Agos.Controller
{
    [RequireComponent(typeof(AudioSource),typeof(CharacterFeedback))]
    public sealed class SurfaceAudio : MonoBehaviour
    {
        public SurfaceFeedbackProfile profile;
        AudioSource audioSource;
        CharacterFeedback source;
        void Awake(){audioSource=GetComponent<AudioSource>();source=GetComponent<CharacterFeedback>();}
        void OnEnable()=>source.feedback.AddListener(Play);
        void OnDisable()=>source.feedback.RemoveListener(Play);
        void Play(MovementEvent e)
        {
            if(!profile)return;
            var surface=profile.Resolve(e.surface);
            var clip=e.kind=="Footstep"?surface.footstep:e.kind=="Landed"?surface.landing:null;
            if(clip)audioSource.PlayOneShot(clip);
        }
    }
}
