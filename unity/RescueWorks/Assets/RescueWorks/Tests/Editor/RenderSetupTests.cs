using System.IO;
using NUnit.Framework;
using RescueWorks.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RescueWorks.Tests
{
    /// <summary>
    /// Project-side rendering configuration that only shows up in a player build: the URP
    /// variant policy behind the empty-level bug on the web, and the page shell the build ships.
    /// </summary>
    public class RenderSetupTests
    {
        [Test]
        public void Render_AllRendererDataAssetsKeepShadowsOffVariants()
        {
            int kept = ProjectSetup.KeepShadowOffVariants();
            string[] guids = AssetDatabase.FindAssets("t:ScriptableRendererData");
            Assert.Greater(guids.Length, 0, "the project has URP renderer data assets");
            Assert.IsNull(ShadowOffVariants.LastError, "the URP fields that control the off variants were found");
            Assert.AreEqual(guids.Length, kept, "every renderer data asset keeps the off variants");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                Assert.IsTrue(ShadowOffVariants.IsKept(data), path);
            }
        }

        [Test]
        public void Render_WebTemplateFillsThePageAndHasNoFullscreenButton()
        {
            ProjectSetup.ApplyWebGlSettings(true);
            Assert.AreEqual("PROJECT:" + ProjectSetup.WebTemplateName, PlayerSettings.WebGL.template, "the build uses the project's page shell");
            string html = File.ReadAllText(Path.Combine(Application.dataPath, "WebGLTemplates", ProjectSetup.WebTemplateName, "index.html"));
            StringAssert.Contains("width: 100%; height: 100%", html, "the canvas fills the portal's iframe");
            StringAssert.Contains("devicePixelRatio", html, "render resolution is capped on high-DPI displays");
            StringAssert.DoesNotContain("fullscreen", html.ToLowerInvariant(), "CrazyGames does not allow a fullscreen button in the game");
            StringAssert.DoesNotContain("alert(", html, "start-up errors are shown in the page, not in a modal dialog");
            Assert.AreEqual(WebGLCompressionFormat.Brotli, PlayerSettings.WebGL.compressionFormat, "CrazyGames only takes Brotli or Gzip builds");
            Assert.IsFalse(PlayerSettings.SplashScreen.show, "no engine splash in front of the game");
        }
    }
}
