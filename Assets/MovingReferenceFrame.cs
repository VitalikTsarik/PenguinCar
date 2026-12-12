using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

[AutoStaticsCleanup]
[DefaultExecutionOrder(-200)]
[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
public sealed partial class MovingReferenceFrame : MonoBehaviour
{
    internal static IReadOnlyList<MovingReferenceFrame> Active => active;
    static readonly List<MovingReferenceFrame> active = new();

    Rigidbody body;

    void Awake() => body = GetComponent<Rigidbody>();

    void OnEnable()
    {
        StepStart = SimulationPose;
        active.Add(this);
    }

    void OnDisable() => active.Remove(this);

    void FixedUpdate() => StepStart = SimulationPose;

    internal Pose StepStart { get; private set; }
    internal uint ResetVersion { get; private set; }

    internal void ResetMotion()
    {
        StepStart = SimulationPose;
        ResetVersion++;
    }

    public Pose SimulationPose => new(body.position, body.rotation);
    public Pose RenderPose => new(transform.position, transform.rotation);
    public Vector3 PointVelocity(Vector3 worldPoint) => body.GetPointVelocity(worldPoint);

    internal void BlockMotion(Vector3 contact, Vector3 normal, float blockedDistance)
    {
        if (body.isKinematic) return;

        body.position -= normal * blockedDistance;
        transform.SetPositionAndRotation(body.position, body.rotation);
        float closingSpeed = Vector3.Dot(body.GetPointVelocity(contact), normal);
        if (closingSpeed <= 0) return;

        // Cancel closing speed at the contact while retaining tangential motion.
        Vector3 lever = Vector3.Cross(contact - body.worldCenterOfMass, normal);
        Quaternion axes = body.rotation * body.inertiaTensorRotation;
        Vector3 localLever = Quaternion.Inverse(axes) * lever;
        Vector3 inertia = body.inertiaTensor;
        Vector3 angularResponse = axes * new Vector3(
            inertia.x > 0 ? localLever.x / inertia.x : 0,
            inertia.y > 0 ? localLever.y / inertia.y : 0,
            inertia.z > 0 ? localLever.z / inertia.z : 0);
        float inverseMass = 1f / body.mass;
        float impulse = closingSpeed / (inverseMass + Vector3.Dot(lever, angularResponse));
        body.linearVelocity -= normal * (inverseMass * impulse);
        body.angularVelocity -= angularResponse * impulse;
    }

    public static Vector3 ToLocal(Pose pose, Vector3 worldPoint) =>
        Quaternion.Inverse(pose.rotation) * (worldPoint - pose.position);

    public static Vector3 ToWorld(Pose pose, Vector3 localPoint) =>
        pose.position + pose.rotation * localPoint;

    public static float Heading(Pose pose)
    {
        Vector3 forward = pose.rotation * Vector3.forward;
        return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
    }

    public static MovingReferenceFrame On(Collider collider)
    {
        Rigidbody support = collider.attachedRigidbody;
        return support != null && support.TryGetComponent(out MovingReferenceFrame frame) &&
            frame.isActiveAndEnabled ? frame : null;
    }
}
