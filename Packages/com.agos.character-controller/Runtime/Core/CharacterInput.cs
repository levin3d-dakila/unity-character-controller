using UnityEngine;

namespace Agos.Controller
{
    public enum Gait { Run, Walk, Jog, Sprint, Crouch }
    public struct CharacterInput
    {
        public Vector2 move, look;
        public Vector3 aim;
        public Gait gait;
        public bool jumpPressed, jumpHeld;
    }

    public interface ICharacterMotor
    {
        Vector3 Move(Vector3 delta);
        bool Grounded { get; }
        bool HitCeiling { get; }
        bool Resize(float height, CharacterMovementProfile.Terrain terrain);
    }

}
