#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Agos.Controller;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Agos.Controller.Tests
{
    public class PlaygroundTests
    {
        [UnityTest]
        public IEnumerator ImportedWalkerMovesAndDrivesStrideFromMeasuredSpeed()
        {
            var guid = AssetDatabase.FindAssets("ControllerPlayground t:Scene", new[] { "Assets/Samples" }).Single();
            var scene = EditorSceneManager.LoadSceneInPlayMode(AssetDatabase.GUIDToAssetPath(guid),
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), transform.name);

            var core = Object.FindFirstObjectByType<CharacterControllerCore>();
            var camera = Object.FindFirstObjectByType<CharacterCameraRig>();
            Assert.AreEqual(core, camera.character);
            Assert.IsNotNull(core.profile);
            ((MonoBehaviour)core.GetComponent("PlaygroundControls")).enabled = false;
            var reader = core.GetComponent<CharacterInputReader>();
            var animator = core.GetComponentInChildren<Animator>();
            var runner = animator.transform.Find("Left runner");
            var start = core.transform.position;
            var min = float.PositiveInfinity;
            var max = float.NegativeInfinity;
            for (var elapsed = 0f; elapsed < .85f; elapsed += Time.deltaTime)
            {
                reader.Submit(new CharacterInput { move = Vector2.up });
                yield return null;
                min = Mathf.Min(min, runner.localPosition.z);
                max = Mathf.Max(max, runner.localPosition.z);
            }
            Assert.Greater(Vector3.Distance(start, core.transform.position), .5f);
            Assert.Greater(animator.GetFloat("Speed"), 1f);
            Assert.Greater(max - min, .05f, "The stride clip should move the runner.");
        }
    }
}
#endif
