using System;
using System.Numerics;
#if UNITY_5_3_OR_NEWER
using Tip = UnityEngine.TooltipAttribute;
#else
using Tip = System.ComponentModel.DescriptionAttribute;
#endif

namespace Agos.Controller
{
    public enum FacingMode { Movement, Camera, Aim, Target, Independent, External }

    // Uniformly spaced normalized samples. Empty curves use the supplied linear/default response.
    [Serializable]
    public class ResponseCurve
    {
        public float[] samples=Array.Empty<float>();
        public float Evaluate(float t,float fallback)
        {
            if(samples==null || samples.Length<2)return fallback;
            float index=Math.Max(0,Math.Min(1,t))*(samples.Length-1);
            int left=Math.Min((int)index,samples.Length-2);
            return samples[left]+(samples[left+1]-samples[left])*(index-left);
        }
    }

    [Serializable]
    public class MovementSettings
    {
        [Tip("Maximum run speed (m/s) before direction, gait and gameplay modifiers.")] public float speed=5;
        [Tip("Time from rest to full run speed (s).")] public float accelerationSeconds=.10f;
        [Tip("Time from full speed to rest after input release (s).")] public float stoppingSeconds=.13f;
        [Tip("Time from full forward to full reverse at equal speed (s).")] public float reversalSeconds=.22f;
        [Tip("Fraction of speed retained at the midpoint of a 90-degree turn.")] public float cornerRetention=.8f;
        [Tip("Speed multiplier when moving opposite independent facing.")] public float backpedal=.9f;
        [Tip("Speed multiplier for motion perpendicular to independent facing.")] public float strafe=1;
        [Tip("Maximum normal facing rate (degrees/s).")] public float turnDegrees=720;
        [Tip("Maximum selected-target facing rate (degrees/s).")] public float targetTurnDegrees=900;
        public ResponseCurve accelerationResponse=new ResponseCurve(), decelerationResponse=new ResponseCurve(), turnDurationResponse=new ResponseCurve();
        public float minimumSpeed, stopThreshold=.0001f;
        public bool instant;
        public FacingMode facing = FacingMode.Movement;
    }

    // State belongs to one actor. A reversal keeps its original duration across zero velocity.
    public struct PlanarMotion
    {
        public Vector2 Velocity { get; private set; }
        public Vector2 Desired { get; private set; }
        public bool Reversing { get; private set; }
        public bool Pivoting { get; private set; }
        Vector2 start;
        float elapsed, duration, cornerBoost;
        ResponseCurve response;

        public static Vector2 ClampInput(Vector2 input) =>
            input.LengthSquared() > 1 ? Vector2.Normalize(input) : input;

        public static Vector2 Turn(Vector2 current, Vector2 goal, float degrees)
        {
            if (goal.LengthSquared() < .000001f) return current;
            goal = Vector2.Normalize(goal);
            if (current.LengthSquared() < .000001f) return goal;
            float angle = (float)Math.Atan2(current.X * goal.Y - current.Y * goal.X, Vector2.Dot(current, goal));
            float limit = Math.Max(0, degrees) * (float)Math.PI / 180;
            angle = Math.Max(-limit, Math.Min(limit, angle));
            float c = (float)Math.Cos(angle), s = (float)Math.Sin(angle);
            return Vector2.Normalize(new Vector2(c * current.X - s * current.Y, s * current.X + c * current.Y));
        }

