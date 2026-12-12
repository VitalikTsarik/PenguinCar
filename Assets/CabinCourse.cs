using UnityEngine;

public sealed class CabinCourse : MonoBehaviour
{
    [SerializeField] Transform[] boardingSpots;
    [SerializeField] Transform[] gates;

    Vector3 previousPosition;
    public int GatesCleared { get; private set; }
    public int GateCount => gates.Length;
    public Transform BoardingSpot(int slot) => boardingSpots[slot];
    public string GateName(int index) => gates[index].name;

    public void ResetRun(Vector3 position)
    {
        GatesCleared = 0;
        previousPosition = position;
    }

    public void Sample(Vector3 position)
    {
        if (GatesCleared >= GateCount) return;
        // Measure the host car's motion through the next oriented gate plane.
        // Sampling the segment also works when a physics step spans the whole marker.
        Transform gate = gates[GatesCleared];
        Vector3 from = gate.InverseTransformPoint(previousPosition);
        Vector3 to = gate.InverseTransformPoint(position);
        previousPosition = position;
        if (from.z >= 0 || to.z < 0) return;
        Vector3 crossing = Vector3.Lerp(from, to, -from.z / (to.z - from.z));
        if (Mathf.Abs(crossing.x) > .5f || Mathf.Abs(crossing.y) > .5f) return;

        GatesCleared++;
    }
}
