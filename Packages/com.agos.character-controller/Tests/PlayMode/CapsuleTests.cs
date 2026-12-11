using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Agos.Controller.Tests
{
    public class CapsuleTests
    {
        [UnityTest] public IEnumerator CapsuleStopsAtWallAndProfileIsPrivate()
        {
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.transform.position=Vector3.down*.5f;ground.transform.localScale=new Vector3(20,1,20);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(2,1,0);wall.transform.localScale=new Vector3(.2f,2,5);
            var root=new GameObject("Test character");var profile=ScriptableObject.CreateInstance<CharacterMovementProfile>();
            try
            {
                root.AddComponent<CapsuleMotor>();var core=root.AddComponent<CharacterControllerCore>();
                core.ApplyProfile(profile);core.Settings.movement.speed=7;
                Assert.That(profile.movement.speed,Is.EqualTo(5));core.Settings.input.reference=MovementReference.World;
                Physics.SyncTransforms();var reader=root.GetComponent<CharacterInputReader>();
                reader.Submit(new CharacterInput{move=Vector2.right});
                for(int i=0;i<90;i++)core.Simulate(new CharacterInput{move=Vector2.right},1f/60);
                Assert.That(root.transform.position.x,Is.InRange(1f,1.8f));Assert.IsTrue(core.Grounded);
                float before=root.transform.position.y;
                core.Simulate(new CharacterInput{jumpPressed=true,jumpHeld=true},1f/60);
                Assert.Greater(root.transform.position.y,before);
            }
            finally{Object.Destroy(root);Object.Destroy(ground);Object.Destroy(wall);Object.Destroy(profile);}
            yield return null;
        }
    }
}
