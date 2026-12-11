using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Agos.Controller
{
    [DefaultExecutionOrder(-200),RequireComponent(typeof(CharacterInputReader))]
    public sealed class CharacterActionInput : MonoBehaviour
    {
        public InputActionReference movement, look, jump, sprint, crouch;
        CharacterInputReader reader;
        InputAction defaultMove, defaultLook, defaultJump;
        InputAction Move => movement?movement.action:defaultMove;
        InputAction Look => look?look.action:defaultLook;
        InputAction Jump => jump?jump.action:defaultJump;
        // Only actions first enabled by this adapter group are released by the group.
        static readonly Dictionary<InputAction,int> sharedActions = new Dictionary<InputAction,int>();
        readonly List<InputAction> acquired = new List<InputAction>();
        void Awake()
        {
            reader=GetComponent<CharacterInputReader>();
            defaultMove=new InputAction("Move",InputActionType.Value);
            defaultMove.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            defaultMove.AddBinding("<Gamepad>/leftStick");
            defaultLook=new InputAction("Look",InputActionType.Value);defaultLook.AddBinding("<Mouse>/delta");defaultLook.AddBinding("<Gamepad>/rightStick");
            defaultJump=new InputAction("Jump",InputActionType.Button,"<Keyboard>/space");defaultJump.AddBinding("<Gamepad>/buttonSouth");
        }
        void OnEnable()
        {
            foreach(var action in new[]{Move,Look,Jump,sprint?sprint.action:null,crouch?crouch.action:null})
                {
                    if(action==null || acquired.Contains(action))continue;
                    if(sharedActions.TryGetValue(action,out int count))sharedActions[action]=count+1;
                    else if(!action.enabled){action.Enable();sharedActions.Add(action,1);}
                    else continue;
                    acquired.Add(action);
                }
        }
        void Update()
        {
            var view=Look.ReadValue<Vector2>();
            if(Look.activeControl?.device is Gamepad)view*=160*Time.deltaTime;
            reader.Submit(new CharacterInput{move=Move.ReadValue<Vector2>(),look=view,jumpHeld=Jump.IsPressed(),jumpPressed=Jump.WasPressedThisFrame(),
                gait=crouch && crouch.action.IsPressed()?Gait.Crouch:sprint && sprint.action.IsPressed()?Gait.Sprint:Gait.Run});
        }
        void OnDisable()
        {
            foreach(var action in acquired)
            {
                int remaining=sharedActions[action]-1;
                if(remaining>0)sharedActions[action]=remaining;
                else{sharedActions.Remove(action);action.Disable();}
            }
            acquired.Clear();
            reader.Submit(default);
        }
        void OnDestroy(){defaultMove?.Dispose();defaultLook?.Dispose();defaultJump?.Dispose();}
    }
}
