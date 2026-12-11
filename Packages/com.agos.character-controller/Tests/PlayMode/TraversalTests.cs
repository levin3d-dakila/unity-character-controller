using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Agos.Controller.Tests
{
    public class TraversalTests
    {
        GameObject world;
        CharacterControllerCore core;
        const float Dt=1f/60;
        GameObject Box(Vector3 center,Vector3 size)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.transform.SetParent(world.transform);go.transform.position=center;go.transform.localScale=size;return go;
        }
        void Step(int n,CharacterInput input=default)
        {
            Physics.SyncTransforms();
            for(int i=0;i<n;i++){core.Simulate(input,Dt);input.jumpPressed=false;}
        }
        [SetUp]public void Setup()
        {
            world=new GameObject("Traversal test");var root=new GameObject("Character");root.transform.SetParent(world.transform);
            root.AddComponent<CapsuleMotor>();core=root.AddComponent<CharacterControllerCore>();core.Settings.input.reference=MovementReference.World;
        }
        [UnityTearDown]public IEnumerator Cleanup(){Object.Destroy(world);yield return null;}
        [Test] public void WalkableSlopeAndStairs()
        {
            Box(new Vector3(0,-.5f,0),new Vector3(10,1,20));
            for(int i=0;i<6;i++)Box(new Vector3(0,(i+1)*.07f,.8f+i*.45f),new Vector3(2,(i+1)*.14f,.46f));
            Step(2);Step(36,new CharacterInput{move=Vector2.up});
            Assert.That(core.transform.position.y,Is.GreaterThan(.55f));Assert.IsTrue(core.Grounded);
            core.transform.position=new Vector3(3,.05f,0);core.CancelMovement();
            var ramp=Box(new Vector3(3,.53f,2.2f),new Vector3(1.5f,.18f,5));ramp.transform.rotation=Quaternion.Euler(-16,0,0);
            Step(30,new CharacterInput{move=Vector2.up});
            Assert.Greater(core.transform.position.y,.4f);Assert.IsTrue(core.Grounded);
        }
        [Test] public void TranslatingAndRotatingPlatform()
        {
            var platform=Box(new Vector3(0,-.5f,0),new Vector3(5,1,5));core.transform.position=Vector3.right;
            Step(3);Assert.IsTrue(core.Grounded);
            platform.transform.position+=Vector3.forward*.5f;platform.transform.rotation=Quaternion.Euler(0,30,0);Step(1);
            Vector3 expected=platform.transform.position+platform.transform.rotation*Vector3.right;
            Assert.That(core.transform.position.x,Is.EqualTo(expected.x).Within(.05f));Assert.That(core.transform.position.z,Is.EqualTo(expected.z).Within(.05f));
            Assert.That(Mathf.DeltaAngle(core.transform.eulerAngles.y,30),Is.EqualTo(0).Within(.1f));
        }
        [Test]public void BufferedJumpAndCoyoteEachConsumeOnePress()
        {
            var floor=Box(new Vector3(0,-.5f,0),new Vector3(8,1,8));int jumps=0;core.Jumped+=()=>jumps++;
            Step(2);floor.transform.position+=Vector3.down*3;Step(2);Step(1,new CharacterInput{jumpPressed=true,jumpHeld=true});
            Assert.AreEqual(1,jumps);Step(3,new CharacterInput{jumpHeld=true});Assert.AreEqual(1,jumps);
            floor.transform.position+=Vector3.up*3;core.transform.position=new Vector3(0,2,0);Physics.SyncTransforms();
            for(int i=0;i<150 && !(core.Velocity.y<0 && core.transform.position.y<.35f);i++)Step(1);
            Step(1,new CharacterInput{jumpPressed=true,jumpHeld=true});Step(12,new CharacterInput{jumpHeld=true});
            Assert.AreEqual(2,jumps);Assert.Greater(core.transform.position.y,.2f);
        }
        [Test]public void LowCeilingBlocksStandingUntilClear()
        {
            Box(new Vector3(0,-.5f,0),new Vector3(8,1,8));Step(2,new CharacterInput{gait=Gait.Crouch});
            var ceiling=Box(new Vector3(0,1.42f,0),new Vector3(2,.2f,2));Step(1);
            Assert.IsTrue(core.Crouching);ceiling.transform.position+=Vector3.up*4;Step(1);Assert.IsFalse(core.Crouching);
        }
    }
}
