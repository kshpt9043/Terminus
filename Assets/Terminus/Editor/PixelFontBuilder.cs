// 갈무리 픽셀 글꼴 -> UI Toolkit FontAsset (RASTER_HINTED, 점 필터). USS 는 이 .asset 들을 가리킴
//  - TTF 를 USS 에 바로 쓰면 SDF 로 만들어져 픽셀 모서리가 뭉개짐
//  - 갈무리는 크기마다 그린 비트맵 글꼴: 11 = 12px, 9 = 10px, 7 = 8px 를 샘플 크기로 (정수 배에서만 또렷, UiFont 참고)
//  - 한글 11172자는 동적으로 채움 (멀티 아틀라스). 빠진 글자는 Bold -> Galmuri11 -> Noto 순으로 찾음
//  - 배치: Unity.exe -batchmode -quit -projectPath . -executeMethod Terminus.EditorTools.PixelFontBuilder.Build
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;

namespace Terminus.EditorTools
{
    public static class PixelFontBuilder
    {
        const string Dir = "Assets/Terminus/UI/Fonts/";

        [MenuItem("Terminus/Setup/Build Pixel Fonts")]
        public static void Build()
        {
            var noto = Make("NotoSansKR-Regular", "NotoSansKR_Fallback", 48, GlyphRenderMode.SDFAA, 6);
            // 여백 4: 1080p 미만에선 아틀라스를 Bilinear 로 줄여 그림 (UIRoot) -> 여백 1 이면 옆 글자 가장자리가 점선처럼 비침
            var g11 = Make("Galmuri11", "Galmuri11_Raster", 12, GlyphRenderMode.RASTER_HINTED, 4);
            var g11b = Make("Galmuri11-Bold", "Galmuri11Bold_Raster", 12, GlyphRenderMode.RASTER_HINTED, 4);
            var g9 = Make("Galmuri9", "Galmuri9_Raster", 10, GlyphRenderMode.RASTER_HINTED, 4);
            var g7 = Make("Galmuri7", "Galmuri7_Raster", 8, GlyphRenderMode.RASTER_HINTED, 4);

            SetFallback(g11, noto);
            SetFallback(g11b, g11, noto);
            SetFallback(g9, g11, noto);
            SetFallback(g7, g9, noto);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // USS 는 임포트할 때 글꼴 참조를 묶어 둠. 글꼴보다 먼저 임포트된 USS 는 참조가 빈 채로 남아
            // 빌드에서 "Missing font asset reference" -> 글꼴을 만든 뒤 USS 를 강제로 다시 임포트
            int reimported = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:StyleSheet", new[] { "Assets/Terminus/UI" }))
            {
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
                reimported++;
            }
            Debug.Log($"[PixelFontBuilder] 갈무리 FontAsset 5개 만듦: {Dir} (USS {reimported}개 다시 임포트)");
        }

        static FontAsset Make(string ttf, string outName, int samplingSize, GlyphRenderMode mode, int padding)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(Dir + ttf + ".ttf");
            if (font == null)
            {
                Debug.LogError("[PixelFontBuilder] TTF 없음: " + Dir + ttf + ".ttf");
                return null;
            }

            string path = Dir + outName + ".asset";
            AssetDatabase.DeleteAsset(path);

            var fa = FontAsset.CreateFontAsset(font, samplingSize, padding, mode, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = outName;
            AssetDatabase.CreateAsset(fa, path);

            bool raster = mode == GlyphRenderMode.RASTER || mode == GlyphRenderMode.RASTER_HINTED;
            foreach (var tex in fa.atlasTextures)
            {
                if (tex == null) continue;
                tex.name = outName + " Atlas";
                tex.filterMode = raster ? FilterMode.Point : FilterMode.Bilinear;
                AssetDatabase.AddObjectToAsset(tex, fa);
            }
            if (fa.material != null)
            {
                fa.material.name = outName + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            }
            EditorUtility.SetDirty(fa);
            return fa;
        }

        static void SetFallback(FontAsset target, params FontAsset[] fallbacks)
        {
            if (target == null) return;
            var list = new List<FontAsset>();
            foreach (var f in fallbacks) if (f != null) list.Add(f);
            target.fallbackFontAssetTable = list;
            EditorUtility.SetDirty(target);
        }
    }
}
