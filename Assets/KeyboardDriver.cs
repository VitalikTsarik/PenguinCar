using UnityEngine;
using UnityEngine.InputSystem;

public interface IDriver
{
    float Accelerator { get; }
    float Reverse { get; }
    float Brake { get; }
    float Steering { get; }
    bool Handbrake { get; }
    bool ResetPressed { get; }
    void OnVehicleReset();
}

public class KeyboardDriver : MonoBehaviour, IDriver
{
    static int Held(Key key) => Keyboard.current?[key].isPressed == true ? 1 : 0;
    public float Accelerator => Held(Key.W);
    public float Reverse => Held(Key.S);
    public float Brake => 0;
    public float Steering => Held(Key.D) - Held(Key.A);
    public bool Handbrake => Held(Key.Space) != 0;
    public bool ResetPressed => Keyboard.current?.rKey.wasPressedThisFrame == true;
    public void OnVehicleReset() { } // Keyboard input has no stored commands.
}
