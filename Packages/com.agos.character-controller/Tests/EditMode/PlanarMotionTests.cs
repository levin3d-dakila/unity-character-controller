using NUnit.Framework;
using System.Numerics;
namespace Agos.Controller.Tests
{
    public class PlanarMotionTests
    {
        [TestCase(30)][TestCase(60)][TestCase(120)]
        public void TimedResponse(int fps)
        {
            var settings=new MovementSettings();var motor=new PlanarMotion();float distance=0;
            for(int i=0;i<fps;i++)distance+=motor.Step(settings,Vector2.UnitX,Vector2.UnitX,5,1f/fps).X;
            Assert.That(distance,Is.EqualTo(4.75f).Within(.0002));
            float stopping=0;
            for(int i=0;i<fps;i++)stopping+=motor.Step(settings,Vector2.Zero,Vector2.UnitX,5,1f/fps).X;
            Assert.That(stopping,Is.EqualTo(.325f).Within(.0002));
            Assert.That(motor.Velocity.Length(),Is.Zero);
        }
        [Test] public void ReversalAndCornerRetention()
        {
            var settings=new MovementSettings();var state=new PlanarMotion();
            state.Step(settings,Vector2.UnitX,Vector2.UnitX,5,1);
            var other=state;
            state.Step(settings,-Vector2.UnitX,Vector2.UnitX,5,.11f);
            Assert.That(state.Velocity.Length(),Is.LessThan(.001));
            state.Step(settings,-Vector2.UnitX,Vector2.UnitX,5,.11f);
            Assert.That(state.Velocity.X,Is.EqualTo(-5).Within(.001));
            other.Step(settings,Vector2.UnitY,Vector2.UnitX,5,.07071068f);
            Assert.That(other.Velocity.Length(),Is.EqualTo(4).Within(.001));
        }
        [Test] public void SteadyStateSolverAllocation()
        {
            var settings=new MovementSettings();var motors=new PlanarMotion[64];
            var watch=new System.Diagnostics.Stopwatch();
            for(int i=0;i<motors.Length;i++)motors[i].Step(settings,Vector2.UnitX,Vector2.UnitX,5,.05f);
            long before=System.GC.GetAllocatedBytesForCurrentThread();
            watch.Start();
            for(int tick=0;tick<1200;tick++)
                for(int i=0;i<motors.Length;i++)
                    motors[i].Step(settings,(tick/20)%2==0?Vector2.UnitX:-Vector2.UnitX,Vector2.UnitX,5,1f/60);
            watch.Stop();
            long bytes=System.GC.GetAllocatedBytesForCurrentThread()-before;
            UnityEngine.Debug.Log($"Agos planar solver: 76,800 ticks in {watch.Elapsed.TotalMilliseconds:F2} ms, {bytes} managed bytes.");
            Assert.AreEqual(0,bytes);
        }
        [Test] public void AnalogAndActionAdvance()
        {
            var m=new PlanarMotion();var s=new MovementSettings{instant=true};
            m.Step(s,new Vector2(1,1),Vector2.UnitX,5,.1f);
            Assert.That(m.Velocity.Length(),Is.EqualTo(5).Within(.0001));
            m.Step(s,new Vector2(.4f,0),Vector2.UnitX,5,.1f);
            Assert.That(m.Velocity.Length(),Is.EqualTo(2).Within(.0001));
            var a=new DisplacementSettings();
            Assert.That(a.AdvanceWeight(Vector2.Zero,Vector2.UnitX),Is.EqualTo(1));
            Assert.That(a.AdvanceWeight(Vector2.UnitY,Vector2.UnitX),Is.EqualTo(.5));
            Assert.That(a.AdvanceWeight(-Vector2.UnitX,Vector2.UnitX),Is.Zero);
        }
    }
}
