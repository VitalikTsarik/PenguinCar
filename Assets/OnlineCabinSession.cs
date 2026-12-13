using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using FishNet.Transporting.Multipass;
using FishNet.Transporting.Tugboat;
using FishNet.Transporting.UTP;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(110)]
public sealed class OnlineCabinSession : MonoBehaviour
{
    const int Capacity = 4;
    internal const ushort DefaultPort = 7770;
    const float SendInterval = .04f;
    readonly Dictionary<int, OnlineCabinWalker> actors = new();
    readonly HashSet<NetworkConnection> recipients = new();
    sealed class Proxy
    {
        public FirstPersonWalker Walker;
        public Vector3 Foot;
        public bool InCabin;
    }

    readonly Dictionary<int, Proxy> proxies = new();
    readonly List<int> departed = new();
    readonly PhysicalVehicleControl[] controls = new PhysicalVehicleControl[(int)PhysicalVehicleControl.Kind.GearSelector + 1];
    FirstPersonWalker template;
    ArcadeCar car;
    VehicleControlAggregator driver;
    Rigidbody body;
    MovingReferenceFrame cabin;
    [SerializeField] NetworkManager network;
    [SerializeField] Tugboat transport;
    [SerializeField] Multipass multipass;
    [SerializeField] UnityTransport relayTransport;
    [SerializeField] CabinCourse course;
    Transport activeTransport;
    CabinInput input;
    CabinSnapshot latest;
    uint tick, resetVersion;
    bool snapPresentation;
    bool hosting;
    float nextSend;
    bool originalBackground;
    float wheelRoll;
    string message = "";
    string hostedCode = "";
    bool relayPending, statusIsError;
    float connectionDeadline;
    OnlineLobbyView lobby;
    OnlineLobbyBackdrop backdrop;
    PenguinPreferences preferences;

    void Start()
    {
        template = FindAnyObjectByType<FirstPersonWalker>();
        driver = FindAnyObjectByType<VehicleControlAggregator>();
        car = driver.GetComponent<ArcadeCar>();
        body = car.GetComponent<Rigidbody>();
        cabin = car.GetComponent<MovingReferenceFrame>();
        network.ServerManager.SetFrameRate(0);
        network.ClientManager.SetFrameRate(0);
        preferences = new PenguinPreferences(transform);
        #if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        lobby = new OnlineLobbyView(Host, Join, HostOnline, JoinOnline, Leave, Resume, PenguinDevelopment.Enabled, preferences);
        #else
        lobby = new OnlineLobbyView(null, null, HostOnline, JoinOnline, Leave, Resume, false, preferences);
        #endif
        backdrop = OnlineLobbyBackdrop.Create(car.transform);
        foreach (var control in car.GetComponentsInChildren<PhysicalVehicleControl>())
            controls[(int)control.kind] = control;
        template.gameObject.SetActive(false);
        driver.sandbox.enabled = false;
        driver.physicalMode = true;
        SetAuthority(false);
        originalBackground = Application.runInBackground;
        Application.runInBackground = true;

        #if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
        if (PenguinDevelopment.Enabled && transport) transport.SetMaximumClients(Capacity);
        #endif
        relayTransport.SetMaximumClients(Capacity);
        SelectTransport(relayTransport);
        network.ServerManager.OnAuthenticationResult += Authenticated;
        network.ServerManager.OnRemoteConnectionState += RemoteConnection;
        network.ServerManager.OnServerConnectionState += ServerConnection;
        network.ClientManager.OnClientConnectionState += ClientConnection;
        network.ServerManager.RegisterBroadcast<CabinInput>(ReceiveInput);
        network.ClientManager.RegisterBroadcast<CabinSnapshot>(ReceiveSnapshot);
    }

    void SetAuthority(bool enabled)
    {
        car.enabled = enabled;
        body.isKinematic = !enabled;
        foreach (var wheel in car.front) wheel.enabled = enabled;
        foreach (var wheel in car.rear) wheel.enabled = enabled;
    }

    #if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
    public bool Host(ushort port)
    {
        if (!PenguinDevelopment.Enabled || !transport || Busy || port == 0) return false;
        transport.SetPort(port);
        return StartHost(transport);
    }

    public bool Join(string host, ushort port)
    {
        if (!PenguinDevelopment.Enabled || !transport || Busy || port == 0 ||
            string.IsNullOrWhiteSpace(host)) return false;
        transport.SetClientAddress(host.Trim());
        transport.SetPort(port);
        return StartGuest(transport);
    }
    #endif

