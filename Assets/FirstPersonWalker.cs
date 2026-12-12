using UnityEngine;

// Fixed-step input sources can change between physics ticks within a single rendered frame.
public interface IFixedWalker : IWalker { }

[RequireComponent(typeof(CharacterController))]
public class FirstPersonWalker : MonoBehaviour
{
    internal const float MaxPitch = 85;

    const float DefaultHeight = .45f, DefaultWidth = .25f;

    public MonoBehaviour input;
    public Transform eyes, body;
    [Min(.05f)] public float height = DefaultHeight;
    [Min(.02f)] public float width = DefaultWidth;
    [Min(0)] public float eyeHeight = .38f, stepHeight = .06f;
    [Min(0)] public float speed = 1.6f, jumpHeight = .5f, sensitivity = .12f;
    [Min(.01f)] public float gravity = 9.81f;
    public bool useMovingFrames;

    CharacterController controller;
    IWalker controls;
    PlayerInteractor interactor;
    float pitch, vertical;
    Vector2 fixedMove;
    bool queuedJump, grounded;
    float yaw;
    Vector3 inheritedVelocity, eyeOffset;
    MovingReferenceFrame frame, contactFrame;
    float bestContactUp;
    Pose framePose;
    Vector3 previousFoot, currentFoot;

    // Physics queries must use the cabin's simulation pose, even when the camera is interpolated.
    public Pose InteractionPose
    {
        get
        {
            if (!useMovingFrames) return new Pose(eyes.position, eyes.rotation);
            if (!frame) return new Pose(transform.position + eyeOffset, Quaternion.Euler(pitch, yaw, 0));
            return ViewPose(frame.SimulationPose, currentFoot);
        }
    }

    internal float SimulationYaw => frame ? ViewYaw(frame.SimulationPose) : yaw;
    internal Vector3 SimulationFoot => frame ? MovingReferenceFrame.ToWorld(frame.SimulationPose, currentFoot)
        : transform.position;
    internal MovingReferenceFrame SupportFrame => frame;
    internal Vector3 SupportLocalFoot => currentFoot;

    internal void ApplyLook(Vector2 degrees) => ApplyAim(degrees.x, pitch - degrees.y);

    internal void ApplyAim(float yawDelta, float lookPitch)
    {
        yaw = Mathf.Repeat(yaw + yawDelta, 360);
        pitch = Mathf.Clamp(lookPitch, -MaxPitch, MaxPitch);
    }

