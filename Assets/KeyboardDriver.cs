using UnityEngine;
using UnityEngine.InputSystem;

public interface IDriver
{
    float Pedal { get; }
    float Steering { get; }
    bool Handbrake { get; }
    bool ResetPressed { get; }
}

public class KeyboardDriver : MonoBehaviour, IDriver
{
    static int Held(Key key) => Keyboard.current?[key].isPressed == true ? 1 : 0;
    public float Pedal => Held(Key.W) - Held(Key.S);
    public float Steering => Held(Key.D) - Held(Key.A);
    public bool Handbrake => Held(Key.Space) != 0;
    public bool ResetPressed => Keyboard.current?.rKey.wasPressedThisFrame == true;
}