    public async Task HostOnline()
    {
        if (Busy) return;
        relayPending = true;
        SetStatus("Creating online session…");
        try
        {
            var allocation = await CabinRelay.Host(Capacity - 1);
            if (!this) return;
            relayTransport.SetRelayServerData(allocation.Data);
            if (StartHost(relayTransport)) hostedCode = allocation.Code;
        }
        catch (Exception error)
        {
            if (this) SetStatus(CabinRelay.DescribeFailure(error), error: true);
        }
        finally { if (this) relayPending = false; }
    }

    public async Task JoinOnline(string code)
    {
        if (Busy) return;
        if (string.IsNullOrWhiteSpace(code))
        {
            SetStatus("Enter the host’s join code.", error: true);
            return;
        }
        code = code.Trim().ToUpperInvariant();
        relayPending = true;
        SetStatus("Looking up session…");
        try
        {
            var allocation = await CabinRelay.Join(code);
            if (!this) return;
            relayTransport.SetRelayServerData(allocation);
            StartGuest(relayTransport);
        }
        catch (Exception error)
        {
            if (this) SetStatus(CabinRelay.DescribeFailure(error, joining: true), error: true);
        }
        finally { if (this) relayPending = false; }
    }

    void SelectTransport(Transport selected)
    {
        activeTransport = selected;
        multipass.SetClientTransport(selected);
    }

    bool StartHost(Transport selected)
    {
        BeginConnection(selected, asHost: true);
        if (multipass.StartConnection(true, selected.Index)) return true;
        hosting = false;
        SetStatus("Could not start the host.", error: true);
        return false;
    }

    bool StartGuest(Transport selected)
    {
        BeginConnection(selected, asHost: false);
        if (network.ClientManager.StartConnection()) return true;
        SetStatus("Could not start the connection.", error: true);
        return false;
    }

    void BeginConnection(Transport selected, bool asHost)
    {
        ClearState();
        SelectTransport(selected);
        hosting = asHost;
        SetStatus(asHost ? "Starting host…" : "Connecting…");
        connectionDeadline = Time.unscaledTime + 20;
    }

    void SetStatus(string text, bool error = false)
    {
        message = text;
        statusIsError = error;
    }

    public void Leave()
    {
        if (hosting)
        {
            network.ServerManager.SendDisconnectMessages(new List<NetworkConnection>(network.ServerManager.Clients.Values), true);
            multipass.StopConnection(true, activeTransport.Index);
        }
        else
            network.ClientManager.StopConnection();
    }

    bool ConnectedOrStarting =>
        activeTransport && (activeTransport.GetConnectionState(false) != LocalConnectionState.Stopped ||
                            activeTransport.GetConnectionState(true) != LocalConnectionState.Stopped);

    bool Busy => relayPending || ConnectedOrStarting;

    bool Ready => network.IsClientStarted &&
        (hosting ? actors.ContainsKey(network.ClientManager.Connection.ClientId) : latest.Tick != 0);

    void Resume()
    {
        if (Ready) Cursor.lockState = CursorLockMode.Locked;
    }

    void ServerConnection(ServerConnectionStateArgs args)
    {
        if (args.ConnectionState == LocalConnectionState.Started && hosting)
        {
            SetAuthority(true);
            ResetCourse();
            #if UNITY_EDITOR || UNITY_INCLUDE_INSTRUMENTATION
            if (activeTransport == transport) transport.SetClientAddress("127.0.0.1");
            #endif
            if (!network.ClientManager.StartConnection())
                multipass.StopConnection(true, activeTransport.Index);
        }
        else if (args.ConnectionState == LocalConnectionState.Stopped)
        {
            hosting = false;
            ClearState();
            SetAuthority(false);
            SetStatus("Host stopped.");
        }
    }

    void ClientConnection(ClientConnectionStateArgs args)
    {
        if (args.ConnectionState != LocalConnectionState.Stopped) return;
        if (hosting && network.IsServerStarted) multipass.StopConnection(true, activeTransport.Index);
        else ClearState();
        SetStatus("Disconnected. Host or join to play again.");
        Cursor.lockState = CursorLockMode.None;
    }

    void Authenticated(NetworkConnection connection, bool authenticated)
    {
        if (!authenticated || actors.ContainsKey(connection.ClientId)) return;
        int slot = 0;
        while (slot < Capacity && SlotOccupied(slot)) slot++;
        if (slot == Capacity)
        {
            connection.Disconnect(false);
            return;
        }
        var walker = ClonePlayer(slot);
        var actor = walker.gameObject.AddComponent<OnlineCabinWalker>();
        actor.Walker = walker;
        actor.Interactor = walker.GetComponent<PlayerInteractor>();
        actor.Slot = slot;
        walker.input = actor;
        Transform spot = course.BoardingSpot(slot);
        walker.transform.SetPositionAndRotation(spot.position, spot.rotation);
        SetPresentation(walker, false);
        actors.Add(connection.ClientId, actor);
        recipients.Add(connection);
        walker.gameObject.SetActive(true);
    }