    internal void ResetPosition(Pose pose)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(pose.position, pose.rotation);
        controller.enabled = true;
        frame = contactFrame = null;
        inheritedVelocity = Vector3.zero;
        fixedMove = Vector2.zero;
        queuedJump = grounded = false;
        pitch = vertical = 0;
        yaw = pose.rotation.eulerAngles.y;
        previousFoot = currentFoot = pose.position;
        eyes.SetPositionAndRotation(pose.position + eyeOffset, pose.rotation);
    }

    internal void AimAt(Vector3 worldTarget)
    {
        Vector3 direction = worldTarget - InteractionPose.position;
        if (direction.sqrMagnitude < 1e-10f) return;
        float horizontal = new Vector2(direction.x, direction.z).magnitude;
        if (horizontal > 1e-5f)
            yaw += Mathf.DeltaAngle(SimulationYaw, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg);
        pitch = -Mathf.Atan2(direction.y, horizontal) * Mathf.Rad2Deg;
    }

    void Awake()
    {
        Configure();
        body.gameObject.SetActive(!eyes.TryGetComponent<Camera>(out var camera) || !camera.enabled);
        controls = input as IWalker;
        interactor = GetComponent<PlayerInteractor>();
        yaw = transform.eulerAngles.y;
        previousFoot = currentFoot = transform.position;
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
        // Keep movement sweeps, but prevent the solver from pushing the cabin away from the capsule.
        controller.detectCollisions = !useMovingFrames;
        body.localScale = new Vector3(width / DefaultWidth, height / DefaultHeight, width / DefaultWidth);
        eyeOffset = Vector3.up * Mathf.Min(eyeHeight, height);
        eyes.localPosition = eyeOffset;
    }

    void Update()
    {
        if (useMovingFrames && controls is IFixedWalker) return;
        Vector2 look = Cursor.lockState == CursorLockMode.Locked ? controls.Look * sensitivity : Vector2.zero;
        pitch = Mathf.Clamp(pitch - look.y, -MaxPitch, MaxPitch);
        if (useMovingFrames)
        {
            yaw = Mathf.Repeat(yaw + look.x, 360);
            fixedMove = controls.Move;
            queuedJump |= controls.Jump;
            return;
        }

        transform.Rotate(0, look.x, 0);
        eyes.localRotation = Quaternion.Euler(pitch, 0, 0);
        Step(controls.Move, controls.Jump, Time.deltaTime);
    }

    public void Step(Vector2 move, bool jump, float dt)
    {
        if (useMovingFrames)
        {
            StepMoving(move, jump, dt);
            return;
        }

        if (interactor && interactor.IsSteering) return;
        move = Vector2.ClampMagnitude(move, 1);
        Vector3 velocity = (transform.right * move.x + transform.forward * move.y) * speed;
        if (controller.isGrounded && vertical <= 0)
            vertical = jump ? Mathf.Sqrt(2 * gravity * jumpHeight) : -.5f;
        velocity.y = Fall(dt);
        var flags = controller.Move(velocity * dt);
        if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
    }

    // Average velocity gives the configured jump height independently of the step duration.
    float Fall(float dt)
    {
        float initial = vertical;
        vertical -= gravity * dt;
        return (initial + vertical) * .5f;
    }

    void FixedUpdate()
    {
        if (!useMovingFrames) return;
        if (controls is IFixedWalker)
        {
            fixedMove = controls.Move;
            queuedJump = controls.Jump;
        }
        Step(fixedMove, queuedJump, Time.fixedDeltaTime);
        queuedJump = false;
    }

    void StepMoving(Vector2 move, bool jump, float dt)
    {
        var oldFrame = frame;
        previousFoot = currentFoot;
        if (frame)
        {
            // Start the sweep at the same cabin-local foot position in the new physics pose.
            Pose next = frame.SimulationPose;
            transform.position = MovingReferenceFrame.ToWorld(next, currentFoot);
            yaw += Mathf.DeltaAngle(MovingReferenceFrame.Heading(framePose), MovingReferenceFrame.Heading(next));
            framePose = next;
            Physics.SyncTransforms();
            if (interactor && interactor.IsSteering) return;
        }
        else if (!ReferenceEquals(oldFrame, null))
        {
            previousFoot = transform.position;
            frame = null;
            grounded = false;
        }

        Quaternion heading = Quaternion.Euler(0, yaw, 0);
        move = Vector2.ClampMagnitude(move, 1);
        bool takeoff = grounded && jump;
        if (takeoff)
        {
            inheritedVelocity = frame ? frame.PointVelocity(transform.position) : Vector3.zero;
            vertical = Mathf.Sqrt(2 * gravity * jumpHeight) + inheritedVelocity.y;
            frame = null;
        }

        // Only grounded motion follows a tilted floor. Airborne input stays horizontal.
        Vector3 up = frame ? framePose.rotation * Vector3.up : Vector3.up;
        Vector3 forward = Vector3.ProjectOnPlane(heading * Vector3.forward, up).normalized;
        Vector3 right = Vector3.Cross(up, forward);
        Vector3 velocity = (right * move.x + forward * move.y) * speed;
        if (grounded && !takeoff)
        {
            vertical = -.5f;
            velocity += up * vertical;
        }
        else
        {
            velocity += Vector3.ProjectOnPlane(inheritedVelocity, Vector3.up) + Vector3.up * Fall(dt);
        }

        contactFrame = null;
        bestContactUp = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
        var flags = controller.Move(velocity * dt);
        grounded = (flags & CollisionFlags.Below) != 0 && !takeoff;
        if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;

        if (grounded)
        {
            frame = contactFrame;
            inheritedVelocity = Vector3.zero;
        }
        else if (frame)
        {
            inheritedVelocity = frame.PointVelocity(transform.position);
            vertical += inheritedVelocity.y;
            frame = null;
        }

        if (frame)
        {
            framePose = frame.SimulationPose;
            currentFoot = MovingReferenceFrame.ToLocal(framePose, transform.position);
            // A vertical capsule can slide along a pitching cabin during the ground sweep.
            // Keep the idle support point, while allowing vertical contact correction.
            if (oldFrame == frame && move == Vector2.zero && !takeoff)
            {
                currentFoot.x = previousFoot.x;
                currentFoot.z = previousFoot.z;
                transform.position = MovingReferenceFrame.ToWorld(framePose, currentFoot);
            }
        }
        else
            currentFoot = transform.position;

        // Avoid interpolating positions expressed in different coordinate systems.
        if (oldFrame != frame) previousFoot = currentFoot;
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!useMovingFrames || hit.moveDirection.y >= 0 || hit.normal.y <= bestContactUp) return;
        bestContactUp = hit.normal.y;
        contactFrame = MovingReferenceFrame.On(hit.collider);
    }

    float ViewYaw(Pose cabin) => yaw + Mathf.DeltaAngle(MovingReferenceFrame.Heading(framePose),
        MovingReferenceFrame.Heading(cabin));

    Pose ViewPose(Pose cabin, Vector3 localFoot)
    {
        return new Pose(MovingReferenceFrame.ToWorld(cabin, localFoot) + eyeOffset,
            Quaternion.Euler(pitch, ViewYaw(cabin), 0));
    }

    void LateUpdate()
    {
        if (!useMovingFrames) return;
        float alpha = (Time.time - Time.fixedTime) / Time.fixedDeltaTime;
        Vector3 foot = Vector3.Lerp(previousFoot, currentFoot, alpha);
        Pose view = frame ? ViewPose(frame.RenderPose, foot)
            : new Pose(foot + eyeOffset, Quaternion.Euler(pitch, yaw, 0));
        eyes.SetPositionAndRotation(view.position, view.rotation);
        FaceView();
    }

    internal void FaceView() => body.rotation = Quaternion.Euler(0, eyes.eulerAngles.y, 0);
}
