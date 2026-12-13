using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

[AutoStaticsCleanup]
public sealed partial class SteeringStanceChecks
{
    public static string Result { get; private set; } = "Idle";

    readonly WaitForFixedUpdate tick = new();
    static Vector3 Stance => new(-.4375f, .075f, .44f);
    static Vector3 Inboard => new(-.32f, .12f, .40f);
    static Vector3 Window => new(-.79f, .29f, .515f);

    GameObject fixture;
    FirstPersonWalker source;
    VehicleControlAggregator vehicle;
    Rigidbody body;
    PhysicalVehicleControl wheel;
    string trial;

    [MenuItem("PenguinCar/Run steering stance checks", true)]
    static bool CanRun() => Application.isPlaying && Result != "Running";

    [MenuItem("PenguinCar/Run steering stance checks")]
    public static void Run()
    {
        if (!CanRun()) throw new InvalidOperationException("Start Play Mode before running the steering checks.");
        var original = Object.FindAnyObjectByType<VehicleControlAggregator>();
        var player = Object.FindObjectsByType<FirstPersonWalker>(FindObjectsInactive.Include)
            .FirstOrDefault(walker => !walker.GetComponent<SandboxWalker>());
        if (!original || !player) throw new InvalidOperationException("Open a cabin sandbox first.");

        var check = new SteeringStanceChecks { source = player, fixture = new GameObject("Steering stance checks") };
        check.vehicle = Object.Instantiate(original, Vector3.up * 30, Quaternion.identity, check.fixture.transform);
        check.body = check.vehicle.GetComponent<Rigidbody>();
        check.body.interpolation = RigidbodyInterpolation.None;
        check.body.isKinematic = true;
        check.vehicle.GetComponent<ArcadeCar>().enabled = false;
        if (check.vehicle.sandbox) check.vehicle.sandbox.enabled = false;
        check.vehicle.physicalMode = true;
        check.wheel = check.vehicle.GetComponentsInChildren<PhysicalVehicleControl>()
            .Single(control => control.kind == PhysicalVehicleControl.Kind.Steering);
        Result = "Running";
        original.StartCoroutine(check.Execute());
    }

    IEnumerator Execute()
    {
        using var steps = Trials().GetEnumerator();
        try
        {
            while (true)
            {
                bool more;
                try { more = steps.MoveNext(); }
                catch (Exception error)
                {
                    Result = $"FAIL {trial}. {error.Message}";
                    Debug.LogError(Result);
                    break;
                }
                if (!more) break;
                yield return tick;
            }
            if (Result == "Running")
            {
                Result = "PASS wheel stance approaches, tilted cabin, obstruction, ownership and interruption";
                Debug.Log(Result);
            }
        }
        finally { Object.Destroy(fixture); }
    }

