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
        [TestCase(700, 2f / 3f)]       // 720 바로 아래도 0.333 으로 안 떨어짐 (글자 사라짐 방지)
        [TestCase(900, 900f / 1080f)]  // 1080 미만은 화면에 맞춰 부드럽게
        [TestCase(1080, 1f)]
        [TestCase(1200, 1f)]
        [TestCase(1440, 4f / 3f)]
        [TestCase(2160, 2f)]
        [TestCase(300, 2f / 3f)]
        public void PixelScale_IsWholeDesignPixels(int height, float expected) => Assert.AreEqual(expected, UIRoot.PixelScale(height), 1e-5f);

        [Test]
        public void EdgeFrame_HasNotchedCornersAndEdgeColor()
        {
            var edge = new UnityEngine.Color32(201, 164, 92, 255);
            var tex = UiStyle.EdgeFrame(edge);
            Assert.AreEqual(6, tex.width);
            Assert.AreEqual(0, ((UnityEngine.Color32)tex.GetPixel(0, 0)).a, "꼭짓점은 비움");
            Assert.AreEqual(edge, (UnityEngine.Color32)tex.GetPixel(0, 2), "왼쪽 변 = 테두리색");
            Assert.AreEqual(0, ((UnityEngine.Color32)tex.GetPixel(2, 2)).a, "가운데는 투명 (바탕색이 칠함)");
            Assert.AreSame(tex, UiStyle.EdgeFrame(edge), "같은 색은 캐시");
        }

        [TestCase("Galmuri11_Raster")]
        [TestCase("Galmuri11Bold_Raster")]
        [TestCase("Galmuri9_Raster")]
        [TestCase("Galmuri7_Raster")]
        public void GalmuriFontAsset_Exists(string name) =>
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/Terminus/UI/Fonts/" + name + ".asset"),
                name + " 없음 (메뉴 Terminus/Setup/Build Pixel Fonts)");
    }
}
