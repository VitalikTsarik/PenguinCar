using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerInteractor : MonoBehaviour
{
    public Transform eyes;
    [Min(.01f)] public float reach = .36f;
    public Interactable Held { get; private set; }
    public Interactable Target { get; private set; }
    internal bool IsSteering => IsSteeringWheel(Held);

    FirstPersonWalker walker;
    Collider grip;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void Awake() => walker = GetComponent<FirstPersonWalker>();

    // Called by the input adapter. Cast from the simulation pose because vehicle
    // colliders can be a physics step ahead of the rendered first-person camera.
    public void Step(bool pressed, bool held, float axis, float dt)
    {
        if (!isActiveAndEnabled) return;
        Target = null;
        if (!Held || Held is PhysicalVehicleControl { IsPedal: true })
        {
            var pedal = PedalAtFeet();
            if (Held && Held == pedal) return;
            if (Held) Release();
            if (pedal && pedal.TryGrab(this))
            {
                Held = pedal;
                pedal.Operate(0, dt);
                return;
            }
        }

        Pose view = walker ? walker.InteractionPose : new Pose(eyes.position, eyes.rotation);
        if (Held)
        {
            if ((IsSteering ? pressed || !WheelSupportedByCabin(grip) : !held) ||
                !Held.CanReachFrom(view.position) || !InReach(view.position))
            {
                Release();
                return;
            }
        }
        else
        {
            var hit = FirstObstacle(view.position, view.forward, reach, QueryTriggerInteraction.Collide);
            if (!hit || !hit.TryGetComponent(out Interactable target) || !target.CanReachFrom(view.position))
                return;

            bool wheel = IsSteeringWheel(target);
            if (wheel && !WheelSupportedByCabin(hit)) return;

            Target = target;
            if (target.Operator || target is PhysicalVehicleControl { IsPedal: true }) return;
            bool align = wheel && walker && walker.useMovingFrames;
            Vector3 stance = align ? ((PhysicalVehicleControl)target).SteeringFoot : default;
            Vector3? bend = null;
            if (align && !walker.TryGetSteeringPath(stance, out bend))
            {
                Target = null;
                return;
            }
            bool shift = target is PhysicalVehicleControl { kind: PhysicalVehicleControl.Kind.GearSelector };
            if (!pressed || (!wheel && !shift && !held) || !target.TryGrab(this)) return;
            Held = target;
            if (align) walker.BeginSteeringStance(stance, bend);
            if (shift)
            {
                Held.Operate(0, dt);
                Release();
                Target = target;
                return;
            }
            grip = hit;
        }
        Held.Operate(Mathf.Clamp(axis, -1, 1), dt);
    }

    bool WheelSupportedByCabin(Collider wheel) => !walker || !walker.useMovingFrames ||
        (wheel && walker.isActiveAndEnabled && walker.SupportFrame &&
            walker.SupportFrame == MovingReferenceFrame.On(wheel));

    PhysicalVehicleControl PedalAtFeet()
    {
        if (!walker || !walker.isActiveAndEnabled || !walker.SupportFrame) return null;
        return walker.SupportFrame.TryGetComponent(out VehicleControlAggregator vehicle)
            ? vehicle.PedalAt(walker.SupportLocalFoot) : null;
    }

    internal static bool IsSteeringWheel(Interactable target) =>
        target && target is PhysicalVehicleControl { kind: PhysicalVehicleControl.Kind.Steering };

    bool InReach(Vector3 origin)
    {
        if (!grip || !grip.enabled) return false;
        Vector3 delta = grip.ClosestPoint(origin) - origin;
        if (delta.sqrMagnitude > reach * reach) return false;
        var obstacle = FirstObstacle(origin, delta.normalized, delta.magnitude, QueryTriggerInteraction.Ignore);
        return !obstacle || obstacle == grip;
    }

    // The cabin can carry the eye pose ahead of our own capsule between physics ticks.
    Collider FirstObstacle(Vector3 origin, Vector3 direction, float distance, QueryTriggerInteraction triggers)
    {
        int count = Physics.RaycastNonAlloc(origin, direction, hits, distance, Physics.DefaultRaycastLayers, triggers);
        var results = count == hits.Length
            ? Physics.RaycastAll(origin, direction, distance, Physics.DefaultRaycastLayers, triggers)
            : hits;
        Collider nearest = null;
        for (int j = 0; j < (results == hits ? count : results.Length); j++)
        {
            var hit = results[j];
            if (hit.distance > distance || hit.collider.transform.IsChildOf(transform)) continue;
            nearest = hit.collider;
            distance = hit.distance;
        }
        return nearest;
    }

    public void Release()
    {
        if (Held) Held.Release(this);
        Held = Target = null;
        grip = null;
    }

    void OnDisable() => Release();
}