    bool SlotOccupied(int slot)
    {
        foreach (var actor in actors.Values)
            if (actor.Slot == slot) return true;
        return false;
    }

    FirstPersonWalker ClonePlayer(int slot)
    {
        var walker = Instantiate(template);
        walker.GetComponent<KeyboardWalker>().enabled = false;
        walker.GetComponent<KeyboardInteractor>().enabled = false;
        walker.body.GetComponent<PenguinModel>().SetCrewSlot(slot);
        return walker;
    }

    static void SetPresentation(FirstPersonWalker walker, bool local)
    {
        walker.eyes.GetComponent<Camera>().enabled = local;
        walker.eyes.GetComponent<AudioListener>().enabled = local;
        walker.body.gameObject.SetActive(!local);
    }

    void RemoteConnection(NetworkConnection connection, RemoteConnectionStateArgs args)
    {
        if (args.ConnectionState != RemoteConnectionState.Stopped ||
            !actors.Remove(args.ConnectionId, out var actor)) return;
        actor.Interactor.Release();
        recipients.Remove(connection);
        actor.gameObject.SetActive(false);
        Destroy(actor.gameObject);
    }

    void ReceiveInput(NetworkConnection connection, CabinInput command, Channel channel)
    {
        if (command.ResetVersion == resetVersion && actors.TryGetValue(connection.ClientId, out var actor))
            actor.Receive(command);
    }

    void ReceiveSnapshot(CabinSnapshot state, Channel channel)
    {
        if (network.IsServerStarted || state.Tick <= latest.Tick) return;
        if (latest.ResetVersion != state.ResetVersion || latest.Tick == 0)
        {
            snapPresentation = true;
            input = default;
        }
        latest = state;
    }

    void ResetCourse()
    {
        car.ResetVehicle();
        course.ResetRun(body.position);
        foreach (var actor in actors.Values)
        {
            actor.Interactor.Release();
            actor.ClearInput();
            Transform spot = course.BoardingSpot(actor.Slot);
            actor.Walker.ResetPosition(new Pose(spot.position, spot.rotation));
        }
        Physics.SyncTransforms();
        resetVersion++;
        input = default;
    }

    void FixedUpdate()
    {
        if (network.IsServerStarted) course.Sample(body.position);
    }

    void Update()
    {
        if (!network) return;
        bool ready = Ready;
        if (backdrop) backdrop.SetVisible(!ready);
        if (!ready)
        {
            if (ConnectedOrStarting && connectionDeadline > 0 && Time.unscaledTime >= connectionDeadline)
            {
                connectionDeadline = 0;
                Leave();
                SetStatus("Connection timed out. Try again with the host’s current code.", error: true);
            }
            return;
        }
        connectionDeadline = 0;
        int id = network.ClientManager.Connection.ClientId;

        var keys = Keyboard.current;
        var mouse = Mouse.current;
        if (keys?.escapeKey.wasPressedThisFrame == true) Cursor.lockState = CursorLockMode.None;
        bool play = Application.isFocused && Cursor.lockState == CursorLockMode.Locked && keys != null;
        if (play && hosting && keys.rKey.wasPressedThisFrame) ResetCourse();
        input.Move = play ? new Vector2(Axis(keys.dKey.isPressed, keys.aKey.isPressed),
            Axis(keys.wKey.isPressed, keys.sKey.isPressed)) : Vector2.zero;
        input.Hold = play && keys.eKey.isPressed;
        input.Steer = input.Move.x;
        input.Suspended = !play;
        if (play)
        {
            Vector2 look = preferences.ScaleLook(mouse?.delta.ReadValue() ?? Vector2.zero, template.sensitivity);
            if (hosting)
                actors[id].Walker.ApplyLook(look);
            else
            {
                input.LookYaw = Mathf.Repeat(input.LookYaw + look.x, 360);
                input.LookPitch = Mathf.Clamp(input.LookPitch - look.y,
                    -FirstPersonWalker.MaxPitch, FirstPersonWalker.MaxPitch);
            }
            if (keys.spaceKey.wasPressedThisFrame) input.Jump++;
            if (keys.eKey.wasPressedThisFrame) input.Grab++;
        }
        if (Time.unscaledTime < nextSend) return;
        nextSend = Time.unscaledTime + SendInterval;
        input.ResetVersion = hosting ? resetVersion : latest.ResetVersion;
        input.Sequence++;
        if (hosting && actors.TryGetValue(id, out var owner))
        {
            SetPresentation(owner.Walker, true);
            ReceiveInput(network.ClientManager.Connection, input, Channel.Reliable);
        }
        else
            network.ClientManager.Broadcast(input, Channel.Unreliable);
    }

