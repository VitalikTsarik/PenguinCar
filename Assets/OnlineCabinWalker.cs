using UnityEngine;

// Host input source for one authenticated connection.
public sealed class OnlineCabinWalker : MonoBehaviour, IFixedWalker
{
    const float InputTimeout = .5f;
    CabinInput input;
    float receivedAt = float.NegativeInfinity;
    uint jump, grab;

    public FirstPersonWalker Walker { get; set; }
    public PlayerInteractor Interactor { get; set; }
    public int Slot { get; set; }
    public float AppliedLookYaw { get; private set; }
    bool Playing => !input.Suspended && Time.unscaledTime - receivedAt <= InputTimeout;
    public Vector2 Move => Playing ? input.Move : Vector2.zero;
    public Vector2 Look => Vector2.zero;
    public bool Jump
    {
        get
        {
            bool pressed = Playing && input.Jump != jump;
            jump = input.Jump;
            return pressed;
        }
    }

    public void Receive(CabinInput next)
    {
        if (next.Sequence <= input.Sequence || !Finite(next.Move) || !float.IsFinite(next.Steer) ||
            !float.IsFinite(next.LookYaw) || !float.IsFinite(next.LookPitch)) return;
        next.Move = Vector2.ClampMagnitude(next.Move, 1);
        next.Steer = Mathf.Clamp(next.Steer, -1, 1);
        next.LookYaw %= 360;
        input = next;
        receivedAt = Time.unscaledTime;
    }

    public void ClearInput()
    {
        receivedAt = float.NegativeInfinity;
        input = default;
        jump = grab = 0;
        AppliedLookYaw = 0;
    }

    public void ProcessLook()
    {
        if (!Playing) return;
        Walker.ApplyAim(Mathf.DeltaAngle(AppliedLookYaw, input.LookYaw), input.LookPitch);
        AppliedLookYaw = input.LookYaw;
    }

    public void ProcessInteraction(float dt)
    {
        if (Playing) Interactor.Step(input.Grab != grab, input.Hold, input.Steer, dt);
        else Interactor.Release();
        grab = input.Grab;
    }

    static bool Finite(Vector2 value) => float.IsFinite(value.x) && float.IsFinite(value.y);
}
