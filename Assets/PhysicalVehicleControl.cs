using UnityEngine;

[DisallowMultipleComponent]
public sealed class PhysicalVehicleControl : Interactable
{
    public enum Kind { Steering, Accelerator, Brake, Handbrake, GearSelector }
    public Kind kind;
    public bool IsPedal => kind is Kind.Accelerator or Kind.Brake;
    [Min(.01f)] public float steeringRate = 2.5f;
    // From the wheel pivot to the driver cushion, along the cabin axes.
    [SerializeField] Vector3 steeringStanceOffset = new(0, -.325f, -.30f);
    [Min(0)] public float steeringDegrees = 120, pedalDegrees = 15, handbrakeDegrees = 35;
    public float Value { get; private set; }
    public override string Label => kind switch
    {
        Kind.Steering => "Steering wheel",
        Kind.Accelerator => "Accelerator",
        Kind.Brake => "Brake",
        Kind.Handbrake => "Handbrake",
        _ => "Gear selector"
    };

    VehicleControlAggregator vehicle;
    Quaternion rest;
    Bounds pedalStance;

    public override bool Available => base.Available && vehicle && vehicle.isActiveAndEnabled &&
        vehicle.physicalMode && !vehicle.ResetPressed;

    // The tilted wheel can only be gripped from the driver's side of its plane.
    public override bool CanReachFrom(Vector3 eye) => Available &&
        (kind != Kind.Steering || Vector3.Dot(eye - transform.position, transform.forward) < 0);

    void Awake()
    {
        vehicle = GetComponentInParent<VehicleControlAggregator>();
        rest = transform.localRotation;
        if (IsPedal && vehicle && TryGetComponent(out BoxCollider pad))
        {
            // Put the stance on the floor behind the resting pedal face. It stays
            // in cabin coordinates while the visual pivot and its trigger rotate.
            Vector3 face = vehicle.transform.InverseTransformPoint(transform.TransformPoint(pad.center));
            // Adjacent stances must meet so stepping between the pedals does not drop both.
            pedalStance = new Bounds(face + new Vector3(0, -.12f, -.085f),
                new Vector3(pad.size.x + .20f, .20f, .21f));
        }
    }

    internal Vector3 SteeringFoot =>
        vehicle.transform.InverseTransformPoint(transform.position) + steeringStanceOffset;

    internal bool AcceptsFoot(Vector3 cabinFoot) => Available &&
        pedalStance.size.x > 0 && pedalStance.Contains(cabinFoot);

    internal override void Operate(float axis, float dt)
    {
        if (kind == Kind.GearSelector)
        {
            SetReverseGear(Value == 0);
            return;
        }
        if (kind == Kind.Steering)
            Value = Mathf.MoveTowards(Value, axis, steeringRate * dt);
        else
            Value = 1;
        ShowValue(Value);
    }

    internal void SetReverseGear(bool reverse)
    {
        Value = reverse ? 1 : 0;
        ShowValue(Value);
    }

    internal void ShowValue(float value)
    {
        float degrees = kind switch
        {
            Kind.Steering => -steeringDegrees,
            Kind.Handbrake => -handbrakeDegrees,
            Kind.GearSelector => 28,
            _ => -pedalDegrees
        };
        Vector3 axis = kind == Kind.Steering ? Vector3.forward : Vector3.right;
        transform.localRotation = rest * Quaternion.AngleAxis(value * degrees, axis);
    }

    protected override void OnReleased()
    {
        if (kind == Kind.GearSelector) return;
        Value = 0;
        transform.localRotation = rest;
    }
}
