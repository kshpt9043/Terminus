// Assets/Terminus/Art 아래 PNG 는 픽셀아트 스프라이트로 임포트
// 언리얼 설정과 같은 뜻: Filter=Nearest, 압축 없음, 밉맵 없음 (PixelLab/PIPELINE.md 4단계)
using UnityEditor;
using UnityEngine;

namespace Terminus.Art.EditorTools
{
    public sealed class PixelArtImportSettings : AssetPostprocessor
    {
        public const string ArtRoot = "Assets/Terminus/Art/";
        // 유물 / 스킬 아이콘. 이름으로 찾아야 해서 Resources 아래 (GameIcons)
        public const string IconRoot = "Assets/Terminus/Resources/Icons/";

        // 64px 몬스터 = 1 유닛. 보스(128px)는 2 유닛
        public const float PixelsPerUnit = 64f;

        // 언리얼 UI 텍스처 (육각 버튼 판 / 지도 종이 / 전투 띠 / 배경). 픽셀아트가 아니라 부드러운 필터
        public const string UiTextureRoot = "Assets/Terminus/Resources/UI/Textures/";

        // 새 픽셀아트 UI (세력 심볼 / 깃발 / 프레임). UiTextures.Load("UI/Pixel/...") 로 읽음
        public const string PixelUiRoot = "Assets/Terminus/Resources/UI/Pixel/";

        // 지도 화면 텍스처는 픽셀 그림 (2026-12-02: 종이 / X / 링 / 동그라미를 2배 기준으로 픽셀화, 방 아이콘은 원래 32px 픽셀).
        // 빛 효과(Glow / SoftDot / Vignette)만 부드럽게
        public const string MapTextureRoot = UiTextureRoot + "UI/Textures/Map/";

        public static bool IsPixelMapTexture(string path) =>
            (path.StartsWith(MapTextureRoot)
             && !path.Contains("T_Map_Glow") && !path.Contains("T_Map_SoftDot") && !path.Contains("T_Map_Vignette"))
            || path.Contains("/Combat/T_Orb_");   // 에너지 구슬 = 9x9 픽셀 보석 (2026-12-03)

        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith(PixelUiRoot))
            {
                var px = (TextureImporter)assetImporter;
                px.textureType = TextureImporterType.Sprite;
                px.spriteImportMode = SpriteImportMode.Single;
                px.filterMode = FilterMode.Point;
                px.textureCompression = TextureImporterCompression.Uncompressed;
                px.mipmapEnabled = false;
                px.alphaIsTransparency = true;
                px.wrapMode = TextureWrapMode.Clamp;
                px.npotScale = TextureImporterNPOTScale.None;
                return;
            }
            if (assetPath.StartsWith(UiTextureRoot))
            {
                var ui = (TextureImporter)assetImporter;
                ui.textureType = TextureImporterType.Sprite;
                ui.spriteImportMode = SpriteImportMode.Single;
                ui.filterMode = IsPixelMapTexture(assetPath) ? FilterMode.Point : FilterMode.Bilinear;
                ui.textureCompression = TextureImporterCompression.Uncompressed;
                ui.mipmapEnabled = false;
                ui.alphaIsTransparency = true;
                ui.wrapMode = TextureWrapMode.Clamp;
                ui.npotScale = TextureImporterNPOTScale.None;
                return;
            }
            if (!assetPath.StartsWith(ArtRoot) && !assetPath.StartsWith(IconRoot)) return;

            var importer = (TextureImporter)assetImporter;
            // guid 만 적은 .meta 로 들어온 PNG 가 Cubemap 으로 잡힌 적이 있어 2D 로 못박음
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            importer.SetTextureSettings(settings);
        }
    }
}
