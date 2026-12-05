using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using PortalAngler.PixelVfx;

[InitializeOnLoad]
public static class PixelVfxPlaySmoke
{
    const string Key = "PortalAngler.PixelSmoke.Started";
    static double start;
    static double nextSample;
    static int index;
    static int previousPeak;
    static readonly PixelVfxPresetId[] Presets = { PixelVfxPresetId.WaterSplash,
        PixelVfxPresetId.FrostShatter, PixelVfxPresetId.ShieldBlock, PixelVfxPresetId.TeleportBlink };

    static PixelVfxPlaySmoke()
    {
        if (SessionState.GetBool(Key, false)) EditorApplication.update += Check;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Showcase/PixelVfxShowcase.unity");
        SessionState.SetBool(Key, true);
        EditorApplication.update += Check;
        EditorApplication.isPlaying = true;
    }

    static void Check()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode == false) return;
        try
        {
            if (start == 0) { start = EditorApplication.timeSinceStartup; nextSample = start + 1; }
            var elapsed = EditorApplication.timeSinceStartup;
            foreach (var ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                previousPeak = Mathf.Max(previousPeak, ps.particleCount);
            if (elapsed < nextSample) return;
            if (previousPeak <= 0) throw new InvalidOperationException("No live particles in showcase: " + Presets[index]);
            Debug.Log("PIXEL_VFX_PLAY_OK " + Presets[index] + " peak=" + previousPeak);
            previousPeak = 0;
            index++;
            nextSample += 2.4;
            if (index >= Presets.Length) Finish(0);
        }
        catch (Exception ex) { Debug.LogException(ex); Finish(1); }
    }

    static void Finish(int result)
    {
        SessionState.EraseBool(Key);
        EditorApplication.update -= Check;
        EditorApplication.Exit(result);
    }
}
