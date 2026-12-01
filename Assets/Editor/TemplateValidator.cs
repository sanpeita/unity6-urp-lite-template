using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sanpeita.Tools
{
    /// <summary>
    /// URP Lite テンプレートの自己検証。バッチから叩く:
    /// Unity.exe -batchmode -nographics -quit -projectPath &lt;path&gt; -executeMethod Sanpeita.Tools.TemplateValidator.RunBatch
    /// 1項目1行で [TemplateValidator] PASS/FAIL を出す。失敗があれば終了コード 1。
    /// </summary>
    public static class TemplateValidator
    {
        const string Tag = "[TemplateValidator]";
        static int s_fail;

        static void Check(string name, bool ok, string detail)
        {
            if (!ok) s_fail++;
            Debug.Log(string.Format("{0} {1} {2}: {3}", Tag, ok ? "PASS" : "FAIL", name, detail));
        }

        static SerializedObject Serialized(string assetPath)
        {
            var obj = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (obj == null || obj.Length == 0) return null;
            return new SerializedObject(obj[0]);
        }

        // ProjectSettings/*.asset は fileID 0 が別オブジェクトのことがある（QualitySettings は RP アセットが先頭）
        static SerializedObject Serialized<T>(string assetPath) where T : UnityEngine.Object
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(assetPath))
                if (o is T) return new SerializedObject(o);
            return null;
        }

        static int Int(SerializedObject so, string prop, int fallback = -1)
        {
            var p = so.FindProperty(prop);
            return p == null ? fallback : p.intValue;
        }

        static float Float(SerializedObject so, string prop, float fallback = -1f)
        {
            var p = so.FindProperty(prop);
            return p == null ? fallback : p.floatValue;
        }

        [MenuItem("Tools/URP Lite Template/Validate")]
        public static void Run()
        {
            s_fail = 0;
            AssetDatabase.Refresh();

            // 1) 入力 / 色空間 / 既定パイプライン
            var ps = Serialized("ProjectSettings/ProjectSettings.asset");
            int inputHandler = ps != null ? Int(ps, "activeInputHandler") : -1;
            Check("input-both", inputHandler == 2, "activeInputHandler=" + inputHandler + " (期待 2)");
            Check("color-linear", PlayerSettings.colorSpace == ColorSpace.Linear, "colorSpace=" + PlayerSettings.colorSpace);

            var gs = Serialized("ProjectSettings/GraphicsSettings.asset");
            var defaultRp = gs != null ? gs.FindProperty("m_CustomRenderPipeline") : null;
            Check("default-pipeline",
                defaultRp != null && defaultRp.objectReferenceValue is UniversalRenderPipelineAsset,
                defaultRp == null ? "property not found"
                    : (defaultRp.objectReferenceValue == null ? "null" : defaultRp.objectReferenceValue.name));

            // 2) PC アセットが軽量値か
            var pc = Serialized("Assets/Settings/PC_RPAsset.asset");
            if (pc == null) Check("pc-asset", false, "PC_RPAsset.asset が読めない");
            else
            {
                Check("pc-hdr-off", Int(pc, "m_SupportsHDR") == 0, "m_SupportsHDR=" + Int(pc, "m_SupportsHDR"));
                Check("pc-msaa2", Int(pc, "m_MSAA") == 2, "m_MSAA=" + Int(pc, "m_MSAA"));
                Check("pc-depth-off", Int(pc, "m_RequireDepthTexture") == 0, "m_RequireDepthTexture=" + Int(pc, "m_RequireDepthTexture"));
                Check("pc-opaque-off", Int(pc, "m_RequireOpaqueTexture") == 0, "m_RequireOpaqueTexture=" + Int(pc, "m_RequireOpaqueTexture"));
                Check("pc-addlight-shadow-off", Int(pc, "m_AdditionalLightShadowsSupported") == 0, "m_AdditionalLightShadowsSupported=" + Int(pc, "m_AdditionalLightShadowsSupported"));
                Check("pc-softshadow-off", Int(pc, "m_SoftShadowsSupported") == 0, "m_SoftShadowsSupported=" + Int(pc, "m_SoftShadowsSupported"));
                Check("pc-cascade2", Int(pc, "m_ShadowCascadeCount") == 2, "m_ShadowCascadeCount=" + Int(pc, "m_ShadowCascadeCount"));
                Check("pc-shadowdist40", Mathf.Approximately(Float(pc, "m_ShadowDistance"), 40f), "m_ShadowDistance=" + Float(pc, "m_ShadowDistance"));
                Check("pc-batching", Int(pc, "m_SupportsDynamicBatching") == 1 && Int(pc, "m_UseSRPBatcher") == 1,
                    "dynamic=" + Int(pc, "m_SupportsDynamicBatching") + " srp=" + Int(pc, "m_UseSRPBatcher"));
            }

            // 3) Mobile は追加ライトが死んでいないこと
            var mob = Serialized("Assets/Settings/Mobile_RPAsset.asset");
            if (mob == null) Check("mobile-asset", false, "Mobile_RPAsset.asset が読めない");
            else
                Check("mobile-addlight-on", Int(mob, "m_AdditionalLightsRenderingMode") != 0,
                    "m_AdditionalLightsRenderingMode=" + Int(mob, "m_AdditionalLightsRenderingMode") + " (0=無効は不可)");

            // 4) レンダラ機能（SSAO 等）が空
            foreach (var renderer in new[] { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" })
            {
                var so = Serialized(renderer);
                var arr = so != null ? so.FindProperty("m_RendererFeatures") : null;
                int n = arr == null ? -1 : arr.arraySize;
                Check("renderer-features-empty:" + Path.GetFileNameWithoutExtension(renderer), n == 0, "features=" + n);
            }

            // 5) Quality 段に PC と Mobile、Standalone 既定は PC
            var names = QualitySettings.names;
            int pcIdx = Array.IndexOf(names, "PC");
            int mobIdx = Array.IndexOf(names, "Mobile");
            Check("quality-has-pc", pcIdx >= 0, "levels=[" + string.Join(", ", names) + "]");
            Check("quality-has-mobile", mobIdx >= 0, "levels=[" + string.Join(", ", names) + "]");
            // QualitySettings.asset は LoadAllAssetsAtPath で本体が返らないことがあるので YAML を直読みする
            int dflt = -1;
            var qtext = File.ReadAllText("ProjectSettings/QualitySettings.asset");
            var mm = System.Text.RegularExpressions.Regex.Match(qtext, @"^\s*Standalone:\s*(\d+)", System.Text.RegularExpressions.RegexOptions.Multiline);
            if (mm.Success) dflt = int.Parse(mm.Groups[1].Value);
            Check("quality-default-standalone-pc", dflt == pcIdx && pcIdx >= 0, "Standalone=" + dflt + " PC=" + pcIdx);

            // 6) Volume の重いポストが無効
            foreach (var vp in new[] { "Assets/Settings/DefaultVolumeProfile.asset", "Assets/Settings/SampleSceneProfile.asset" })
            {
                var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(vp);
                if (profile == null) { Check("volume-load:" + Path.GetFileNameWithoutExtension(vp), false, "not found"); continue; }
                bool bloomOn = false;
                foreach (var c in profile.components)
                    if (c is UnityEngine.Rendering.Universal.Bloom && c.active) bloomOn = true;
                Check("volume-bloom-off:" + Path.GetFileNameWithoutExtension(vp), !bloomOn, "bloomActive=" + bloomOn);
            }

            // 7) C# は UTF-8 BOM / Assets に非ASCIIパス無し
            var utf8Strict = new UTF8Encoding(false, true);
            int csCount = 0, bomMissing = 0, badUtf8 = 0;
            var nonAscii = new List<string>();
            foreach (var path in Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories))
            {
                csCount++;
                var bytes = File.ReadAllBytes(path);
                if (bytes.Length < 3 || bytes[0] != 0xEF || bytes[1] != 0xBB || bytes[2] != 0xBF) bomMissing++;
                try { utf8Strict.GetString(bytes, 0, bytes.Length); } catch { badUtf8++; }
            }
            Check("cs-utf8-bom", bomMissing == 0, csCount + " files, BOM欠落=" + bomMissing + " 不正UTF8=" + badUtf8);
            foreach (var path in Directory.GetDirectories("Assets", "*", SearchOption.AllDirectories))
                foreach (var ch in Path.GetFileName(path)) if (ch > 127) nonAscii.Add(path);
            foreach (var path in Directory.GetFiles("Assets", "*", SearchOption.AllDirectories))
                foreach (var ch in Path.GetFileName(path)) if (ch > 127) { nonAscii.Add(path); break; }
            Check("asset-paths-ascii", nonAscii.Count == 0, "非ASCII=" + nonAscii.Count);

            Debug.Log(string.Format("{0} RESULT {1} (fail={2})", Tag, s_fail == 0 ? "ALL PASS" : "FAILED", s_fail));
        }

        public static void RunBatch()
        {
            Run();
            EditorApplication.Exit(s_fail == 0 ? 0 : 1);
        }
    }
}
