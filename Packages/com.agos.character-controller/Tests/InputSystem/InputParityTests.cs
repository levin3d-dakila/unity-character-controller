using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Agos.Controller.Tests
{
    public class InputParityTests : InputTestFixture
    {
        [Test] public void SharedBindingsStayEnabledUntilLastConsumerLeaves()
        {
            var asset=ScriptableObject.CreateInstance<InputActionAsset>();
            var action=asset.AddActionMap("Gameplay").AddAction("Move",InputActionType.Value);
            var binding=InputActionReference.Create(action);
            var first=new GameObject("First");var second=new GameObject("Second");
            try
            {
                first.SetActive(false);second.SetActive(false);
                first.AddComponent<CharacterActionInput>().movement=binding;
                second.AddComponent<CharacterActionInput>().movement=binding;
                first.SetActive(true);second.SetActive(true);first.SetActive(false);
                Assert.IsTrue(action.enabled);
                second.SetActive(false);Assert.IsFalse(action.enabled);
                action.Enable();first.SetActive(true);first.SetActive(false);
                Assert.IsTrue(action.enabled);
            }
            finally
            {
                Object.DestroyImmediate(first);Object.DestroyImmediate(second);
                Object.DestroyImmediate(binding);Object.DestroyImmediate(asset);
            }
        }

        [Test] public void KeyboardAndPadReachSameCommandAndJumpEdgeIsConsumedOnce()
        {
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var pad=InputSystem.AddDevice<Gamepad>();
            var root=new GameObject("Input test");
            try
            {
                var adapter=root.AddComponent<CharacterActionInput>();
                var reader=root.GetComponent<CharacterInputReader>();
                Press(keyboard.wKey);Press(keyboard.spaceKey);
                adapter.SendMessage("Update");var keys=reader.Consume();
                Assert.AreEqual(Vector2.up,keys.move,"W binding");
                Assert.IsTrue(keys.jumpPressed,"Jump edge");
                Assert.IsFalse(reader.Consume().jumpPressed,"Edge consumed twice");
                Release(keyboard.wKey);Set(pad.leftStick,Vector2.up);
                adapter.SendMessage("Update");Assert.AreEqual(keys.move,reader.Consume().move,"Left stick binding");
                Set(pad.leftStick,Vector2.up*.55f);adapter.SendMessage("Update");
                Assert.That(reader.Consume().move.magnitude,Is.InRange(.1f,.9f));
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
