using FishNet.Broadcast;
using UnityEngine;

public struct CabinInput : IBroadcast
{
    public uint ResetVersion, Sequence, Jump, Grab;
    public Vector2 Move;
    public bool Hold, Suspended;
    public float Steer, LookYaw, LookPitch;
}

public struct CabinPlayerState
{
    public int Id;
    public byte Slot;
    public Vector3 Foot;
    public Quaternion View;
    public float BaseViewYaw;
    public bool InCabin;
    public sbyte Held, Target;
}

public struct CabinSnapshot : IBroadcast
{
    public uint Tick;
    public uint ResetVersion;
    public Vector3 Position;
    public Quaternion Rotation;
    public Vector4 Controls;
    public bool ReverseGear;
    public float Speed;
    public int GatesCleared;
    public CabinPlayerState[] Players;
}
