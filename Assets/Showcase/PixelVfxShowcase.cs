using PortalAngler.PixelVfx;
using UnityEngine;

public sealed class PixelVfxShowcase : MonoBehaviour
{
    static readonly PixelVfxPresetId[] Examples = { PixelVfxPresetId.WaterSplash,
        PixelVfxPresetId.FrostShatter, PixelVfxPresetId.ShieldBlock, PixelVfxPresetId.TeleportBlink };
    float next;
    int index;
    void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 2.4f;
        PixelVfxLibrary.EmitPreset(Examples[index++ % Examples.Length], Vector3.up * .32f, Vector3.forward, 1f);
    }
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(24, 22, 380, 160));
        GUILayout.Label("PORTALANGLER / CHUNKY PIXEL VFX");
        if (index > 0) GUILayout.Label(Examples[(index - 1) % Examples.Length].ToString());
        GUILayout.Label("Water splash / frost / shield / teleport");
        GUILayout.EndArea();
    }
}
