#if UNITY_EDITOR
using UnityEngine;

// Scripted Play Mode input. The regular walker still performs every movement and collision.
public sealed class SandboxWalker : MonoBehaviour, IFixedWalker
{
    Rigidbody car;
    FirstPersonWalker walker;
    Vector2 desired;
    bool jumpRequested;

    public PlayerInteractor Interactor { get; private set; }
    Pose Cabin => new(car.position, car.rotation);
    public Vector3 Foot => MovingReferenceFrame.ToLocal(Cabin, walker.SimulationFoot);

    public static SandboxWalker Spawn(FirstPersonWalker source, Rigidbody car, Vector3 cabinLocalFoot,
        bool localView = false)
    {
        // Stage under an inactive parent so an active source cannot run keyboard or camera
        // callbacks on its clone before the input adapter is replaced.
        var staging = new GameObject("Sandbox walker staging");
        staging.SetActive(false);
        var clone = Instantiate(source, staging.transform);
        clone.gameObject.SetActive(false);
        clone.transform.SetParent(null, false);
        Destroy(staging);

        var cabin = new Pose(car.position, car.rotation);
        clone.transform.SetPositionAndRotation(MovingReferenceFrame.ToWorld(cabin, cabinLocalFoot),
            Quaternion.Euler(0, MovingReferenceFrame.Heading(cabin), 0));
        RemoveAdapter(clone.GetComponent<KeyboardWalker>());
        RemoveAdapter(clone.GetComponent<KeyboardInteractor>());
        clone.eyes.GetComponent<Camera>().enabled = localView;
        clone.eyes.GetComponent<AudioListener>().enabled = localView;

        var actor = clone.gameObject.AddComponent<SandboxWalker>();
        actor.car = car;
        actor.walker = clone;
        actor.Interactor = clone.GetComponent<PlayerInteractor>();
        actor.Interactor.enabled = true;
        clone.input = actor;
        clone.useMovingFrames = true;
        clone.enabled = true;
        clone.gameObject.SetActive(true);
        return actor;
    }

    static void RemoveAdapter(MonoBehaviour adapter)
    {
        if (!adapter) return;
        adapter.enabled = false;
        Destroy(adapter);
    }

    public void Move(Vector2 cabinXZ, bool jump = false)
    {
        desired = cabinXZ;
        jumpRequested |= jump;
    }

    public void Aim(Vector3 worldTarget) => walker.AimAt(worldTarget);

    Vector2 IWalker.Move
    {
        get
        {
            float angle = MovingReferenceFrame.Heading(Cabin) - walker.SimulationYaw;
            Vector3 local = Quaternion.Euler(0, angle, 0) * new Vector3(desired.x, 0, desired.y);
            return new Vector2(local.x, local.z);
        }
    }

    Vector2 IWalker.Look => Vector2.zero;
    bool IWalker.Jump
    {
        get
        {
            bool jump = jumpRequested;
            jumpRequested = false;
            return jump;
        }
    }
}
#endif
