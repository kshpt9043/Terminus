// 배경 움직임 연결: Tools/BackdropGallery/anim_export.txt 를 읽어 모든 배경 에셋의 BaseOverlays / PropAnimations / Spawns 를 다시 채움
// 줄 형식: O|이름|베이스|x|y|fps|프레임;.. (베이스 조각)  P|이름|fps|프레임;.. (오브젝트)  G|이름|베이스|x|y|pulse|beatMin|beatMax (빛 조각)  S|배경|OnlyBase|종류|x0,y0,x1,y1|r,g,b|개수|최소,최대 (무작위 생성)
// 메뉴 Terminus/Art/Connect Backdrop Animations, 에디터 없이: Unity.exe -batchmode -projectPath . -executeMethod Terminus.EditorTools.BackdropAnimConnect.Connect -quit
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Terminus.Art;
using UnityEditor;
using UnityEngine;

namespace Terminus.EditorTools
{
    public static class BackdropAnimConnect
    {
        const string A = "Assets/Terminus/Art/Backgrounds/";
        const string ListPath = "Tools/BackdropGallery/anim_export.txt";

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static SpriteFlipbook MakeFb(string path, string[] frames, float fps)
        {
            var fb = AssetDatabase.LoadAssetAtPath<SpriteFlipbook>(path);
            bool isNew = fb == null;
            if (isNew) fb = ScriptableObject.CreateInstance<SpriteFlipbook>();
            fb.Frames = Array.ConvertAll(frames, f => AssetDatabase.LoadAssetAtPath<Sprite>(A + f));
            fb.FramesPerSecond = fps;
            if (isNew) AssetDatabase.CreateAsset(fb, path); else EditorUtility.SetDirty(fb);
            return fb;
        }

        static int BaseIndex(StageBackdrop b, Sprite s)
        {
            if (s == null) return -1;
            if (b.Base == s) return 1;
            if (b.BaseAlternates != null) { int k = Array.IndexOf(b.BaseAlternates, s); if (k >= 0) return k + 2; }
            return -1;
        }

        [MenuItem("Terminus/Art/Connect Backdrop Animations")]
        public static void Connect()
        {
            AssetDatabase.Refresh();
            var all = Resources.LoadAll<StageBackdrop>(StageBackdrop.ResourceFolder);
            foreach (var b in all)
            {
                b.BaseOverlays = new List<StageBackdrop.BaseOverlay>();
                b.PropAnimations = new SpriteFlipbook[0];
                b.Spawns = new List<StageBackdrop.Spawn>();
                // 점광원 일렁임: 은광산은 반짝이게, 불이 있는 테마는 조금 세게
                b.GlowFlicker = b.name == "slime_guardian_metal" ? 0.35f : b.name.StartsWith("lava") || b.name.StartsWith("lizard") ? 0.25f : 0.15f;
                EditorUtility.SetDirty(b);
            }

            var fx = new Dictionary<string, SpriteFlipbook>();
            foreach (var kind in new[] { "bubble", "twinkle", "ripple" })
            {
                var frames = new List<string>();
                for (int i = 0; File.Exists(A + "fx/" + kind + "_" + i.ToString("00") + ".png"); ++i) frames.Add("fx/" + kind + "_" + i.ToString("00") + ".png");
                fx[kind] = MakeFb(A + "fx/FB_" + kind + ".asset", frames.ToArray(), 12f);
            }

            int missing = 0, n = 0;
            foreach (var line in File.ReadAllLines(ListPath))
            {
                var c = line.Split('|');
                if (c[0] == "O" || c[0] == "G")
                {
                    string name = c[1], basePath = c[2], folder = basePath.Split('/')[0];
                    var fb = c[0] == "O"
                        ? MakeFb(A + folder + "/anim/FB_" + name + ".asset", c[6].Split(';'), F(c[5]))
                        : MakeFb(A + folder + "/anim/FB_" + name + ".asset", new[] { folder + "/anim/" + name + ".png" }, 1f);
                    foreach (var f in fb.Frames) if (f == null) missing++;
                    var bs = AssetDatabase.LoadAssetAtPath<Sprite>(A + basePath + ".png");
                    foreach (var b in all)
                    {
                        int idx = BaseIndex(b, bs);
                        if (idx < 0) continue;
                        var ov = new StageBackdrop.BaseOverlay { OnlyBase = idx, Pixel = new Vector2Int(int.Parse(c[3]), int.Parse(c[4])), Flipbook = fb };
                        if (c[0] == "G") { ov.Pulse = F(c[5]); ov.BeatInterval = new Vector2(F(c[6]), F(c[7])); }
                        b.BaseOverlays.Add(ov); n++;
                    }
                }
                else if (c[0] == "P")
                {
                    var frames = c[3].Split(';');
                    var fb = MakeFb(A + frames[0].Split('/')[0] + "/anim/FB_" + c[1] + ".asset", frames, F(c[2]));
                    foreach (var f in fb.Frames) if (f == null) missing++;
                    foreach (var b in all)
                    {
                        bool uses = false;
                        foreach (var pr in b.Props)
                            if (pr.Sprite != null && pr.Sprite == fb.Frames[0] || pr.Alternates != null && Array.IndexOf(pr.Alternates, fb.Frames[0]) >= 0) uses = true;
                        if (!uses) continue;
                        var list = new List<SpriteFlipbook>(b.PropAnimations) { fb };
                        b.PropAnimations = list.ToArray(); n++;
                    }
                }
                else if (c[0] == "S")
                {
                    var b = Array.Find(all, x => x.name == c[1]);
                    if (b == null) { missing++; continue; }
                    var r = c[4].Split(','); var col = c[5].Split(','); var iv = c[7].Split(',');
                    b.Spawns.Add(new StageBackdrop.Spawn
                    {
                        OnlyBase = int.Parse(c[2]),
                        PixelMin = new Vector2Int(int.Parse(r[0]), int.Parse(r[1])), PixelMax = new Vector2Int(int.Parse(r[2]), int.Parse(r[3])),
                        Flipbook = fx[c[3]], Color = new Color(F(col[0]), F(col[1]), F(col[2]), 1f),
                        Count = int.Parse(c[6]), Interval = new Vector2(F(iv[0]), F(iv[1])),
                    });
                    n++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[BackdropAnimConnect] connected " + n + ", missing " + missing);
        }
    }
}
