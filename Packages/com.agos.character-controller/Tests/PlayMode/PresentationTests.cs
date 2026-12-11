using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
namespace Agos.Controller.Tests
{
    public class PresentationTests
    {
        [UnityTest]public IEnumerator ObstructionRetractsCameraAndVisualPivotRestoresPose()
        {
            var root=new GameObject("Presentation test root");var profile=ScriptableObject.CreateInstance<CharacterCameraProfile>();
            try
            {
                var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.SetParent(root.transform);floor.transform.position=Vector3.down*.5f;floor.transform.localScale=new Vector3(30,1,30);
                var actor=new GameObject("Character");actor.transform.SetParent(root.transform);actor.AddComponent<CapsuleMotor>();var core=actor.AddComponent<CharacterControllerCore>();
                var visual=new GameObject("Visual offset");visual.transform.SetParent(actor.transform,false);visual.transform.localRotation=Quaternion.Euler(0,17,0);
                visual.SetActive(false);var motion=visual.AddComponent<CharacterProceduralMotion>();motion.core=core;motion.pivot=visual.transform;visual.SetActive(true);
                var camera=new GameObject("Camera");camera.transform.SetParent(root.transform);camera.SetActive(false);
                var rig=camera.AddComponent<CharacterCameraRig>();rig.profile=profile;rig.target=actor.transform;rig.character=core;
                profile.mode=CameraMode.FixedAngle;profile.fixedPitch=0;profile.distance=5;camera.SetActive(true);
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.SetParent(root.transform);wall.transform.position=new Vector3(0,1.5f,-2);
                wall.transform.localScale=new Vector3(8,4,.2f);Physics.SyncTransforms();
                yield return null;yield return null;
                Assert.That(camera.transform.position.z,Is.InRange(-1.85f,-.3f));
                var reader=actor.GetComponent<CharacterInputReader>();reader.Submit(new CharacterInput{move=Vector2.right});
                yield return null;yield return null;
                motion.enabled=false;Assert.That(Quaternion.Angle(visual.transform.localRotation,Quaternion.Euler(0,17,0)),Is.LessThan(.01));
                Assert.That(visual.transform.localPosition.sqrMagnitude,Is.LessThan(.0001));
                profile.mode=CameraMode.External;var external=new Vector3(4,4,4);camera.transform.position=external;yield return null;
                Assert.AreEqual(external,camera.transform.position);
            }
            finally{Object.Destroy(root);Object.Destroy(profile);}
            yield return null;
        }
    }
}
