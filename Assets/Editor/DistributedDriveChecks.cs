using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Kind = PhysicalVehicleControl.Kind;

// Run in a fresh Play session. All passengers and obstacles live only for that session.
public sealed class DistributedDriveChecks
{
    public static string Result { get; private set; } = "Idle";
    readonly Dictionary<Kind, PhysicalVehicleControl> controls = new();
    readonly WaitForFixedUpdate tick = new();
    readonly List<SandboxWalker> crew = new();
    ArcadeCar car;
    Rigidbody body;
    VehicleControlAggregator driver;
    FirstPersonWalker source;
    string phase;
    string evidence;

    [MenuItem("PenguinCar/Run distributed drive", true)]
    static bool CanRun() => Application.isPlaying && !Result.StartsWith("Running");

    [MenuItem("PenguinCar/Run distributed drive")]
    public static void Run()
    {
        if (!CanRun()) throw new InvalidOperationException("Enter Play Mode first.");
        var test = new DistributedDriveChecks();
        test.driver = Object.FindAnyObjectByType<VehicleControlAggregator>();
        test.source = Object.FindAnyObjectByType<FirstPersonWalker>();
        if (!test.driver || !test.source || test.source.GetComponent<SandboxWalker>())
            throw new InvalidOperationException("Start a fresh VehicleInteriorSandbox Play session.");
        test.car = test.driver.GetComponent<ArcadeCar>();
        test.body = test.driver.GetComponent<Rigidbody>();
        test.car.StartCoroutine(test.Execute());
    }

    IEnumerator Execute()
    {
        using var run = Scenario().GetEnumerator();
        while (true)
        {
            bool more;
            try { more = run.MoveNext(); }
            catch (Exception error)
            {
                Result = $"FAIL {phase} {error.Message} {Positions()} {evidence}";
                Debug.LogError(Result);
                break;
            }
            if (!more)
            {
                Result = "PASS " + evidence;
                Debug.Log(Result);
                break;
            }
            if (Time.frameCount % 10 == 0) Result = $"Running {phase} {evidence}";
            yield return tick;
        }
        foreach (var actor in crew) if (actor) actor.Interactor.Release();
    }

    string Positions() => string.Join(" ", crew.ConvertAll(actor => actor.Foot.ToString("F2")));

