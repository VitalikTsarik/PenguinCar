using FishNet.Broadcast;
using UnityEngine;

public struct CabinInput : IBroadcast
{
    public uint Sequence, Jump, Grab;
    public Vector2 Move, Look;
    public bool Hold, Reset;
    public float Steer;
}

public struct CabinPlayerState
{
    public int Id;
    public Vector3 Foot;
    public Quaternion View;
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
    public float Speed;
    public CabinPlayerState[] Players;
}
