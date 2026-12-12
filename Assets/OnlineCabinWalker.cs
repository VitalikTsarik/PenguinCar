using UnityEngine;

// Host input source for one authenticated connection.
public sealed class OnlineCabinWalker : MonoBehaviour, IFixedWalker
{
    const float InputTimeout = .5f;
    CabinInput input;
    float receivedAt = float.NegativeInfinity;
    uint jump, grab;
    Vector2 consumedLook;

    public FirstPersonWalker Walker { get; set; }
    public PlayerInteractor Interactor { get; set; }
    public int Slot { get; set; }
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
        if (next.Sequence <= input.Sequence || !Finite(next.Move) ||
            !Finite(next.Look) || !float.IsFinite(next.Steer)) return;
        next.Move = Vector2.ClampMagnitude(next.Move, 1);
        next.Steer = Mathf.Clamp(next.Steer, -1, 1);
        input = next;
        receivedAt = Time.unscaledTime;
    }

    public void ClearInput()
    {
        receivedAt = float.NegativeInfinity;
        input = default;
        jump = grab = 0;
        consumedLook = Vector2.zero;
    }

    public void ProcessLook()
    {
        if (!Playing) return;
        Vector2 delta = input.Look - consumedLook;
        Walker.ApplyLook(new Vector2(Mathf.Clamp(delta.x, -180, 180), Mathf.Clamp(delta.y, -170, 170)));
        consumedLook = input.Look;
    }

    public void ProcessInteraction(float dt)
    {
        if (Playing) Interactor.Step(input.Grab != grab, input.Hold, input.Steer, dt);
        else Interactor.Release();
        grab = input.Grab;
    }

    static bool Finite(Vector2 value) => float.IsFinite(value.x) && float.IsFinite(value.y);
}