    IEnumerable<int> Trials()
    {
        trial = "Level cabin";
        foreach (var n in Approach(Inboard, .12f)) yield return n;
        foreach (var n in Approach(new Vector3(-.21f, .12f, .57f))) yield return n;
        foreach (var n in Approach(Window)) yield return n;

        trial = "Tilted cabin";
        body.rotation = Quaternion.Euler(10, 0, -12);
        yield return 0;
        foreach (var n in Approach(new Vector3(-.635f, .12f, .515f))) yield return n;
        body.rotation = Quaternion.Euler(-10, 0, 12);
        yield return 0;
        foreach (var n in Approach(Window)) yield return n;
        foreach (var n in Approach(new Vector3(-.635f, .12f, .50f))) yield return n;
        body.rotation = Quaternion.identity;
        yield return 0;

        trial = "Unavailable approaches";
        var actor = Spawn(new Vector3(-.44f, .46f, .44f));
        Aim(actor);
        actor.Interactor.Step(true, false, 1, Time.fixedDeltaTime);
        Require(actor.Interactor.Held != wheel && actor.Interactor.Target != wheel, "Offered a grab while airborne");
        Object.Destroy(actor.gameObject);
        yield return 0;
        actor = Spawn(new Vector3(-.44f, -.28f, .65f));
        for (int n = 0; n < 8; n++) yield return n;
        Aim(actor);
        actor.Interactor.Step(true, false, 1, Time.fixedDeltaTime);
        Require(actor.Foot.y < -.15f && actor.Interactor.Held != wheel && actor.Interactor.Target != wheel,
            $"Offered a grab from below the cushion at {actor.Foot:F3} (aimed at {actor.Interactor.Target})");
        Object.Destroy(actor.gameObject);
        yield return 0;

        trial = "Obstruction";
        actor = Spawn(Inboard);
        for (int n = 0; n < 8; n++) yield return n;
        var barrier = new GameObject("Stance obstruction").AddComponent<BoxCollider>();
        barrier.transform.SetParent(body.transform, false);
        barrier.transform.localPosition = new Vector3(-.55f, .22f, .44f);
        barrier.size = new Vector3(.045f, .21f, .15f);
        Physics.SyncTransforms();
        Aim(actor);
        actor.Interactor.Step(true, false, 1, Time.fixedDeltaTime);
        Require(!actor.Interactor.Held && !actor.Interactor.Target, "Offered a grab through an obstruction");
        barrier.enabled = false;
        Grab(actor, .12f);
        for (int n = 0; n < 3; n++) yield return n;
        barrier.enabled = true;
        for (int n = 0; n < 18; n++) yield return n;
        Require(!actor.Interactor.Held && !wheel.Operator && wheel.Value == 0 &&
            Vector3.Distance(actor.Foot, Stance) > .015f, "Continued steering through a new obstruction");
        Object.Destroy(barrier.gameObject);
        Object.Destroy(actor.gameObject);
        yield return 0;

        trial = "Ownership and interruption";
        actor = Spawn(Inboard);
        var contender = Spawn(Window);
        for (int n = 0; n < 8; n++) yield return n;
        Grab(actor, .12f);
        Aim(contender);
        contender.Interactor.Step(true, false, -1, Time.fixedDeltaTime);
        Require(contender.Interactor.Target == wheel && !contender.Interactor.Held && wheel.Operator == actor.Interactor,
            "Contender took over the wheel");
        for (int n = 0; n < 3; n++) yield return n;
        actor.Interactor.Step(true, false, 0, Time.fixedDeltaTime);
        Vector3 released = actor.Foot;
        for (int n = 0; n < 15; n++) yield return n;
        Require(!actor.Interactor.Held && Vector3.Distance(actor.Foot, released) < .02f &&
            Vector3.Distance(actor.Foot, Stance) > .025f, "Continued moving after E released the wheel");
        Object.Destroy(actor.gameObject);
        yield return 0;
        Grab(contender);
        vehicle.OnVehicleReset();
        Require(!contender.Interactor.Held && !wheel.Operator && wheel.Value == 0, "Reset left the wheel engaged");
        Grab(contender);
        vehicle.physicalMode = false;
        Require(!contender.Interactor.Held && !wheel.Operator && wheel.Value == 0, "Mode switch left the wheel engaged");
    }

    IEnumerable<int> Approach(Vector3 entry, float rim = -.16f)
    {
        var actor = Spawn(entry);
        for (int n = 0; n < 8; n++) yield return n;
        Vector3 start = actor.Foot;
        Grab(actor, rim);
        Require(Vector3.Distance(start, actor.Foot) < .001f, $"Snapped from {start:F3} on the grab frame");
        for (int n = 0; n < 33; n++)
        {
            Vector3 previous = actor.Foot;
            if (n == 5) actor.Aim(actor.transform.position - body.rotation * Vector3.forward);
            actor.Interactor.Step(false, false, n < 15 ? 1 : -1, Time.fixedDeltaTime);
            yield return n;
            Require(actor.Interactor.Held == wheel, $"Lost the wheel at {actor.Foot:F3} from {start:F3}");
            Require(Vector3.Distance(previous, actor.Foot) < .05f, $"Discontinuous step from {previous:F3}");
        }
        Require(Vector3.Distance(actor.Foot, Stance) < .006f && wheel.Value < 0,
            $"From {start:F3}, finished at {actor.Foot:F3} with steering {wheel.Value:F2}");
        actor.Interactor.Release();
        Object.Destroy(actor.gameObject);
        yield return 0;
    }

    SandboxWalker Spawn(Vector3 foot)
    {
        var actor = SandboxWalker.Spawn(source, body, foot);
        actor.transform.SetParent(fixture.transform, true);
        return actor;
    }

    void Aim(SandboxWalker actor, float rim = -.16f) =>
        actor.Aim(wheel.transform.TransformPoint(new Vector3(rim, 0, 0)));

    void Grab(SandboxWalker actor, float rim = -.16f)
    {
        Aim(actor, rim);
        actor.Interactor.Step(false, false, 0, Time.fixedDeltaTime);
        Require(actor.Interactor.Target == wheel, $"No grab prompt from {actor.Foot:F3}");
        actor.Interactor.Step(true, false, 1, Time.fixedDeltaTime);
        Require(actor.Interactor.Held == wheel && wheel.Value > 0, $"Could not steer from {actor.Foot:F3}");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
