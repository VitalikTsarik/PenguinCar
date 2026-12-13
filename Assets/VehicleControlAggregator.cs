using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Resolve cabin controls once, then let ArcadeCar sample them on each physics tick.
[DefaultExecutionOrder(-90)]
public sealed class VehicleControlAggregator : MonoBehaviour, IDriver
{
    public InteriorSandboxDriver sandbox;
    [SerializeField, FormerlySerializedAs("physicalMode")] bool usePhysicalControls;
    bool previousMode;

    public bool physicalMode
    {
        get => usePhysicalControls;
        set
        {
            usePhysicalControls = value;
            CheckMode();
        }
    }

    PhysicalVehicleControl steering, accelerator, brake, handbrake, gearSelector;

    bool SandboxActive => isActiveAndEnabled && !physicalMode && sandbox && sandbox.isActiveAndEnabled;
    public float Steering => SandboxActive ? sandbox.Steering : Read(steering);
    public bool ReverseGear => gearSelector && gearSelector.Value > .5f;
    public float Accelerator => SandboxActive ? sandbox.Accelerator : ReverseGear ? 0 : Read(accelerator);
    public float Brake => SandboxActive ? sandbox.Brake : Read(brake);
    public float Reverse => SandboxActive ? sandbox.Reverse : ReverseGear ? Read(accelerator) : 0;
    public bool Handbrake => SandboxActive ? sandbox.Handbrake : Read(handbrake) > .5f;
    public bool ResetPressed => sandbox && sandbox.isActiveAndEnabled && sandbox.ResetPressed;

    internal PhysicalVehicleControl PedalAt(Vector3 cabinFoot)
    {
        if (brake && brake.AcceptsFoot(cabinFoot)) return brake;
        return accelerator && accelerator.AcceptsFoot(cabinFoot) ? accelerator : null;
    }

    void Awake()
    {
        if (!sandbox) sandbox = GetComponent<InteriorSandboxDriver>();
        if (!sandbox) physicalMode = true;
        previousMode = physicalMode;
        foreach (var control in GetComponentsInChildren<PhysicalVehicleControl>(true))
        {
            switch (control.kind)
            {
                case PhysicalVehicleControl.Kind.Steering: steering = control; break;
                case PhysicalVehicleControl.Kind.Accelerator: accelerator = control; break;
                case PhysicalVehicleControl.Kind.Brake: brake = control; break;
                case PhysicalVehicleControl.Kind.Handbrake: handbrake = control; break;
                case PhysicalVehicleControl.Kind.GearSelector: gearSelector = control; break;
            }
        }
    }

    void Update()
    {
        if (sandbox && sandbox.isActiveAndEnabled && Keyboard.current?.f7Key.wasPressedThisFrame == true)
            physicalMode = !physicalMode;
        CheckMode();
    }

    // Inspector changes bypass the property setter.
    void FixedUpdate() => CheckMode();

    void CheckMode()
    {
        if (previousMode == physicalMode) return;
        previousMode = physicalMode;
        ReleaseControls();
    }

    void OnDisable() => ReleaseControls();

    public void OnVehicleReset()
    {
        ReleaseControls();
        if (gearSelector) gearSelector.SetReverseGear(false);
        if (sandbox) sandbox.OnVehicleReset();
    }

    public void ReleaseControls()
    {
        Release(steering);
        Release(accelerator);
        Release(brake);
        Release(handbrake);
    }

    static void Release(PhysicalVehicleControl control)
    {
        if (control && control.Operator) control.Operator.Release();
    }

    static float Read(PhysicalVehicleControl control) =>
        control && control.Available && control.Operator && control.Operator.isActiveAndEnabled ? control.Value : 0;
}
