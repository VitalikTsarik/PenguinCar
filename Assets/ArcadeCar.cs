using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ArcadeCar : MonoBehaviour
{
    public MonoBehaviour driver;
    public WheelCollider[] front, rear;
    public float torque = 650, brake = 2200, handbrake = 4000, steerAngle = 30;
    public float forwardLimit = 32, reverseLimit = 10;
    public Vector3 centerOfMass = new(0, -.16f, 0);
    Rigidbody body;
    IDriver input;
    Pose spawn;
    readonly List<(WheelCollider wheel, Transform sidewall)> tireSidewalls = new();

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = centerOfMass;
        spawn = new Pose(body.position, body.rotation);
        input = driver as IDriver;
        if (input == null) enabled = false;
        AddTireSidewalls(front);
        AddTireSidewalls(rear);
    }

    void Update()
    {
        if (driver && driver.isActiveAndEnabled && input.ResetPressed) ResetVehicle();
    }

    public void ResetVehicle()
    {
        if (driver) input?.OnVehicleReset();
        body.position = spawn.position;
        body.rotation = spawn.rotation;
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        if (TryGetComponent(out MovingReferenceFrame frame)) frame.ResetMotion();
        foreach (var wheel in GetComponentsInChildren<WheelCollider>())
        {
            wheel.motorTorque = wheel.brakeTorque = wheel.steerAngle = 0;
            wheel.rotationSpeed = 0;
        }
    }

    void FixedUpdate()
    {
        if (driver && driver.isActiveAndEnabled)
            Drive(input.Accelerator, input.Reverse, input.Brake, input.Steering, input.Handbrake);
        else
            Drive(0, 0, 0, 0, false);
        PositionTireSidewalls();
    }

    void AddTireSidewalls(WheelCollider[] wheels)
    {
        foreach (var wheel in wheels)
        {
            var existing = wheel.transform.Find("Tire sidewall");
            if (existing)
            {
                tireSidewalls.Add((wheel, existing));
                continue;
            }

            Transform tire = wheel.transform.GetChild(0);
            if (!tire.TryGetComponent(out MeshFilter mesh) || !mesh.sharedMesh) continue;

            var sidewall = new GameObject("Tire sidewall") { layer = wheel.gameObject.layer };
            sidewall.transform.SetParent(wheel.transform, false);
            sidewall.transform.localPosition = tire.localPosition;
            // The tire mesh is a cylinder whose local Y axis becomes the axle.
            float width = mesh.sharedMesh.bounds.size.y * Mathf.Abs(tire.localScale.y);
            float radius = wheel.radius;
            sidewall.AddComponent<BoxCollider>().size = new Vector3(width, 1.26f * radius, 1.54f * radius);
            // Follow the tread contour near the ground while leaving its road contact to the suspension.
            var lowerTread = sidewall.AddComponent<BoxCollider>();
            lowerTread.center = Vector3.down * (.685f * radius);
            lowerTread.size = new Vector3(width, .27f * radius, 1.14f * radius);
            tireSidewalls.Add((wheel, sidewall.transform));
        }
    }

    void PositionTireSidewalls()
    {
        foreach (var (wheel, sidewall) in tireSidewalls)
        {
            wheel.GetWorldPose(out var center, out _);
            Vector3 local = wheel.center;
            local.y = wheel.transform.InverseTransformPoint(center).y;
            sidewall.SetLocalPositionAndRotation(local, Quaternion.AngleAxis(wheel.steerAngle, Vector3.up));
        }
    }

    public void Drive(float accelerator, float reverse, float serviceBrake, float steering, bool parking)
    {
        float speed = Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward);
        float pedal = Mathf.Clamp01(accelerator) - Mathf.Clamp01(reverse);
        // Opposite drive input brakes first. The independent brake can hold at rest.
        float braking = speed * pedal < -.5f ? 1 : Mathf.Clamp01(serviceBrake);
        bool limited = pedal > 0 ? speed >= forwardLimit : speed <= -reverseLimit;
        float power = braking > 0 || limited || parking ? 0 : pedal * torque;
        foreach (var wheel in front)
        {
            wheel.steerAngle = Mathf.Clamp(steering, -1, 1) * steerAngle;
            wheel.brakeTorque = braking * brake;
        }
        foreach (var wheel in rear)
        {
            wheel.motorTorque = power;
            wheel.brakeTorque = parking ? handbrake : braking * brake;
        }
    }

    void LateUpdate()
    {
        Sync(front);
        Sync(rear);
    }

    static void Sync(WheelCollider[] wheels)
    {
        foreach (var wheel in wheels)
        {
            wheel.GetWorldPose(out var position, out var rotation);
            wheel.transform.GetChild(0).SetPositionAndRotation(position, rotation * Quaternion.Euler(0,0,90));
        }
    }
}
