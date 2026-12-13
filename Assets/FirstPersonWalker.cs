using System;
using System.Collections;
using UnityEngine;

// Fixed-step input sources can change between physics ticks within a single rendered frame.
public interface IFixedWalker : IWalker { }

[RequireComponent(typeof(CharacterController))]
public class FirstPersonWalker : MonoBehaviour
{
    internal const float MaxPitch = 85;

    const float DefaultHeight = .45f, DefaultWidth = .25f;
    const float SweepClearance = .002f;
    const float MinSteeringStanceDuration = .25f, SteeringStepSpeed = 1f, MaxSteeringDrop = .25f;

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
    uint frameResetVersion;
    Vector3 previousFoot, currentFoot;
    Vector3 steeringStart, steeringFoot;
    Vector3? steeringBend;
    float steeringProgress, steeringDuration;
    RaycastHit[] sweepHits = new RaycastHit[8];
    Collider[] overlapHits = new Collider[8];
    Coroutine incomingMotion;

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
        body.position = pose.position;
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

    void OnEnable()
    {
        if (useMovingFrames) incomingMotion = StartCoroutine(ResolveMovingFrames());
    }

    void OnDisable()
    {
        if (incomingMotion != null) StopCoroutine(incomingMotion);
        incomingMotion = null;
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

    internal bool TryGetSteeringPath(Vector3 destination, out Vector3? bend)
    {
        bend = null;
        float rise = destination.y - currentFoot.y;
        if (rise > controller.stepOffset || rise < -MaxSteeringDrop) return false;

        Pose cabin = frame.SimulationPose;
        if (SteeringPathClear(cabin, currentFoot, destination)) return true;

        // A window ledge can block a diagonal step down. Clear its edge before descending.
        Vector3 level = new(destination.x, currentFoot.y, destination.z);
        if (rise >= 0 || !SteeringPathClear(cabin, currentFoot, level) ||
            !SteeringPathClear(cabin, level, destination)) return false;
        bend = level;
        return true;
    }

    bool SteeringPathClear(Pose cabin, Vector3 start, Vector3 destination) =>
        !Sweep(MovingReferenceFrame.ToWorld(cabin, start), cabin.rotation * (destination - start),
            null, onlyFrame: false, out _, steeringSupport: frame);

    internal void BeginSteeringStance(Vector3 destination, Vector3? bend)
    {
        steeringFoot = destination;
        steeringBend = bend;
        BeginSteeringLeg(bend ?? destination);
    }

    void BeginSteeringLeg(Vector3 destination)
    {
        steeringStart = currentFoot;
        steeringProgress = 0;
        steeringDuration = Mathf.Max(MinSteeringStanceDuration,
            Vector3.Distance(currentFoot, destination) / SteeringStepSpeed);
    }

    void StepSteeringStance(float dt)
    {
        if (steeringProgress >= 1) return;
        steeringProgress = Mathf.MoveTowards(steeringProgress, 1, dt / steeringDuration);
        float eased = Mathf.SmoothStep(0, 1, steeringProgress);
        Vector3 foot = Vector3.Lerp(steeringStart, steeringBend ?? steeringFoot, eased);
        Vector3 target = MovingReferenceFrame.ToWorld(framePose, foot);
        Carry(target - transform.position, null, steeringSupport: frame);
        Physics.SyncTransforms();
        currentFoot = MovingReferenceFrame.ToLocal(framePose, transform.position);
        if ((target - transform.position).sqrMagnitude > SweepClearance * SweepClearance)
        {
            interactor.Release();
            return;
        }
        if (steeringProgress >= 1 && steeringBend.HasValue)
        {
            steeringBend = null;
            BeginSteeringLeg(steeringFoot);
        }
    }

    void StepMoving(Vector2 move, bool jump, float dt)
    {
        var oldFrame = frame;
        previousFoot = currentFoot;
        if (frame)
        {
            Pose next = frame.SimulationPose;
            Vector3 carriedFoot = MovingReferenceFrame.ToWorld(next, currentFoot);
            if (frameResetVersion != frame.ResetVersion)
                transform.position = carriedFoot;
            else
                Carry(carriedFoot - transform.position, frame);
            yaw += Mathf.DeltaAngle(MovingReferenceFrame.Heading(framePose), MovingReferenceFrame.Heading(next));
            framePose = next;
            frameResetVersion = frame.ResetVersion;
            Physics.SyncTransforms();
            currentFoot = MovingReferenceFrame.ToLocal(next, transform.position);
            if (interactor && interactor.IsSteering)
            {
                StepSteeringStance(dt);
                return;
            }
        }
        else if (!ReferenceEquals(oldFrame, null))
        {
            previousFoot = transform.position;
            frame = null;
            grounded = false;
        }

        Vector3 restedFoot = currentFoot;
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
            frameResetVersion = frame.ResetVersion;
            currentFoot = MovingReferenceFrame.ToLocal(framePose, transform.position);
            if (oldFrame == frame && move == Vector2.zero)
            {
                // Keep a standing passenger on the same spot as the cabin pitches. Sweep the
                // small lateral correction so a wall or seat can stop it.
                Vector3 anchoredFoot = new(restedFoot.x, currentFoot.y, restedFoot.z);
                Carry(MovingReferenceFrame.ToWorld(framePose, anchoredFoot) - transform.position, null);
                Physics.SyncTransforms();
                currentFoot = MovingReferenceFrame.ToLocal(framePose, transform.position);
            }
        }
        else
            currentFoot = transform.position;

        // Avoid interpolating positions expressed in different coordinate systems.
        if (oldFrame != frame) previousFoot = currentFoot;
    }