    static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

    void LateUpdate()
    {
        if (!network) return;
        if (network.IsServerStarted)
        {
            int localId = network.ClientManager.Connection.ClientId;
            foreach (var entry in actors)
            {
                if (entry.Key != localId) entry.Value.ProcessLook();
                entry.Value.ProcessInteraction(Time.deltaTime);
            }
            if (Time.unscaledTime < snapshotAt) return;
            snapshotAt = Time.unscaledTime + SendInterval;
            SendSnapshot();
        }
        else if (latest.Tick != 0)
            RenderSnapshot();
    }

    float snapshotAt;

    void SendSnapshot()
    {
        var pose = cabin.SimulationPose;
        var players = new CabinPlayerState[actors.Count];
        int index = 0;
        foreach (var entry in actors)
        {
            var actor = entry.Value;
            var walker = actor.Walker;
            bool supported = walker.SupportFrame == cabin;
            players[index++] = new CabinPlayerState
            {
                Id = entry.Key,
                Slot = (byte)actor.Slot,
                InCabin = supported,
                Foot = supported ? MovingReferenceFrame.ToLocal(pose, walker.SimulationFoot) : walker.SimulationFoot,
                View = walker.InteractionPose.rotation,
                BaseViewYaw = Mathf.DeltaAngle(actor.AppliedLookYaw, walker.SimulationYaw),
                Held = ControlIndex(actor.Interactor.Held),
                Target = ControlIndex(actor.Interactor.Target)
            };
        }
        if (recipients.Count == 0) return;
        network.ServerManager.Broadcast(recipients, new CabinSnapshot
        {
            Tick = ++tick,
            ResetVersion = resetVersion,
            Position = pose.position,
            Rotation = pose.rotation,
            Controls = new Vector4(driver.Steering, driver.Accelerator + driver.Reverse, driver.Brake, driver.Handbrake ? 1 : 0),
            ReverseGear = driver.ReverseGear,
            Speed = Vector3.Dot(body.linearVelocity, pose.rotation * Vector3.forward),
            GatesCleared = course.GatesCleared,
            Players = players
        }, channel: Channel.Unreliable);
    }

    static sbyte ControlIndex(Interactable control) =>
        control is PhysicalVehicleControl physical ? (sbyte)physical.kind : (sbyte)-1;

    void RenderSnapshot()
    {
        float blend = snapPresentation ? 1 : 1 - Mathf.Exp(-Time.unscaledDeltaTime * 25);
        if (snapPresentation) wheelRoll = 0;
        snapPresentation = false;
        var hostPose = new Pose(latest.Position, latest.Rotation);
        var pose = new Pose(Vector3.Lerp(car.transform.position, hostPose.position, blend),
            Quaternion.Slerp(car.transform.rotation, hostPose.rotation, blend));
        float renderedHeadingOffset = Mathf.DeltaAngle(MovingReferenceFrame.Heading(hostPose),
            MovingReferenceFrame.Heading(pose));
        car.transform.SetPositionAndRotation(pose.position, pose.rotation);
        int gearIndex = (int)PhysicalVehicleControl.Kind.GearSelector;
        for (int j = 0; j < gearIndex; j++) controls[j].ShowValue(latest.Controls[j]);
        if (controls[gearIndex]) controls[gearIndex].SetReverseGear(latest.ReverseGear);

        wheelRoll = Mathf.Repeat(wheelRoll + latest.Speed / car.front[0].radius * Mathf.Rad2Deg * Time.deltaTime, 360);
        foreach (var wheel in car.front) RenderWheel(wheel, latest.Controls.x * car.steerAngle);
        foreach (var wheel in car.rear) RenderWheel(wheel, 0);

        departed.Clear();
        departed.AddRange(proxies.Keys);
        int localId = network.ClientManager.Connection.ClientId;
        foreach (var player in latest.Players)
        {
            bool local = player.Id == localId;
            if (!proxies.TryGetValue(player.Id, out var proxy))
            {
                var walker = ClonePlayer(player.Slot);
                walker.input = null;
                walker.GetComponent<CharacterController>().enabled = false;
                walker.GetComponent<PlayerInteractor>().enabled = false;
                SetPresentation(walker, local);
                proxy = new Proxy { Walker = walker, Foot = player.Foot, InCabin = player.InCabin };
                proxies.Add(player.Id, proxy);
                walker.gameObject.SetActive(true);
            }
            departed.Remove(player.Id);
            proxy.Foot = proxy.InCabin == player.InCabin ? Vector3.Lerp(proxy.Foot, player.Foot, blend) : player.Foot;
            proxy.InCabin = player.InCabin;
            proxy.Walker.transform.position = player.InCabin ? MovingReferenceFrame.ToWorld(pose, proxy.Foot) : proxy.Foot;
            if (local)
            {
                // Use the host's reference yaw with local mouse input and the rendered cabin heading.
                float yaw = player.BaseViewYaw + input.LookYaw;
                if (player.InCabin) yaw += renderedHeadingOffset;
                proxy.Walker.eyes.rotation = Quaternion.Euler(input.LookPitch, yaw, 0);
            }
            else
                proxy.Walker.eyes.rotation = Quaternion.Slerp(proxy.Walker.eyes.rotation, player.View, blend);
            proxy.Walker.FaceView();
        }
        foreach (int id in departed)
        {
            Destroy(proxies[id].Walker.gameObject);
            proxies.Remove(id);
        }
    }

