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
            var a = MakeOperator(fixture.transform, player.reach);
            var b = MakeOperator(fixture.transform, player.reach);
            var blocker = new GameObject("Temporary obstruction").AddComponent<BoxCollider>();
            blocker.transform.SetParent(fixture.transform);
            blocker.size = new Vector3(.5f, .02f, .5f);
            blocker.enabled = false;
            Physics.SyncTransforms();

            // Both pedals are reachable from this eye position. Verify that a
            // second grab cannot replace or supplement an existing grip.
            Vector3 footwell = vehicle.transform.TransformPoint(-.39f, .055f, .815f);
            Vector3 seat = vehicle.transform.TransformPoint(-.4375f, .455f, .445f);
            Grab(a, footwell, accelerator);
            Grab(a, footwell, brake);
            Require(a.Held == accelerator && !brake.Operator && vehicle.Brake == 0,
                "A second grab changed ownership while holding the accelerator.");
            a.Release();
            Grab(a, footwell, brake);
            Require(a.Held == brake && vehicle.Brake > 0, "Brake unavailable after releasing accelerator.");
            a.Release();

            Grab(a, seat, wheel);
            Require(a.Held == wheel, "Cannot reach the wheel from the driver's seat.");
            a.Release();
            foreach (var pedal in new[] { accelerator, brake })
            {
                Grab(a, seat, pedal);
                Require(!a.Held && Distance(seat, pedal) > a.reach, $"{pedal.Label} reachable from seat.");
            }
            void Trial(string name, Action release)
            {
                Grab(a, footwell, accelerator);
                Require(a.Held == accelerator && vehicle.Accelerator > 0, name + " initial grab failed.");
                Grab(b, footwell, accelerator);
                Require(b.Target == accelerator && !b.Held && accelerator.Operator == a,
                    name + " contender did not hit the occupied control or took ownership.");
                release();
                Require(!a.Held && !accelerator.Operator && vehicle.Accelerator == 0,
                    name + " left the accelerator occupied or applied.");
                a.enabled = true;
                blocker.enabled = false;
                Grab(b, footwell, accelerator);
                Require(b.Held == accelerator && accelerator.Operator == b && vehicle.Accelerator > 0,
                    name + " blocked takeover.");
                b.Release();
            }

            Trial("Release", () => a.Step(false, false, 0, Time.fixedDeltaTime));
            Trial("Distance", () =>
            {
                a.eyes.position = seat;
                a.Step(false, true, 0, Time.fixedDeltaTime);
            });
            Trial("Obstruction", () =>
            {
                blocker.transform.position = footwell + Vector3.down * .09f;
                blocker.enabled = true;
                Physics.SyncTransforms();
                a.Step(false, true, 0, Time.fixedDeltaTime);
                Grab(b, footwell, accelerator);
                Require(!b.Held && !b.Target, "Grab passed through the obstruction.");
            });
            Trial("Disabled operator", () =>
            {
                a.enabled = false;
                Grab(a, footwell, accelerator);
            });
            Trial("Vehicle reset", car.ResetVehicle);
            Trial("Mode switch", () =>
            {
                vehicle.physicalMode = false;
                vehicle.physicalMode = true;
            });
            Grab(a, footwell, wheel, -.42f);
            Require(!a.Held, "The lower steering rim is usable from the pedal position.");
            return "Passed 6 exclusive grabs and takeovers (release, distance, obstruction, disable, reset, mode), " +
                "one-control limit and seat/footwell separation. Seat to accelerator/brake " +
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

