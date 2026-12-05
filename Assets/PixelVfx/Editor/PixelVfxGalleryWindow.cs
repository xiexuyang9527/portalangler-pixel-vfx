using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace PortalAngler.PixelVfx.Editor
{
    internal sealed class PixelVfxGalleryWindow : EditorWindow
    {
        private static readonly PixelVfxPresetId[] Presets = (PixelVfxPresetId[])Enum.GetValues(typeof(PixelVfxPresetId));
        private static readonly string[] Layers = Enum.GetNames(typeof(PixelVfxLayer));
        private static readonly string[] Api = typeof(PixelVfxLibrary).GetMethods(BindingFlags.Static | BindingFlags.Public)
            .Where(m => m.Name.StartsWith("Emit", StringComparison.Ordinal)).OrderBy(m => m.Name)
            .Select(m => m.Name + "(" + string.Join(", ", m.GetParameters().Select(Describe)) + ")").ToArray();
        private Texture2D atlas;
        private PixelVfxPresetId selected;
        private Vector2 scroll;
        private bool showApi;
        private float scale = 1f, nextAt;
        private int sequence = -1;
        private Vector3 origin, direction;

        [MenuItem("PortalAngler/Chunky Pixel VFX Gallery")]
        private static void Open() => GetWindow<PixelVfxGalleryWindow>("Chunky Pixel VFX");

        private static string Describe(ParameterInfo p)
        {
            Type t = Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType;
            string type = t == typeof(float) ? "float" : t == typeof(int) ? "int" : t == typeof(bool) ? "bool" : t.Name;
            if (t != p.ParameterType) type += "?";
            string signature = type + " " + p.Name;
            if (!p.HasDefaultValue) return signature;
            string value = p.DefaultValue switch
            {
                null => "null",
                bool b => b ? "true" : "false",
                _ => Convert.ToString(p.DefaultValue, System.Globalization.CultureInfo.InvariantCulture)
            };
            return signature + " = " + value;
        }

        private void OnEnable()
        {
            minSize = new Vector2(430f, 340f);
            atlas = Resources.Load<Texture2D>("PixelVfx/ChunkyPixelVfxAtlas");
            EditorApplication.update += Advance;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Advance;
            sequence = -1;
        }

        private void OnGUI()
        {
            selected = (PixelVfxPresetId)EditorGUILayout.EnumPopup("预设", selected);
            scale = EditorGUILayout.Slider("倍率", scale, .25f, 4f);
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || EditorApplication.isPaused))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("试播选中预设")) { sequence = -1; Locate(); Play(selected); }
                if (GUILayout.Button("依次试播全部 " + Presets.Length + " 项")) { Locate(); sequence = 0; nextAt = Time.time; }
                if (sequence >= 0 && GUILayout.Button("停止", GUILayout.Width(52))) sequence = -1;
            }
            if (!EditorApplication.isPlaying) EditorGUILayout.HelpBox("进入 Play Mode 后可在主摄像机前方试播。", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            showApi = EditorGUILayout.Foldout(showApi, "PixelVfxLibrary API 速查", true);
            if (showApi)
            {
                foreach (string api in Api) GUILayout.Label(api, EditorStyles.wordWrappedMiniLabel);
                GUILayout.Label("BeamMaterial   ·   Material", EditorStyles.miniLabel);
            }
            if (!atlas) EditorGUILayout.HelpBox("未找到 ChunkyPixelVfxAtlas.png", MessageType.Warning);
            else for (int i = 0; i < Layers.Length; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(i.ToString("00") + "   " + Layers[i], GUILayout.Width(136));
                    Rect rect = GUILayoutUtility.GetRect(192, 48, GUILayout.ExpandWidth(false));
                    EditorGUI.DrawRect(rect, new Color(.10f,.13f,.17f));
                    GUI.DrawTextureWithTexCoords(rect, atlas, new Rect(0f, (Layers.Length-1-i)/(float)Layers.Length,
                        1f, 1f/Layers.Length), true);
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void Locate()
        {
            Camera camera = Camera.main;
            if (!camera && SceneView.lastActiveSceneView) camera = SceneView.lastActiveSceneView.camera;
            direction = camera ? camera.transform.forward : Vector3.forward;
            origin = camera ? camera.transform.position + direction*8f : Vector3.up;
        }

        private void Play(PixelVfxPresetId id) => PixelVfxLibrary.EmitPreset(id, origin, direction, scale);

        private void Advance()
        {
            if (sequence < 0) return;
            if (!EditorApplication.isPlaying) { sequence = -1; return; }
            if (EditorApplication.isPaused || Time.time < nextAt) return;
            selected = Presets[sequence++];
            Play(selected);
            if (sequence == Presets.Length) sequence = -1;
            nextAt = Time.time + 1.15f;
            Repaint();
        }
    }
}
