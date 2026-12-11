using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody))]
public sealed class InteriorSandboxDriver : MonoBehaviour, IDriver
{
    public enum Stop { None, Brake, Handbrake }

    [Serializable]
    public struct Waypoint
    {
        public Transform marker;
        public Stop stop;
    }

    public bool automatic = true;
    public Waypoint[] route = Array.Empty<Waypoint>();
    [Min(1)] public float cruiseSpeed = 7;
    [Min(1)] public float turnSpeed = 4;
    [Min(.5f)] public float arrivalRadius = 3;
    [Min(.1f)] public float stopSeconds = 2;
    [Min(0)] public float startDelay = 2;

    Rigidbody body;
    int waypoint;
    float wait;
    bool stopping;

    public float Accelerator { get; private set; }
    public float Reverse { get; private set; }
    public float Brake { get; private set; }
    public float Steering { get; private set; }
    public bool Handbrake { get; private set; }
    public bool ResetPressed => Keyboard.current?.rKey.wasPressedThisFrame == true;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        OnVehicleReset();
    }

    void Update()
    {
        if (Keyboard.current?.f6Key.wasPressedThisFrame == true) automatic = !automatic;
    }

    static int Held(Key key) => Keyboard.current?[key].isPressed == true ? 1 : 0;

    void FixedUpdate()
    {
        Accelerator = Reverse = Brake = Steering = 0;
        Handbrake = false;
        if (!automatic)
        {
            Accelerator = Held(Key.UpArrow);
            Reverse = Held(Key.DownArrow);
            Steering = Held(Key.RightArrow) - Held(Key.LeftArrow);
            Handbrake = Held(Key.RightShift) != 0;
            return;
        }

        if (wait > 0 || route.Length == 0)
        {
            wait -= Time.fixedDeltaTime;
            Handbrake = true;
            return;
        }

        Vector3 forward = body.rotation * Vector3.forward;
        float speed = Vector3.Dot(body.linearVelocity, forward);
        Waypoint target = route[waypoint];
        if (!target.marker)
        {
            Advance();
            return;
        }

        Vector3 toTarget = Vector3.ProjectOnPlane(target.marker.position - body.position, Vector3.up);
        if (!stopping && toTarget.sqrMagnitude < arrivalRadius * arrivalRadius)
        {
            if (target.stop == Stop.None)
            {
                Advance();
                return;
            }
            stopping = true;
        }

        if (stopping)
        {
            if (target.stop == Stop.Brake && speed > .6f)
                Brake = 1;
            else
                Handbrake = true;

            if (body.linearVelocity.sqrMagnitude < .35f * .35f)
            {
                wait = stopSeconds;
                Advance();
            }
            return;
        }

        float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(forward, Vector3.up), toTarget, Vector3.up);
        Steering = Mathf.Clamp(angle / 35f, -1, 1);
        float targetSpeed = Mathf.Lerp(cruiseSpeed, turnSpeed, Mathf.Abs(Steering));
        if (speed > targetSpeed + 1)
            Brake = 1;
        else
            Accelerator = Mathf.Clamp01((targetSpeed - speed) * .55f);
    }

    void Advance()
    {
        waypoint = (waypoint + 1) % route.Length;
        stopping = false;
    }

    public void OnVehicleReset()
    {
        Accelerator = Reverse = Brake = Steering = 0;
        Handbrake = false;
        waypoint = 0;
        stopping = false;
        wait = startDelay;
    }
}
