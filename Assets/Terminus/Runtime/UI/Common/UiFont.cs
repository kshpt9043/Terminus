// 갈무리 글꼴 크기 맞추기 (UI 픽셀 템플릿, 2026-12-02 결정)
//  - 갈무리는 비트맵 글꼴이라 11 = 12px, 9 = 10px, 7 = 8px 의 정수 배에서만 또렷함
//  - 원래 크기에서 가장 가까운 또렷한 크기로 옮기고(같은 거리면 큰 쪽), 그 크기의 글꼴 클래스를 붙임
//    gf-11 (12 / 24 / 36 / 48 / 60), gf-9 (10 / 20 / 30 / 40), gf-7 (8). 글꼴 파일은 Theme/Terminus.uss 가 정함
//  - 굵게(t-bold)는 gf-11 에서만 Galmuri11 Bold. 다른 크기는 굵은 갈무리가 없어서 보통 글꼴
//  - 1080p(배율 1) 기준. 720p(0.667) 에서는 정수 배가 아니라 조금 뭉개짐
using UnityEngine.UIElements;

namespace Terminus.UI.Common
{
    public static class UiFont
    {
        static readonly int[] Crisp = { 8, 10, 12, 20, 24, 30, 36, 40, 48, 60 };

        public const string G11 = "gf-11";
        public const string G9 = "gf-9";
        public const string G7 = "gf-7";

        /// <summary>가장 가까운 또렷한 크기 (같은 거리면 큰 쪽)</summary>
        public static int Snap(float size)
        {
            int best = Crisp[0];
            float bestDist = float.MaxValue;
            foreach (int c in Crisp)
            {
                float d = System.Math.Abs(c - size);
                if (d < bestDist || (d == bestDist && c > best))
                {
                    best = c;
                    bestDist = d;
                }
            }
            return best;
        }

        /// <summary>또렷한 크기에 맞는 글꼴 클래스</summary>
        public static string FaceClass(int crisp) =>
            crisp % 12 == 0 ? G11 : crisp % 10 == 0 ? G9 : G7;

        /// <summary>글자 크기를 또렷한 크기로 바꾸고 글꼴 클래스를 붙임. style.fontSize 대신 이걸 씀</summary>
        public static void Apply(VisualElement e, float size)
        {
            if (e == null) return;
            int crisp = Snap(size);
            e.style.fontSize = crisp;
            string face = FaceClass(crisp);
            e.EnableInClassList(G11, face == G11);
            e.EnableInClassList(G9, face == G9);
            e.EnableInClassList(G7, face == G7);
        }
    }
}
