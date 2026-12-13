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
        float axis = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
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
        string hint = !player.Held && target.Operator ? "In use" : Hint(target, player.Held);
        GUI.Box(new Rect(x - 162, y + 18, 324, 44), target.Label + "\n" + hint);
    }

    internal static string Hint(Interactable target, bool holding)
    {
        if (PlayerInteractor.IsSteeringWheel(target))
            return holding ? "A/D to steer  •  E to let go" : "E to grab";
        if (target is PhysicalVehicleControl { kind: PhysicalVehicleControl.Kind.GearSelector } selector)
            return selector.Value == 0 ? "E to shift to Reverse" : "E to shift to Drive";
        if (target is PhysicalVehicleControl { IsPedal: true })
            return holding ? "Step away to release" : "Step up to the pedal";
        return holding ? "Release E to let go" : "Hold E";
    }
}
