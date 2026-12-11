internal static class PenguinDevelopment
{
#if UNITY_EDITOR
    internal static bool Enabled => true;
#elif UNITY_INCLUDE_INSTRUMENTATION
    internal static bool Enabled { get; } = UnityEngine.Debug.isDebugBuild &&
        System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-penguin-dev") >= 0;
#else
    internal const bool Enabled = false;
#endif
}
