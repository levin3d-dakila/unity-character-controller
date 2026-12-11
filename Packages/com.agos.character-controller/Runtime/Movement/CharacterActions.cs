using UnityEngine;
namespace Agos.Controller
{
    // Plays collision-resolved displacement on the next simulation tick. The caller holds the ownership token.
    [DefaultExecutionOrder(-150),RequireComponent(typeof(CharacterControllerCore))]
    public sealed class CharacterActions : MonoBehaviour
    {
        public bool Active => owner!=null;
        CharacterControllerCore core;
        object owner;
        int priority;
        struct Request
        {
            public object owner;
            public int rank;
            public Vector3 direction;
            public float metres, seconds, expires;
            public AnimationCurve progress;
            public bool interruptible;
        }
        Request buffered;
        public void BufferDash(object source,int rank,Vector3 direction,float metres,float seconds,AnimationCurve progress=null,bool canInterrupt=true)
        {
            if(source==null || (buffered.owner!=null && buffered.expires>=Time.time && buffered.rank>rank))return;
            buffered=new Request{owner=source,rank=rank,direction=direction,metres=metres,seconds=seconds,progress=progress,interruptible=canInterrupt,
                expires=Time.time+core.Settings.input.bufferSeconds};
        }
        Vector3 forward;
        float distance,duration,elapsed;
        AnimationCurve curve;
        bool interruptible;
        void Awake()=>core=GetComponent<CharacterControllerCore>();
        public bool TryDash(object source,int rank,Vector3 direction,float metres,float seconds,AnimationCurve progress=null,bool canInterrupt=true)
        {
            if(source==null || seconds<=0 || direction.sqrMagnitude<.00001f || (Active && (!interruptible || rank<priority)))return false;
            Finish();owner=source;priority=rank;forward=direction.normalized;distance=metres;duration=seconds;elapsed=0;curve=progress;interruptible=canInterrupt;
            return true;
        }
        public bool Cancel(object source)
        {
            if(!ReferenceEquals(owner,source) || !interruptible)return false;
            Finish();return true;
        }
        float Progress(float t)
        {
            if(curve==null)return Mathf.SmoothStep(0,1,t);
            float start=curve.Evaluate(0),span=curve.Evaluate(1)-start;
            return Mathf.Abs(span)<.0001f?t:Mathf.Clamp01((curve.Evaluate(t)-start)/span);
        }
        void Update()
        {
            if(Active && elapsed>=duration)Finish();
            if(buffered.owner!=null && (Time.time>buffered.expires ||
                TryDash(buffered.owner,buffered.rank,buffered.direction,buffered.metres,buffered.seconds,buffered.progress,buffered.interruptible)))buffered=default;
            if(!Active)return;
            float dt=Time.deltaTime;if(dt<=0)return;
            float a=Progress(elapsed/duration);elapsed=Mathf.Min(duration,elapsed+dt);
            var modifier=MotionModifier.Default;modifier.priority=priority;modifier.forceVelocity=true;
            modifier.velocity=forward*((Progress(elapsed/duration)-a)*distance/dt);
            core.Modifiers.Set(this,modifier);
        }
        void Finish(){if(core)core.Modifiers.Remove(this);owner=null;}
        void OnDisable(){buffered=default;Finish();}
    }
}
