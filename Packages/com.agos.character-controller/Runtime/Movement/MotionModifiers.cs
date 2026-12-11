using System.Collections.Generic;
using UnityEngine;

namespace Agos.Controller
{
    public struct MotionModifier
    {
        public int priority;
        public bool lockMovement, lockRotation, forceVelocity;
        public Vector3 velocity;
        public float speedScale, gravityScale;
        public static MotionModifier Default => new MotionModifier { speedScale=1,gravityScale=1 };
    }
    public sealed class MotionModifiers
    {
        struct Entry { public object owner; public MotionModifier value; }
        readonly List<Entry> entries = new List<Entry>();
        public int Count => entries.Count;
        public void Remove(object owner)
        {
            for(int i=entries.Count-1;i>=0;i--) if(ReferenceEquals(entries[i].owner,owner)) entries.RemoveAt(i);
        }
        public void Set(object owner,MotionModifier value)
        {
            if(owner==null)throw new System.ArgumentNullException(nameof(owner));
            Remove(owner); entries.Add(new Entry{owner=owner,value=value});
        }
        // Locks combine, scales multiply, highest priority forced velocity wins (newest breaks ties).
        public MotionModifier Resolve()
        {
            var result=MotionModifier.Default;
            int highest=int.MinValue;
            foreach(var entry in entries)
            {
                var v=entry.value;
                result.lockMovement |= v.lockMovement; result.lockRotation |= v.lockRotation;
                result.speedScale *= Mathf.Max(0,v.speedScale); result.gravityScale *= Mathf.Max(0,v.gravityScale);
                if(v.forceVelocity && v.priority>=highest){ highest=v.priority;result.forceVelocity=true;result.velocity=v.velocity; }
            }
            return result;
        }
    }
}