    static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }

    SandboxWalker Passenger(float x, float z, bool view = false)
    {
        var actor = SandboxWalker.Spawn(source, body, new Vector3(x, -.30f, z), view);
        crew.Add(actor);
        return actor;
    }

    IEnumerable<int> Walk(SandboxWalker actor, float x, float z, bool jump = false, float tolerance = .023f)
    {
        for (int j = 0; j < 100; j++)
        {
            var foot = actor.Foot;
            var delta = new Vector2(x - foot.x, z - foot.z);
            if (delta.magnitude < tolerance) break;
            actor.Move(Vector2.ClampMagnitude(delta * 16, 1), jump && j == 0);
            actor.Interactor.Step(false, false, 0, Time.fixedDeltaTime);
            yield return j;
        }
        actor.Move(Vector2.zero);
        actor.Interactor.Step(false, false, 0, Time.fixedDeltaTime);
        Check(Vector2.Distance(new Vector2(actor.Foot.x,actor.Foot.z),new Vector2(x,z)) < .05f,
            $"Cannot reach ({x}, {z})");
    }

    void Use(SandboxWalker actor, Kind kind, float axis = 0, bool grab = false)
    {
        var control = controls[kind];
        if (grab) actor.Aim(control.GetComponent<BoxCollider>().bounds.center);
        actor.Interactor.Step(grab, kind == Kind.Handbrake, axis, Time.fixedDeltaTime);
        Check(actor.Interactor.Held == control && control.Operator == actor.Interactor, $"Lost {kind}");
    }

    IEnumerable<int> Scenario()
    {
        phase = "Setup";
        Result = "Running setup";
        source.gameObject.SetActive(false);
        driver.physicalMode = true;
        car.ResetVehicle();
        body.position = new Vector3(15, .5f, -15);
        foreach (var control in car.GetComponentsInChildren<PhysicalVehicleControl>())
            controls.Add(control.kind, control);
        for (int j = 0; j < 30; j++) yield return j;
        var wheel = Passenger(0, .22f, true);
        var gas = Passenger(0, .72f);
        for (int j = 0; j < 12; j++) yield return j;
        phase = "Reach wheel and accelerator";
        foreach (var n in Walk(wheel, -.44f, .22f, true)) yield return n;
        foreach (var n in Walk(gas, -.23f, .75f)) yield return n;
        for (int j = 0; j < 25; j++) yield return j;
        foreach (var n in Walk(wheel, -.37f, .38f)) yield return n;
        Check(wheel.Foot.y > .05f, "Seat jump failed");
        phase = "Drive";
        float yaw = body.rotation.eulerAngles.y;
        Vector3 steeringFoot = new(-.4375f, .075f, .44f);
        Vector3 entryFoot = wheel.Foot;
        float stanceError = Vector3.Distance(entryFoot, steeringFoot);
        for (int j = 0; j < Mathf.CeilToInt(4 / Time.fixedDeltaTime); j++)
        {
            Use(wheel, Kind.Steering, .18f, j == 0);
            if (j == 0)
            {
                Check(stanceError > .05f && Vector3.Distance(entryFoot, wheel.Foot) < .001f,
                    "Grabbing the wheel should start away from the stance without snapping to it");
                Check(driver.Steering > 0, "Steering did not respond during the transition");
            }
            Use(gas, Kind.Accelerator);
            wheel.Move(Vector2.right, jump: true);
            bool belowLimit = Vector3.Dot(body.linearVelocity, body.rotation * Vector3.forward) < car.forwardLimit;
            yield return j;
            Check(belowLimit ? car.rear[0].motorTorque > 0 : car.rear[0].motorTorque == 0,
                "Incorrect drive torque at speed limit");
            float error = Vector3.Distance(steeringFoot, wheel.Foot);
            Check(error <= stanceError + .002f && stanceError - error < .045f,
                "Wheel operator did not ease toward the stance");
            if ((j + 1) * Time.fixedDeltaTime >= .30f)
                Check(error < .01f, "Wheel operator did not stay at the driving stance");
            stanceError = error;
        }
        wheel.Move(Vector2.zero);
        float turn = Mathf.Abs(Mathf.DeltaAngle(yaw, body.rotation.eulerAngles.y));
        evidence += $"4s speed={body.linearVelocity.magnitude:F2} turn={turn:F1} ";
        Check(turn > 5 && body.linearVelocity.magnitude > 1, "No moving turn");
        foreach (var n in Walk(gas, -.23f, .65f))
        {
            Use(wheel, Kind.Steering, -.2f);
            yield return n;
        }
        for (int j = 0; j < 5; j++)
        {
            Use(wheel, Kind.Steering, -.2f);
            yield return j;
        }
        Check(!gas.Interactor.Held && driver.Accelerator == 0 && car.rear[0].motorTorque == 0 &&
              car.front[0].steerAngle < 0, "Stepping away did not release gas or interrupted steering");
        wheel.Interactor.Step(true, false, 0, Time.fixedDeltaTime);
        Check(!wheel.Interactor.Held && driver.Steering == 0, "Second wheel press did not release and center it");
        phase = "Stop and exchange positions";
        foreach (var n in Walk(gas, -.36f, .75f, tolerance: .004f)) yield return n;
        Use(gas, Kind.Accelerator);
        foreach (var n in Walk(gas, -.39f, .75f, tolerance: .004f)) yield return n;
        Check(driver.Accelerator == 0 && driver.Brake == 1, "Side step across the middle did not switch to brake");
        foreach (var n in Walk(gas, -.55f, .75f)) yield return n;
        for (int j = 0; j < 150; j++)
        {
            Use(gas, Kind.Brake);
            yield return j;
            if (body.linearVelocity.magnitude < .05f) break;
        }
        Check(body.linearVelocity.magnitude < .1f, "Cannot stop");
        gas.Interactor.Release();
        foreach (var n in Walk(wheel, -.23f, .43f)) yield return n;
        foreach (var n in Walk(wheel, -.23f, .75f)) yield return n;
        for (int j = 0; j < 20; j++) yield return j;
        foreach (var n in Walk(gas, -.55f, .30f, true)) yield return n;
        for (int j = 0; j < 30; j++) yield return j;
        foreach (var n in Walk(gas, -.48f, .43f)) yield return n;
        (wheel, gas) = (gas, wheel);
        var brake = Passenger(-.55f, .75f);
        var lever = Passenger(.04f, .17f);
        for (int j = 0; j < 12; j++) yield return j;
        int cameras = 0, listeners = 0;
        foreach (var actor in crew)
        {
            if (actor.GetComponentInChildren<Camera>().isActiveAndEnabled) cameras++;
            if (actor.GetComponentInChildren<AudioListener>().isActiveAndEnabled) listeners++;
            Check(!actor.GetComponent<KeyboardWalker>() && !actor.GetComponent<KeyboardInteractor>(),
                "Scripted operator retained keyboard input");
        }
        Check(cameras == 1 && listeners == 1, "Duplicate or missing local presentation");
        Use(wheel, Kind.Steering, 0, true);
        Use(gas, Kind.Accelerator);
        evidence += "swapped ";
        for (int j = 0; j < 55; j++)
        {
            Use(wheel, Kind.Steering);
            Use(gas, Kind.Accelerator);
            yield return j;
        }
        phase = "Four operators";
        for (int j = 0; j < 125; j++)
        {
            Use(wheel, Kind.Steering);
            Use(gas, Kind.Accelerator);
            Use(brake, Kind.Brake);
            if (j >= 100) Use(lever, Kind.Handbrake, 0, j == 100);
            yield return j;
            Check(car.rear[0].motorTorque == 0 && car.front[0].brakeTorque > 0 &&
                  car.rear[0].brakeTorque == (j >= 100 ? car.handbrake : car.brake) &&
                  driver.Reverse == 0, "Brake priority");
            Check(Vector3.Distance(steeringFoot, wheel.Foot) < .01f, "Wheel operator moved while braking");
            if (j == 99) Check(body.linearVelocity.magnitude < .1f, "Service brake did not stop the car");
        }
        Check(body.linearVelocity.magnitude < .1f, "Still moving");
        evidence += "four stopped ";
        foreach (var n in Walk(brake, -.55f, .65f))
        {
            Use(lever, Kind.Handbrake);
            yield return n;
        }
        yield return 0;
        Check(car.front[0].brakeTorque == 0 && car.rear[0].brakeTorque > 0 &&
              car.rear[0].motorTorque == 0, "Handbrake alone");
        foreach (var actor in crew) actor.Interactor.Release();
        phase = "Aisle and doorway";
        foreach (var n in Walk(lever, 0, -.40f)) yield return n;
        foreach (var n in Walk(lever, 1.32f, -.40f)) yield return n;
        for (int j = 0; j < 20; j++) yield return j;
        Check(lever.Foot.y < -.40f, "Exit failed");
        foreach (var n in Walk(lever, 0, -.40f, true)) yield return n;
        for (int j = 0; j < 15; j++) yield return j;
        Check(Mathf.Abs(lever.Foot.y + .31f) < .05f, "Boarding failed");
        evidence += "exit and boarding";
        phase = "Ramp";
        car.ResetVehicle();
        body.position = new Vector3(0, .5f, -12);
        for (int j = 0; j < 25; j++) yield return j;
        float peak = 0;
        for (int j = 0; j < 800 && body.position.z < 17; j++)
        {
            Use(gas, Kind.Accelerator);
            yield return j;
            peak = Mathf.Max(peak, body.position.y);
        }
        gas.Interactor.Release();
        Check(peak > .7f && body.position.z >= 17, $"Ramp missed {body.position}");
        evidence += $" ramp={peak:F2}";
        phase = "Low-speed collision";
        car.ResetVehicle();
        body.position = new Vector3(15, .5f, -15);
        var wall = new GameObject("Test barrier").AddComponent<BoxCollider>();
        wall.size = new Vector3(5, 2, .4f);
        wall.transform.position = new Vector3(15, 1, -11.2f);
        for (int j = 0; j < 25; j++) yield return j;
        // Measure the impact from the settled approach after the ramp reset.
        var feet = crew.ConvertAll(actor => actor.Foot);
        float approach = 0;
        for (int j = 0; j < 120; j++)
        {
            Use(gas, Kind.Accelerator);
            yield return j;
            approach = Mathf.Max(approach, body.linearVelocity.magnitude);
            if (approach > 1 && body.linearVelocity.magnitude < .4f) break;
        }
        gas.Interactor.Release();
        Check(body.position.z > -13.9f && body.position.z < -13.4f &&
              body.linearVelocity.magnitude < .4f, $"Barrier missed {body.position}");
        Object.Destroy(wall.gameObject);
        for (int j = 0; j < crew.Count; j++)
            Check(Vector3.Distance(crew[j].Foot, feet[j]) < .08f,
                $"Passenger moved from {feet[j]:F2} to {crew[j].Foot:F2} during the impact trial");
        evidence += $" impact={approach:F2} m/s";
    }
}


