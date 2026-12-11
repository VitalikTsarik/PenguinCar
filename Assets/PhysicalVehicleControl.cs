using UnityEngine;

[DisallowMultipleComponent]
public sealed class PhysicalVehicleControl : Interactable
{
    public enum Kind { Steering, Accelerator, Brake, Handbrake }
    public Kind kind;
    [Min(.01f)] public float steeringRate = 2.5f;
    [Min(0)] public float steeringDegrees = 120, pedalDegrees = 15, handbrakeDegrees = 35;
    public float Value { get; private set; }
    public override string Label => kind switch
    {
        Kind.Steering => "Steering wheel",
        Kind.Accelerator => "Accelerator",
        Kind.Brake => "Brake",
        _ => "Handbrake"
    };

    VehicleControlAggregator vehicle;
    Quaternion rest;

    public override bool Available => base.Available && vehicle && vehicle.isActiveAndEnabled &&
        vehicle.physicalMode && !vehicle.ResetPressed;

    // The tilted wheel can only be gripped from the driver's side of its plane.
    public override bool CanReachFrom(Vector3 eye) => Available &&
        (kind != Kind.Steering || Vector3.Dot(eye - transform.position, transform.forward) < 0);

    void Awake()
    {
        vehicle = GetComponentInParent<VehicleControlAggregator>();
        rest = transform.localRotation;
    }

    internal override void Operate(float axis, float dt)
    {
        if (kind == Kind.Steering)
            Value = Mathf.MoveTowards(Value, axis, steeringRate * dt);
        else
            Value = 1;
        ShowValue(Value);
    }

    internal void ShowValue(float value)
    {
        float degrees = kind == Kind.Steering ? steeringDegrees :
            kind == Kind.Handbrake ? handbrakeDegrees : pedalDegrees;
        Vector3 axis = kind == Kind.Steering ? Vector3.forward : Vector3.right;
        transform.localRotation = rest * Quaternion.AngleAxis(-value * degrees, axis);
    }

    protected override void OnReleased()
    {
        Value = 0;
        transform.localRotation = rest;
    }
}
