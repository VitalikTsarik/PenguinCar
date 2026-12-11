using FishNet.Transporting.Multipass;
using FishNet.Transporting.Tugboat;
using FishNet.Transporting.UTP;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class OnlineLobbyBuildProcessor : IProcessSceneWithReport
{
    const string OnlineScene = "Assets/Scenes/OnlineCabinSandbox.unity";

    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || !BuildPipeline.isBuildingPlayer || scene.path != OnlineScene ||
            (report.summary.options & BuildOptions.Development) != 0)
            return;

        OnlineCabinSession session = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            session = root.GetComponentInChildren<OnlineCabinSession>(true);
            if (session) break;
        }

        if (!session) throw Missing("an OnlineCabinSession is required");

        using var sessionData = new SerializedObject(session);
        var directReference = sessionData.FindProperty("transport");
        var multipass = sessionData.FindProperty("multipass")?.objectReferenceValue as Multipass;
        var relay = sessionData.FindProperty("relayTransport")?.objectReferenceValue as UnityTransport;
        if (directReference == null || !multipass || !relay)
            throw Missing("the session's transport fields must be configured");

        var tugboat = directReference.objectReferenceValue as Tugboat;
        if (!tugboat) tugboat = session.GetComponent<Tugboat>();

        using var multipassData = new SerializedObject(multipass);
        var transports = multipassData.FindProperty("_transports");
        if (transports == null || !transports.isArray)
            throw Missing("Multipass must expose its serialized transport list");

        int kept = 0;
        bool includesRelay = false;
        for (int i = 0; i < transports.arraySize; i++)
        {
            var candidate = transports.GetArrayElementAtIndex(i).objectReferenceValue;
            if (tugboat && candidate == tugboat) continue;
            if (!candidate) throw Missing("the Multipass transport list has an empty entry");
            if (candidate == relay) includesRelay = true;
            if (kept != i) transports.GetArrayElementAtIndex(kept).objectReferenceValue = candidate;
            kept++;
        }

        if (!includesRelay) throw Missing("Multipass must include the session's Relay transport");

        // Compact before removing the component to avoid leaving a null transport slot.
        transports.arraySize = kept;
        multipassData.ApplyModifiedPropertiesWithoutUndo();
        directReference.objectReferenceValue = null;
        sessionData.ApplyModifiedPropertiesWithoutUndo();
        if (tugboat) Object.DestroyImmediate(tugboat);
    }

    static BuildFailedException Missing(string reason) =>
        new($"Cannot build the online cabin: {reason}.");
}
