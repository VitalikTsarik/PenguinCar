using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class OnlineLobbyBackdrop : MonoBehaviour
{
    static readonly Vector3 FocusOffset = new(0f, .30f, .10f);
    static readonly Vector3 CameraOffset = new(5.55f, 2.40f, 6.80f);

    Camera lobbyCamera;
    Transform car;
    float framedAspect;

    public static OnlineLobbyBackdrop Create(Transform car)
    {
        var backdrop = new GameObject("Lobby backdrop").AddComponent<OnlineLobbyBackdrop>();
        backdrop.car = car;
        backdrop.lobbyCamera = backdrop.GetComponent<Camera>();
        backdrop.lobbyCamera.fieldOfView = 36f;
        backdrop.lobbyCamera.nearClipPlane = .1f;
        backdrop.lobbyCamera.farClipPlane = 180f;
        backdrop.lobbyCamera.clearFlags = CameraClearFlags.SolidColor;
        backdrop.lobbyCamera.backgroundColor = new Color(.075f, .110f, .16f);
        backdrop.lobbyCamera.depth = -20f;
        backdrop.FrameCar();
        return backdrop;
    }

    public void SetVisible(bool visible)
    {
        if (enabled == visible) return;
        if (visible) FrameCar();
        lobbyCamera.enabled = visible;
        enabled = visible;
    }

    void LateUpdate() => FrameCar();

    void FrameCar()
    {
        if (!car) return;

        float aspect = Mathf.Max(.1f, lobbyCamera.aspect);
        float pullBack = Mathf.Max(1f, 1.55f / aspect);
        Quaternion heading = Quaternion.Euler(0f, car.eulerAngles.y, 0f);
        Vector3 focus = car.position + heading * FocusOffset;
        Vector3 position = focus + heading * ((CameraOffset - FocusOffset) * pullBack);
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));

        if (Mathf.Approximately(aspect, framedAspect)) return;
        framedAspect = aspect;
        lobbyCamera.ResetProjectionMatrix();
        Matrix4x4 projection = lobbyCamera.projectionMatrix;
        // Shift the image so the car leaves space for the panel on widescreen displays.
        // Keep the 3/4 view intact and bring it toward the center in narrow windows.
        projection.m02 -= .45f * Mathf.InverseLerp(.80f, 1.55f, aspect);
        projection.m12 -= .04f;
        lobbyCamera.projectionMatrix = projection;
    }
}
