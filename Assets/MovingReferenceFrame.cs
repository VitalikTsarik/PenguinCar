using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
public sealed class MovingReferenceFrame : MonoBehaviour
{
    Rigidbody body;

    void Awake() => body = GetComponent<Rigidbody>();

    public Pose SimulationPose => new(body.position, body.rotation);
    public Pose RenderPose => new(transform.position, transform.rotation);
    public Vector3 PointVelocity(Vector3 worldPoint) => body.GetPointVelocity(worldPoint);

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
