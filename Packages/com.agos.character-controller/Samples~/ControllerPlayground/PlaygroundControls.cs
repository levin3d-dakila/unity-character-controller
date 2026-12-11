using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace Agos.Controller.Samples
{
    [DefaultExecutionOrder(-210)]
    public sealed class PlaygroundControls : MonoBehaviour
    {
        public CharacterControllerCore character;
        public CharacterMovementProfile[] profiles;
        CharacterInputReader reader;
        void Awake()=>reader=character.GetComponent<CharacterInputReader>();
        void Update()
        {
            var input=new CharacterInput();
#if ENABLE_INPUT_SYSTEM
            var keyboard=Keyboard.current;var pad=Gamepad.current;
            if(keyboard!=null)
            {
                input.move=new Vector2((keyboard.dKey.isPressed?1:0)-(keyboard.aKey.isPressed?1:0),(keyboard.wKey.isPressed?1:0)-(keyboard.sKey.isPressed?1:0));
                input.jumpPressed=keyboard.spaceKey.wasPressedThisFrame;input.jumpHeld=keyboard.spaceKey.isPressed;
                input.gait=keyboard.leftCtrlKey.isPressed?Gait.Crouch:keyboard.leftShiftKey.isPressed?Gait.Sprint:Gait.Run;
            }
            if(Mouse.current!=null && Mouse.current.rightButton.isPressed)input.look=Mouse.current.delta.ReadValue();
            if(pad!=null){input.move+=pad.leftStick.ReadValue();input.look+=pad.rightStick.ReadValue()*160*Time.deltaTime;input.jumpPressed|=pad.buttonSouth.wasPressedThisFrame;input.jumpHeld|=pad.buttonSouth.isPressed;}
#elif ENABLE_LEGACY_INPUT_MANAGER
            input.move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            input.jumpPressed=Input.GetButtonDown("Jump");input.jumpHeld=Input.GetButton("Jump");
            input.gait=Input.GetKey(KeyCode.LeftControl)?Gait.Crouch:Input.GetKey(KeyCode.LeftShift)?Gait.Sprint:Gait.Run;
            if(Input.GetMouseButton(1))input.look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*8;
#endif
            reader.Submit(input);
        }
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12,65,260,450),GUI.skin.box);
            GUILayout.Label("Movement playground");
            GUILayout.Label("WASD / left stick · Space / A to jump");
            GUILayout.Label("Right drag / right stick to orbit");
            foreach(var p in profiles)if(p && GUILayout.Button(p.name))character.ApplyProfile(p);
            GUILayout.Label($"Speed {character.Velocity.magnitude:F2} m/s");
            GUILayout.EndArea();
        }
    }
}
