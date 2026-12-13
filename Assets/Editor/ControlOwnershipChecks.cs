using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Kind = PhysicalVehicleControl.Kind;

// Run synchronously in VehicleInteriorSandbox Play Mode. Clone the cabin so reset
// and obstruction trials leave the live route, occupants and wheel forces intact.
public static class ControlOwnershipChecks
{
    [MenuItem("PenguinCar/Run control ownership checks", true)]
    static bool CanRun() => Application.isPlaying;

    [MenuItem("PenguinCar/Run control ownership checks")]
    static void RunFromMenu() => Debug.Log(Run());

    public static string Run()
    {
        Require(Application.isPlaying, "Enter Play Mode first.");
        var source = Object.FindAnyObjectByType<VehicleControlAggregator>();
        var player = Object.FindAnyObjectByType<PlayerInteractor>();
        Require(source && player, "Open VehicleInteriorSandbox with its player and cabin.");

        var fixture = new GameObject("Temporary ownership checks");
        try
        {
            var vehicle = Object.Instantiate(source, Vector3.up * 30, Quaternion.identity, fixture.transform);
            vehicle.GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.None;
            vehicle.physicalMode = true;
            if (vehicle.sandbox) vehicle.sandbox.enabled = false;
            var car = vehicle.GetComponent<ArcadeCar>();
            var controls = vehicle.GetComponentsInChildren<PhysicalVehicleControl>();
            var accelerator = controls.Single(c => c.kind == Kind.Accelerator);
            var brake = controls.Single(c => c.kind == Kind.Brake);
            var wheel = controls.Single(c => c.kind == Kind.Steering);
            var lever = controls.Single(c => c.kind == Kind.Handbrake);
            var a = MakeOperator(fixture.transform, player.reach);
            var b = MakeOperator(fixture.transform, player.reach);
            var blocker = new GameObject("Temporary obstruction").AddComponent<BoxCollider>();
            blocker.transform.SetParent(fixture.transform);
            blocker.size = new Vector3(.02f, .30f, .50f);
            blocker.enabled = false;
            Physics.SyncTransforms();

            Vector3 footwell = vehicle.transform.TransformPoint(-.39f, .055f, .815f);
            Vector3 seat = vehicle.transform.TransformPoint(-.4375f, .455f, .445f);
            Vector3 leverStation = vehicle.transform.TransformPoint(.04f, .055f, .17f);

            Grab(a, seat, wheel);
            Require(a.Held == wheel, "Cannot reach the wheel from the driver's seat.");
            a.Release();
            Grab(a, seat, lever);
            Require(a.Held == lever && vehicle.Handbrake, "Cannot apply the handbrake from the driver's seat.");
            a.Release();
            foreach (var pedal in new[] { accelerator, brake })
            {
                Grab(a, footwell, pedal);
                Require(a.Target == pedal && !a.Held && pedal.Value == 0,
                    $"A button press operated {pedal.Label} from the footwell.");
                Grab(a, seat, pedal);
                Require(!a.Held && Distance(seat, pedal) > a.reach, $"{pedal.Label} reachable from seat.");
            }
            void Trial(string name, Action release)
            {
                Grab(a, leverStation, lever);
                Require(a.Held == lever && vehicle.Handbrake, name + " initial grab failed.");
                Grab(b, leverStation, lever);
                Require(b.Target == lever && !b.Held && lever.Operator == a,
                    name + " contender did not hit the occupied control or took ownership.");
                release();
                Require(!a.Held && !lever.Operator && !vehicle.Handbrake,
                    name + " left the handbrake occupied or applied.");
                a.enabled = true;
                blocker.enabled = false;
                Grab(b, leverStation, lever);
                Require(b.Held == lever && lever.Operator == b && vehicle.Handbrake,
                    name + " blocked takeover.");
                b.Release();
            }

            Trial("Release", () => a.Step(false, false, 0, Time.fixedDeltaTime));
            Trial("Distance", () =>
            {
                a.eyes.position = vehicle.transform.TransformPoint(0, .055f, -.55f);
                a.Step(false, true, 0, Time.fixedDeltaTime);
            });
            Trial("Obstruction", () =>
            {
                blocker.transform.position = Vector3.Lerp(leverStation, lever.transform.position, .5f);
                blocker.enabled = true;
                Physics.SyncTransforms();
                a.Step(false, true, 0, Time.fixedDeltaTime);
                Grab(b, leverStation, lever);
                Require(!b.Held && !b.Target, "Grab passed through the obstruction.");
            });
            Trial("Disabled operator", () =>
            {
                a.enabled = false;
                Grab(a, leverStation, lever);
            });
            Trial("Vehicle reset", car.ResetVehicle);
            Trial("Mode switch", () =>
            {
                vehicle.physicalMode = false;
                vehicle.physicalMode = true;
            });
            Grab(a, footwell, wheel, -.42f);
            Require(!a.Held, "The lower steering rim is usable from the pedal position.");
            return "Passed driver-seat handbrake reach, 6 exclusive handbrake grabs and takeovers (release, distance, obstruction, disable, reset, mode), " +
                "pedal button rejection and seat/footwell separation. Seat to accelerator/brake " +
                $"{Distance(seat, accelerator):F3}/{Distance(seat, brake):F3} m, " +
                $"footwell to wheel trigger {Distance(footwell, wheel):F3} m, reach {a.reach:F3} m.";
        }
        finally
        {
            Object.DestroyImmediate(fixture);
        }
    }

    static PlayerInteractor MakeOperator(Transform parent, float reach)
    {
        var actor = new GameObject("Scripted operator").AddComponent<PlayerInteractor>();
        actor.transform.SetParent(parent);
        actor.eyes = actor.transform;
        actor.reach = reach;
        return actor;
    }

    static float Distance(Vector3 eye, PhysicalVehicleControl control) =>
        Vector3.Distance(eye, control.GetComponent<Collider>().ClosestPoint(eye));

    static void Grab(PlayerInteractor actor, Vector3 eye, PhysicalVehicleControl target, float height = 0)
    {
        Physics.SyncTransforms();
        var box = target.GetComponent<BoxCollider>();
        var aim = box.transform.TransformPoint(box.center + Vector3.up * (height * box.size.y));
        actor.eyes.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
        actor.Step(true, true, 1, Time.fixedDeltaTime);
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