        // Returns integrated displacement (metres), including the fraction of a tick after reaching goal.
        public Vector2 Step(MovementSettings settings, Vector2 input, Vector2 facing, float maxSpeed, float dt, bool independentFacing=false)
        {
            if (dt <= 0) return Vector2.Zero;
            input = ClampInput(input);
            float magnitude = input.Length();
            Vector2 direction = magnitude > .00001f ? input / magnitude : Vector2.Zero;
            float forward = Vector2.Dot(direction, facing);
            float longitudinal = forward < 0 ? settings.backpedal : 1;
            float scale = !independentFacing && settings.facing == FacingMode.Movement ? 1 :
                settings.strafe + (longitudinal - settings.strafe) * Math.Min(1, Math.Abs(forward));
            Vector2 goal = input * Math.Max(0, maxSpeed * scale);
            if(goal.LengthSquared()>0 && goal.Length()<settings.minimumSpeed)goal=direction*Math.Min(maxSpeed,settings.minimumSpeed);
            if(goal.LengthSquared()<settings.stopThreshold*settings.stopThreshold)goal=Vector2.Zero;
            if (settings.instant)
            {
                Desired = Velocity = goal;
                elapsed = duration = 0;
                Pivoting = Reversing = false;
                return goal * dt;
            }
            if (Vector2.DistanceSquared(goal, Desired) > .00000001f)
            {
                Desired = goal;
                start = Velocity;
                elapsed = 0;
                float from = start.Length(), to = goal.Length();
                float alignment = from * to > .00001f ? Vector2.Dot(start, goal) / (from * to) : 1;
                Reversing = alignment < -.7f;
                Pivoting = alignment < .5f && !Reversing;
                float rateSeconds = to < from ? settings.stoppingSeconds : settings.accelerationSeconds;
                if (alignment < 0) rateSeconds += (settings.reversalSeconds * .5f - rateSeconds) * Math.Min(1, -alignment);
                duration = Math.Max(.00001f, rateSeconds * Vector2.Distance(start, goal) / Math.Max(.001f, maxSpeed));
                float angle=(float)(Math.Acos(Math.Max(-1,Math.Min(1,alignment)))/Math.PI);
                duration*=Math.Max(.001f,settings.turnDurationResponse?.Evaluate(angle,1)??1);
                response=to<from?settings.decelerationResponse:settings.accelerationResponse;
                // Midpoint of a linear 90-degree turn retains sqrt(.5) of speed.
                cornerBoost = Pivoting ? (settings.cornerRetention / .70710678f - 1) * (1 - Math.Abs(alignment)) : 0;
            }
            if (elapsed >= duration) return Velocity * dt;
            float slice = Math.Min(dt, duration - elapsed);
            float a = elapsed / duration, b = Math.Min(1, (elapsed + slice) / duration);
            // Simpson integrates the cubic corner response exactly.
            Vector2 delta = (Sample(a) + 4 * Sample((a + b) * .5f) + Sample(b)) * (slice / 6);
            elapsed += slice;
            Velocity = Sample(b);
            if (b >= .999999f) { Velocity = Desired; Pivoting = Reversing = false; }
            return delta + Desired * (dt - slice);
        }

        Vector2 Sample(float t)
        {
            float progress=t<=0?0:t>=1?1:Math.Max(0,Math.Min(1,response?.Evaluate(t,t)??t));
            return Vector2.Lerp(start,Desired,progress)*(1+4*progress*(1-progress)*cornerBoost);
        }
    }

    [Serializable]
    public class DisplacementSettings
    {
        [Tip("World travel in metres at full advance. Zero disables this step.")] public float distance;
        [Tip("Seconds over which motion is distributed.")] public float duration=.24f;
        [Tip("Blend linear progress (0) with smooth start and finish (1).")] public float ease=1;
        [Tip("Maximum angle from starting direction toward movement input (degrees).")] public float steeringDegrees=12;
        [Tip("Strength of analog directional weighting (0 to 1).")] public float inputInfluence=1;
        [Tip("Maximum total facing correction for the whole action (degrees).")] public float facingCorrection=25;
        public ResponseCurve progress=new ResponseCurve();
        public float Evaluate(float t)
        {
            if(t<=0)return 0;
            if(t>=1)return 1;
            return Math.Max(0,Math.Min(1,progress?.Evaluate(t,Progress(t,ease))??Progress(t,ease)));
        }
        public bool interruptible = true, requiresTarget = true;

        public static float Progress(float t, float ease)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t + (t * t * (3 - 2 * t) - t) * Math.Max(0, Math.Min(1, ease));
        }
        public float AdvanceWeight(Vector2 input, Vector2 forward)
        {
            float amount = Math.Min(1, input.Length());
            if (amount < .00001f) return 1;
            float dot = Math.Max(-1, Math.Min(1, Vector2.Dot(Vector2.Normalize(input), forward)));
            if (dot < -.999f) return 0;
            return 1 - amount * Math.Max(0, Math.Min(1, inputInfluence)) * (1 - dot) * .5f;
        }
    }
}
