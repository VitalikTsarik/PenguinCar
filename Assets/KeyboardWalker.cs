using UnityEngine;
using UnityEngine.InputSystem;

public interface IWalker
{
    Vector2 Move { get; }
    Vector2 Look { get; }
    bool Jump { get; }
}

public class KeyboardWalker : MonoBehaviour, IWalker
{
    static int Held(Key key) => Keyboard.current?[key].isPressed == true ? 1 : 0;
    public Vector2 Move => new(Held(Key.D) - Held(Key.A), Held(Key.W) - Held(Key.S));
    public Vector2 Look => Mouse.current?.delta.ReadValue() ?? Vector2.zero;
    public bool Jump => Keyboard.current?.spaceKey.wasPressedThisFrame == true;

    void OnEnable() => Cursor.lockState = CursorLockMode.Locked;
    void OnDisable() => Cursor.lockState = CursorLockMode.None;

    void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            Cursor.lockState = CursorLockMode.None;
        if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            Cursor.lockState = CursorLockMode.Locked;
    }
}