    IEnumerator ResolveMovingFrames()
    {
        var afterPhysics = new WaitForFixedUpdate();
        while (true)
        {
            yield return afterPhysics;
            var active = MovingReferenceFrame.Active;
            for (int i = 0; i < active.Count; i++)
                if (active[i] != frame) ResolveIncomingMotion(active[i]);
        }
    }

    void ResolveIncomingMotion(MovingReferenceFrame moving)
    {
        Vector3 foot = transform.position;
        // Sweep from where the capsule was relative to the old cabin pose, in the new pose.
        // This catches a moving bumper or roof even when the walker has no movement input.
        Pose cabin = moving.SimulationPose;
        Vector3 carriedFoot = MovingReferenceFrame.ToWorld(cabin,
            MovingReferenceFrame.ToLocal(moving.StepStart, foot));
        Vector3 relativeMotion = foot - carriedFoot;
        if (Sweep(carriedFoot, relativeMotion, moving, onlyFrame: true, out var hit))
        {
            float intrusion = -Vector3.Dot(relativeMotion.normalized, hit.normal) *
                (relativeMotion.magnitude - hit.distance);
            PushFromFrame(moving, hit.point, hit.normal, intrusion);
        }

        // A sweep skips surfaces that already overlap its source capsule. Clear remaining
        // contacts so a blocked push cannot accumulate penetration over successive steps.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            if (!FindFrameOverlap(moving, out var normal, out float depth)) return;
            Vector3 contact = transform.position + controller.center - normal * controller.radius;
            PushFromFrame(moving, contact, normal, depth + controller.skinWidth);
        }
    }

    void PushFromFrame(MovingReferenceFrame moving, Vector3 contact, Vector3 normal, float intrusion)
    {
        float pushDistance = intrusion + SweepClearance;
        float moved = Carry(normal * pushDistance, moving);
        if (moved < intrusion)
            moving.BlockMotion(contact, normal, pushDistance - moved);
        Physics.SyncTransforms();
        currentFoot = frame ? MovingReferenceFrame.ToLocal(framePose, transform.position) : transform.position;
        if (normal.y < -.5f && vertical > 0) vertical = 0;
    }

    bool FindFrameOverlap(MovingReferenceFrame moving, out Vector3 normal, out float depth)
    {
        normal = Vector3.zero;
        depth = 0;
        Vector3 foot = transform.position;
        CapsuleEndpoints(foot, out var bottom, out var top);
        int count;
        while ((count = Physics.OverlapCapsuleNonAlloc(bottom, top, controller.radius, overlapHits,
            Physics.AllLayers, QueryTriggerInteraction.Ignore)) == overlapHits.Length)
            Array.Resize(ref overlapHits, overlapHits.Length * 2);

        Pose render = moving.RenderPose;
        Pose simulation = moving.SimulationPose;
        Quaternion toSimulation = simulation.rotation * Quaternion.Inverse(render.rotation);
        for (int i = 0; i < count; i++)
        {
            var other = overlapHits[i];
            if (MovingReferenceFrame.On(other) != moving ||
                Physics.GetIgnoreLayerCollision(gameObject.layer, other.gameObject.layer)) continue;
            Vector3 position = simulation.position + toSimulation * (other.transform.position - render.position);
            Quaternion rotation = toSimulation * other.transform.rotation;
            if (!Physics.ComputePenetration(controller, foot, transform.rotation, other, position, rotation,
                out var separation, out float distance) || distance <= depth) continue;
            normal = separation;
            depth = distance;
        }
        return depth > 0;
    }

    float Carry(Vector3 displacement, MovingReferenceFrame moving, MovingReferenceFrame steeringSupport = null)
    {
        // The support is already in its new pose. Sweep the ride against the rest of the world.
        if (Sweep(transform.position, displacement, moving, onlyFrame: false, out var hit, steeringSupport))
            displacement = displacement.normalized * Mathf.Max(0, hit.distance - SweepClearance);
        transform.position += displacement;
        return displacement.magnitude;
    }

    bool Sweep(Vector3 foot, Vector3 displacement, MovingReferenceFrame moving, bool onlyFrame,
        out RaycastHit closest, MovingReferenceFrame steeringSupport = null)
    {
        closest = default;
        float distance = displacement.magnitude;
        if (distance < 1e-5f) return false;
        Vector3 direction = displacement / distance;
        CapsuleEndpoints(foot, out var bottom, out var top);
        float radius = controller.radius - controller.skinWidth;
        int count;
        while ((count = Physics.CapsuleCastNonAlloc(bottom, top, radius,
            direction, sweepHits, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore)) == sweepHits.Length)
            Array.Resize(ref sweepHits, sweepHits.Length * 2);

        for (int i = 0; i < count; i++)
        {
            var hit = sweepHits[i];
            if (hit.collider == controller || Physics.GetIgnoreLayerCollision(gameObject.layer,
                hit.collider.gameObject.layer) ||
                Vector3.Dot(direction, hit.normal) >= -1e-4f || hit.distance >= distance) continue;
            if (moving && (MovingReferenceFrame.On(hit.collider) == moving) != onlyFrame) continue;
            if (steeringSupport && LeavingCabinContact(hit, foot, direction, steeringSupport)) continue;
            closest = hit;
            distance = hit.distance;
        }
        return closest.collider;
    }

    bool LeavingCabinContact(RaycastHit hit, Vector3 foot, Vector3 direction, MovingReferenceFrame cabin)
    {
        // A cast starting in contact can report a zero-distance hit facing back along the cast.
        // Allow a step that clears that initial contact within the controller's skin width.
        if (hit.distance > SweepClearance || MovingReferenceFrame.On(hit.collider) != cabin) return false;
        Vector3 probe = foot + direction * (controller.skinWidth + SweepClearance);
        CapsuleEndpoints(probe, out var bottom, out var top);
        float radius = controller.radius - controller.skinWidth;
        int count;
        while ((count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, overlapHits,
            Physics.AllLayers, QueryTriggerInteraction.Ignore)) == overlapHits.Length)
            Array.Resize(ref overlapHits, overlapHits.Length * 2);
        for (int i = 0; i < count; i++)
            if (overlapHits[i] == hit.collider) return false;
        return true;
    }

    void CapsuleEndpoints(Vector3 foot, out Vector3 bottom, out Vector3 top)
    {
        Vector3 center = foot + controller.center;
        Vector3 axis = Vector3.up * (controller.height * .5f - controller.radius);
        bottom = center - axis;
        top = center + axis;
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
        body.position = view.position - eyeOffset;
        FaceView();
    }

    internal void FaceView() => body.rotation = Quaternion.Euler(0, eyes.eulerAngles.y, 0);
}
