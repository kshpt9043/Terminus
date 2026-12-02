// 픽셀 UI (2026-12-02): 갈무리 크기 맞추기, 패널 정수 배율, 글꼴 에셋 연결
using NUnit.Framework;
using Terminus.UI;
using Terminus.UI.Common;
using UnityEditor;
using UnityEngine.TextCore.Text;

namespace Terminus.Tests
{
    public class PixelUiTests
    {
        [TestCase(10, 10)]
        [TestCase(11, 12)]   // 같은 거리면 큰 쪽
        [TestCase(13, 12)]
        [TestCase(15, 12)]
        [TestCase(16, 20)]   // 본문
        [TestCase(17, 20)]
        [TestCase(22, 24)]
        [TestCase(27, 30)]
        [TestCase(40, 40)]
        public void Snap_GoesToNearestCrispSize(int size, int expected) => Assert.AreEqual(expected, UiFont.Snap(size));

        [TestCase(12, UiFont.G11)]
        [TestCase(24, UiFont.G11)]
        [TestCase(10, UiFont.G9)]
        [TestCase(20, UiFont.G9)]
        [TestCase(40, UiFont.G9)]
        [TestCase(8, UiFont.G7)]
        public void FaceClass_MatchesGalmuriGrid(int crisp, string face) => Assert.AreEqual(face, UiFont.FaceClass(crisp));

        [TestCase(720, 2f / 3f)]
        [TestCase(900, 2f / 3f)]
        [TestCase(1080, 1f)]
        [TestCase(1440, 4f / 3f)]
        [TestCase(2160, 2f)]
        [TestCase(300, 1f / 3f)]
        public void PixelScale_IsWholeDesignPixels(int height, float expected) => Assert.AreEqual(expected, UIRoot.PixelScale(height), 1e-5f);

        [TestCase("Galmuri11_Raster")]
        [TestCase("Galmuri11Bold_Raster")]
        [TestCase("Galmuri9_Raster")]
        [TestCase("Galmuri7_Raster")]
        public void GalmuriFontAsset_Exists(string name) =>
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/Terminus/UI/Fonts/" + name + ".asset"),
                name + " 없음 (메뉴 Terminus/Setup/Build Pixel Fonts)");
    }
}
