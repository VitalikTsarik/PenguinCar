using UnityEngine;

public class ChaseCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new(0, 3, -7);
    void LateUpdate()
    {
        transform.position = target.position + Quaternion.Euler(0,target.eulerAngles.y,0) * offset;
        transform.LookAt(target.position + Vector3.up * .5f);
    }
}
