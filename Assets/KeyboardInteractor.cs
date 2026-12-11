using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(PlayerInteractor))]
public sealed class KeyboardInteractor : MonoBehaviour
{
    PlayerInteractor player;

    void Awake() => player = GetComponent<PlayerInteractor>();

    void LateUpdate()
    {
        var keyboard = Keyboard.current;
        if (!player.isActiveAndEnabled || keyboard == null || Cursor.lockState != CursorLockMode.Locked)
        {
            player.Release();
            return;
        }
        float axis = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
        player.Step(keyboard.eKey.wasPressedThisFrame, keyboard.eKey.isPressed, axis, Time.deltaTime);
    }

    void OnApplicationFocus(bool focused)
    {
        if (!focused && player) player.Release();
    }

    void OnDisable()
    {
        if (player) player.Release();
    }

    void OnGUI()
    {
        if (!player.isActiveAndEnabled || Cursor.lockState != CursorLockMode.Locked) return;
        float x = Screen.width * .5f, y = Screen.height * .5f;
        GUI.DrawTexture(new Rect(x - 2, y - 2, 4, 4), Texture2D.whiteTexture);
        var target = player.Held ? player.Held : player.Target;
        if (!target) return;
        string hint = !player.Held ? (target.Operator ? "In use" : "Hold E") :
            target is PhysicalVehicleControl { kind: PhysicalVehicleControl.Kind.Steering }
                ? "Left / Right to steer, release E to let go" : "Release E to let go";
        GUI.Box(new Rect(x - 162, y + 18, 324, 44), target.Label + "\n" + hint);
    }
}