    void RenderWheel(WheelCollider wheel, float steering)
    {
        wheel.transform.GetChild(0).localRotation =
            Quaternion.Euler(0, steering, 0) * Quaternion.Euler(wheelRoll, 0, 0) * Quaternion.Euler(0, 0, 90);
    }

    void ClearState()
    {
        foreach (var actor in actors.Values)
        {
            actor.Interactor.Release();
            actor.gameObject.SetActive(false);
            Destroy(actor.gameObject);
        }
        foreach (var proxy in proxies.Values)
        {
            proxy.Walker.gameObject.SetActive(false);
            Destroy(proxy.Walker.gameObject);
        }
        actors.Clear();
        recipients.Clear();
        proxies.Clear();
        foreach (var control in controls)
        {
            if (!control) continue;
            if (control.kind == PhysicalVehicleControl.Kind.GearSelector) control.SetReverseGear(false);
            else control.ShowValue(0);
        }
        latest = default;
        input = default;
        snapPresentation = false;
        tick = resetVersion = 0;
        nextSend = snapshotAt = wheelRoll = 0;
        hostedCode = "";
    }

    void OnDestroy()
    {
        lobby?.Dispose();
        preferences?.Dispose();
        if (backdrop) Destroy(backdrop.gameObject);
        if (!network) return;
        network.ServerManager.OnAuthenticationResult -= Authenticated;
        network.ServerManager.OnRemoteConnectionState -= RemoteConnection;
        network.ServerManager.OnServerConnectionState -= ServerConnection;
        network.ClientManager.OnClientConnectionState -= ClientConnection;
        network.ServerManager.UnregisterBroadcast<CabinInput>(ReceiveInput);
        network.ClientManager.UnregisterBroadcast<CabinSnapshot>(ReceiveSnapshot);
        Destroy(network.gameObject);
        Application.runInBackground = originalBackground;
        Cursor.lockState = CursorLockMode.None;
    }

    void OnGUI()
    {
        if (!network) return;
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            if (Ready) lobby.DrawCourse(course, hosting ? course.GatesCleared : latest.GatesCleared, hosting);
            float x = Screen.width * .5f, y = Screen.height * .5f;
            GUI.DrawTexture(new Rect(x - 2, y - 2, 4, 4), Texture2D.whiteTexture);
            int id = network.ClientManager.Connection.ClientId;
            sbyte held = -1, target = -1;
            if (actors.TryGetValue(id, out var local))
            {
                held = ControlIndex(local.Interactor.Held);
                target = ControlIndex(local.Interactor.Target);
            }
            else if (latest.Players != null)
                foreach (var player in latest.Players)
                    if (player.Id == id) { held = player.Held; target = player.Target; break; }

            if (held >= 0 || target >= 0)
            {
                var control = controls[held >= 0 ? held : target];
                string hint = KeyboardInteractor.Hint(control, held >= 0);
                GUI.Box(new Rect(x - 120, y + 18, 240, 44), control.Label + "\n" + hint);
            }
            return;
        }
        lobby?.Draw(Ready, Busy, ConnectedOrStarting, hosting, hostedCode, message, statusIsError);
    }
}
