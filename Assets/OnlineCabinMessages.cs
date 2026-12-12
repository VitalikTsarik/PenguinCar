using FishNet.Broadcast;
using UnityEngine;

public struct CabinInput : IBroadcast
{
    public uint ResetVersion, Sequence, Jump, Grab;
    public Vector2 Move, Look;
    public bool Hold, Suspended;
    public float Steer;
}

public struct CabinPlayerState
{
    public int Id;
    public byte Slot;
    public Vector3 Foot;
    public Quaternion View;
    public bool InCabin;
    public sbyte Held, Target;
}

public enum CabinRunPhase : byte { Boarding, Driving, Finished }

public struct CabinRunState
{
    public CabinRunPhase Phase;
    public int Cleared;
    public float Elapsed;
}

public struct CabinSnapshot : IBroadcast
{
    public uint Tick;
    public uint ResetVersion;
    public Vector3 Position;
    public Quaternion Rotation;
    public Vector4 Controls;
    public float Speed;
    public CabinRunState Run;
    public CabinPlayerState[] Players;
}
