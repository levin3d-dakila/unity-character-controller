using UnityEngine;
namespace Agos.Controller
{
    public sealed class CharacterInputReader : MonoBehaviour
    {
        CharacterInput latest;
        bool pendingJump;
        public void Submit(CharacterInput input) { pendingJump |= input.jumpPressed; latest = input; }
        public CharacterInput Consume()
        {
            var frame = latest;
            frame.jumpPressed = pendingJump;
            pendingJump = false;
            return frame;
        }
        void OnDisable() { latest = default; pendingJump = false; }
    }
}
