using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FirstPersonWalker : MonoBehaviour
{
    public MonoBehaviour input;
    public Transform eyes, body;
    [Min(.05f)] public float height = .45f;
    [Min(.02f)] public float width = .25f;
    [Min(0)] public float eyeHeight = .38f, stepHeight = .06f;
    [Min(0)] public float speed = 1.6f, jumpHeight = .18f, sensitivity = .12f;
    [Min(.01f)] public float gravity = 9.81f;

    CharacterController controller;
    IWalker controls;
    float pitch, vertical;

    void Awake()
    {
        Configure();
        controls = input as IWalker;
        if (controls == null) enabled = false;
    }

    [ContextMenu("Apply dimensions")]
    public void Configure()
    {
        controller = GetComponent<CharacterController>();
        width = Mathf.Min(width, height);
        controller.stepOffset = 0;
        controller.radius = width / 2;
        controller.height = height;
        controller.center = Vector3.up * (height / 2);
        controller.stepOffset = Mathf.Min(stepHeight, height);
        controller.skinWidth = width * .05f;
        controller.minMoveDistance = 0;
        body.localPosition = controller.center;
        body.localScale = new Vector3(width, height / 2, width);
        eyes.localPosition = Vector3.up * Mathf.Min(eyeHeight, height);
    }

    void Update()
    {
        Vector2 look = Cursor.lockState == CursorLockMode.Locked ? controls.Look * sensitivity : Vector2.zero;
        transform.Rotate(0, look.x, 0);
        pitch = Mathf.Clamp(pitch - look.y, -85, 85);
        eyes.localRotation = Quaternion.Euler(pitch, 0, 0);
        Step(controls.Move, controls.Jump, Time.deltaTime);
    }

    public void Step(Vector2 move, bool jump, float dt)
    {
        move = Vector2.ClampMagnitude(move, 1);
        Vector3 velocity = (transform.right * move.x + transform.forward * move.y) * speed;
        if (controller.isGrounded && vertical <= 0)
            vertical = jump ? Mathf.Sqrt(2 * gravity * jumpHeight) : -.5f;
        vertical -= gravity * dt;
        velocity.y = vertical;
        var flags = controller.Move(velocity * dt);
        if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
    }
}
