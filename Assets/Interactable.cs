using UnityEngine;

// Each interaction has one operator. The interactor validates reach before every use.
[RequireComponent(typeof(Collider))]
public abstract class Interactable : MonoBehaviour
{
    public PlayerInteractor Operator { get; private set; }
    public abstract string Label { get; }
    public virtual bool Available => isActiveAndEnabled;
    public virtual bool CanReachFrom(Vector3 eye) => Available;

    internal bool TryGrab(PlayerInteractor player)
    {
        if (!Available || Operator || player.Held) return false;
        Operator = player;
        return true;
    }

    internal void Release(PlayerInteractor player)
    {
        if (Operator != player) return;
        Operator = null;
        OnReleased();
    }

    internal abstract void Operate(float axis, float dt);
    protected abstract void OnReleased();

    protected virtual void OnDisable()
    {
        if (Operator) Operator.Release();
    }
}
