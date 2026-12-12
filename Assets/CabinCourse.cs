using UnityEngine;

public sealed class CabinCourse : MonoBehaviour
{
    [SerializeField] Transform[] boardingSpots;
    [SerializeField] Transform[] gates;

    Vector3 previousPosition;
    CabinRunState progress;

    public CabinRunState Progress => progress;
    public int GateCount => gates.Length;
    public Transform BoardingSpot(int slot) => boardingSpots[slot];
    public string GateName(int index) => gates[index].name;

    public void StartRun(Vector3 position)
    {
        if (progress.Phase != CabinRunPhase.Boarding) return;
        previousPosition = position;
        progress.Phase = CabinRunPhase.Driving;
    }

    public void ResetRun() => progress = default;

    public void Sample(Vector3 position, float dt)
    {
        if (progress.Phase != CabinRunPhase.Driving) return;
        progress.Elapsed += dt;
        // Measure the host car's motion through the next oriented gate plane.
        // Sampling the segment also works when a physics step spans the whole marker.
        Transform gate = gates[progress.Cleared];
        Vector3 from = gate.InverseTransformPoint(previousPosition);
        Vector3 to = gate.InverseTransformPoint(position);
        previousPosition = position;
        if (from.z >= 0 || to.z < 0) return;
        Vector3 crossing = Vector3.Lerp(from, to, -from.z / (to.z - from.z));
        if (Mathf.Abs(crossing.x) > .5f || Mathf.Abs(crossing.y) > .5f) return;

        progress.Cleared++;
        if (progress.Cleared == gates.Length) progress.Phase = CabinRunPhase.Finished;
    }
}
