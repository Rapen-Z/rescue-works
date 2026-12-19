using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RescueWorks
{
    /// <summary>
    /// Makes URP keep its "shadows off" shader variants and lets the shadow keywords go off
    /// when nothing casts a shadow.
    ///
    /// URP 17.3 drops those variants from every build and then forces the shadow keywords on,
    /// relying on a default shadow texture for lights that cast none. Lit shaders read that
    /// texture through a comparison sampler, and what reaches the sampler in a Web player is
    /// a colour texture (measured in Chrome: 16x16 SRGB8_ALPHA8). The browser then rejects every
    /// URP Lit draw ("Mismatch between texture format and sampler type") and the level renders
    /// empty.
    ///
    /// URP's own way out is <c>SetupForEmptyRendering</c>: it returns early when the renderer
    /// keeps the off variants, the keywords stay off and the shaders run the variant without
    /// the comparison sampler. The two flags behind it are non-serialized internal fields,
    /// so they are set by reflection, once in the Editor before a build (they decide which
    /// variants are stripped) and once at startup in the player (they decide the keywords).
    /// </summary>
    public static class ShadowOffVariants
    {
        private const string StripShadowsField = "m_StripShadowsOffVariants";
        private const string StripAdditionalLightsField = "m_StripAdditionalLightOffVariants";
        private const string RendererListField = "m_RendererDataList";
        private const string CurrentRendererProperty = "scriptableRendererData";
        private static readonly string[] Fields = { StripShadowsField, StripAdditionalLightsField };

        /// <summary>Renderer data objects switched to "keep" by the last <see cref="KeepAll"/> call.</summary>
        public static int LastKeptCount { get; private set; }

        /// <summary>Set when the URP fields could not be found (a Unity upgrade moved them); null otherwise.</summary>
        public static string LastError { get; private set; }

        /// <summary>
        /// Tells one renderer data object to keep the off variants.
        /// Returns false, and reports through <see cref="LastError"/>, when this URP version
        /// does not have the expected fields.
        /// </summary>
        public static bool Keep(ScriptableRendererData data)
        {
            if (data == null)
            {
                return false;
            }
            bool ok = true;
            foreach (string name in Fields)
            {
                FieldInfo field = FindField(data.GetType(), name);
                if (field == null || field.FieldType != typeof(bool))
                {
                    LastError = data.GetType().Name + "." + name + " is not a bool field in this URP version";
                    ok = false;
                    continue;
                }
                field.SetValue(data, false);
            }
            return ok;
        }

        /// <summary>True when the renderer keeps the off variants for both main and additional lights.</summary>
        public static bool IsKept(ScriptableRendererData data)
        {
            if (data == null)
            {
                return false;
            }
            foreach (string name in Fields)
            {
                FieldInfo field = FindField(data.GetType(), name);
                if (field == null || field.FieldType != typeof(bool) || (bool)field.GetValue(data))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Switches every given renderer data object; returns how many ended up keeping the off variants.</summary>
        public static int KeepAll(IEnumerable<ScriptableRendererData> renderers)
        {
            int kept = 0;
            var seen = new HashSet<ScriptableRendererData>();
            if (renderers != null)
            {
                foreach (ScriptableRendererData data in renderers)
                {
                    if (data != null && seen.Add(data) && Keep(data))
                    {
                        kept++;
                    }
                }
            }
            LastKeptCount = kept;
            if (LastError != null)
            {
                Debug.LogError("[Render] " + LastError + "; Web builds will render an empty level");
            }
            else if (kept == 0)
            {
                Debug.LogWarning("[Render] No URP renderer data found; shadows-off variants not kept");
            }
            else
            {
                // printed on purpose: the browser console is the only place a Web build can show this
                Debug.Log("[Render] shadows-off variants kept on " + kept + " renderer data object(s)");
            }
            return kept;
        }

        /// <summary>
        /// Switches every renderer data object that is loaded: the renderers of all quality
        /// levels' pipelines plus anything else of that type in memory.
        /// Call before the first camera renders, and again after loading content that may
        /// bring in more pipeline assets.
        /// </summary>
        public static int KeepAllLoaded()
        {
            var found = new HashSet<ScriptableRendererData>();
            foreach (ScriptableRendererData data in Resources.FindObjectsOfTypeAll<ScriptableRendererData>())
            {
                found.Add(data);
            }
            var pipelines = new List<RenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline != null)
            {
                pipelines.Add(GraphicsSettings.defaultRenderPipeline);
            }
            for (int level = 0; level < QualitySettings.names.Length; level++)
            {
                RenderPipelineAsset asset = QualitySettings.GetRenderPipelineAssetAt(level);
                if (asset != null)
                {
                    pipelines.Add(asset);
                }
            }
            foreach (RenderPipelineAsset asset in pipelines)
            {
                CollectRendererData(asset, found);
            }
            return KeepAll(found);
        }

        /// <summary>Adds the renderer data objects a pipeline asset refers to (current renderer and the full list).</summary>
        private static void CollectRendererData(RenderPipelineAsset asset, HashSet<ScriptableRendererData> into)
        {
            Type type = asset.GetType();
            PropertyInfo current = type.GetProperty(CurrentRendererProperty, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (current != null && current.PropertyType == typeof(ScriptableRendererData) && current.CanRead)
            {
                try
                {
                    if (current.GetValue(asset, null) is ScriptableRendererData data)
                    {
                        into.Add(data);
                    }
                }
                catch (Exception)
                {
                    // an index out of range here only means the asset has no usable default renderer
                }
            }
            FieldInfo list = FindField(type, RendererListField);
            if (list != null && list.GetValue(asset) is ScriptableRendererData[] renderers)
            {
                foreach (ScriptableRendererData data in renderers)
                {
                    if (data != null)
                    {
                        into.Add(data);
                    }
                }
            }
        }

        private static FieldInfo FindField(Type type, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo field = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return field;
                }
            }
            return null;
        }
    }
}
