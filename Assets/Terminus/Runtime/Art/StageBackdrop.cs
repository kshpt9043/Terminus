// 테마(와 층) 하나의 전투 배경: 베이스 한 장 + 그 위에 얹는 오브젝트 자리들 + 환경광. Resources/Visuals/Backdrops/<이름>.asset
// 자리는 화면 비율(0~1, 왼쪽 아래 0,0)로 적어 둠 -> 화면 비율이 달라도 같은 구도
// 방마다 조금씩 다르게: 자리마다 후보 그림 / 빠질 확률 / 좌우 흔들림 / 좌우 뒤집기를 방 번호 시드로 고름 (같은 방은 늘 같은 모습)
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Terminus.Art
{
    [CreateAssetMenu(menuName = "Terminus/Stage Backdrop", fileName = "BD_New")]
    public sealed class StageBackdrop : ScriptableObject
    {
        public const string ResourceFolder = "Visuals/Backdrops";

        [Serializable]
        public struct Prop
        {
            public Sprite Sprite;
            [Tooltip("방마다 Sprite 대신 고를 수 있는 같은 종류의 다른 그림")]
            public Sprite[] Alternates;
            [Tooltip("그림 발밑 가운데가 닿는 화면 비율 자리 (0~1)")]
            public Vector2 ViewPos;
            [Tooltip("뒤 -100 (베이스) ~ 앞 -1. 캐릭터는 10")]
            public int Order;
            public bool FlipX;
            [Tooltip("방마다 좌우 뒤집기를 무작위로")]
            public bool RandomFlip;
            [Tooltip("방마다 빠질 확률 (0 = 늘 나옴)")]
            [Range(0f, 1f)] public float SkipChance;
            [Tooltip("방마다 좌우로 흔들 폭 (화면 비율, 예 0.03)")]
            public float XJitter;
            [Tooltip("이 베이스일 때만 나옴: 0 = 모든 베이스, 1 = Base, 2 = BaseAlternates[0], 3 = [1] ... (베이스마다 빈자리가 달라서). 베이스를 뒤집으면 자리도 같이 뒤집힘")]
            public int OnlyBase;
            [Tooltip("그림 배율 (0 = 1). 생성한 그림이 배경에 비해 클 때 줄임")]
            public float Scale;

            [Tooltip("점광원 색. 세기가 0 이면 빛 없음. 오브젝트가 빠지면 빛도 같이 빠짐")]
            public Color GlowColor;
            public float GlowIntensity;
            [Tooltip("빛이 닿는 반경 (유닛, 화면 높이 6.4)")]
            public float GlowRadius;
            [Tooltip("발밑 자리에서 빛 가운데까지 (화면 비율). 뒤집으면 x 도 뒤집힘")]
            public Vector2 GlowOffset;
        }

        [Tooltip("몬스터 DT 의 Theme_KR 과 같은 글자 (예: 슬라임 왕국)")]
        public string ThemeName = "";

        [Tooltip("이 층에서만 (런 전체 층 번호). 0 = 이 테마의 모든 층 (따로 정한 층이 없을 때)")]
        public int Floor;

        [Tooltip("이 몬스터 전용 (DT_Monster 행 이름, 예: mon_metalslime). 구역에 이 몬스터가 있으면 층 배경 대신 이것. 비우면 일반 배경")]
        public string MonsterRow = "";

        [Tooltip("하늘 / 원경 / 땅까지 그린 바탕. 화면 높이에 맞춰 늘림")]
        public Sprite Base;

        [Tooltip("방마다 Base 대신 고를 수 있는 다른 베이스 (같은 크기, 같은 BaseGroundLine 으로 그린 것)")]
        public Sprite[] BaseAlternates;
        [Tooltip("방마다 베이스 좌우 뒤집기를 무작위로")]
        public bool BaseRandomFlip;

        [Tooltip("베이스 그림에서 발 딛는 바닥 줄 (위에서 픽셀). 0 이면 화면 가운데에 맞춤, 아니면 이 줄이 캐릭터 발 높이에 오게 올리고 내림")]
        public float BaseGroundLine;

        public List<Prop> Props = new List<Prop>();

        [Header("환경광 (Light2D)")]
        [Tooltip("배경 레이어 전체에 까는 빛 (분위기)")]
        public Color AmbientColor = Color.white;
        public float AmbientIntensity = 1f;
        [Tooltip("방마다 배경 빛 세기를 ± 이만큼 흔듦 (예 0.1)")]
        public float AmbientIntensityJitter;
        [Tooltip("방마다 배경 빛 색을 이 색 쪽으로 0~100% 섞음 (알파 0 = 안 씀). 예: 더 푸른 밤 / 더 따뜻한 빛")]
        public Color AmbientTintVariant;
        [Tooltip("캐릭터 / 몬스터에 까는 빛. 배경보다 밝게 둬야 잘 보임")]
        public Color ActorLightColor = Color.white;
        public float ActorLightIntensity = 1f;
        [Tooltip("밝은 곳 번짐 (0 = 끔)")]
        public float BloomIntensity;

        [Header("번개 (가끔 번쩍)")]
        [Tooltip("번쩍일 때 잠깐 보일 번개 그림 (여럿이면 무작위). 비우면 번개 없음")]
        public Sprite[] LightningBolts;
        [Tooltip("번개 그림 가운데 자리 (화면 비율). x 는 매번 ± LightningXJitter 흔듦")]
        public Vector2 LightningViewPos = new Vector2(0.5f, 0.8f);
        public float LightningXJitter = 0.15f;
        [Tooltip("다음 번개까지 초 (최소, 최대)")]
        public Vector2 LightningInterval = new Vector2(4f, 9f);
        public Color LightningColor = new Color(0.75f, 0.85f, 1f);
        [Tooltip("번쩍일 때 배경에 더하는 빛 세기")]
        public float LightningIntensity = 1.2f;

        [Serializable]
        public struct BaseOverlay
        {
            [Tooltip("이 베이스일 때만: 1 = Base, 2 = BaseAlternates[0] ... (0 = 모든 베이스)")]
            public int OnlyBase;
            [Tooltip("베이스 그림에서 이 조각의 왼쪽 위 픽셀")]
            public Vector2Int Pixel;
            [Tooltip("베이스를 그대로 잘라 움직이게 만든 프레임들 (폭포, 포털 등)")]
            public SpriteFlipbook Flipbook;
            [Tooltip("0 보다 크면 프레임 대신 이 조각(밝게 만든 그림 한 장)이 천천히 나타났다 옅어짐. 값 = 빠르기 (0.3 정도). 포털처럼 그림이 흔들리면 어지러운 곳에")]
            public float Pulse;
            [Tooltip("(최소, 최대) 초. 0 보다 크면 Pulse 대신 가끔씩 '두근' 하고 밝아졌다 가라앉음 (간격은 매번 이 범위에서)")]
            public Vector2 BeatInterval;
        }

        [Serializable]
        public struct Spawn
        {
            [Tooltip("이 베이스일 때만 (0 = 모든 베이스)")]
            public int OnlyBase;
            [Tooltip("베이스 그림에서 생기는 범위 (왼쪽 위 / 오른쪽 아래 픽셀)")]
            public Vector2Int PixelMin, PixelMax;
            [Tooltip("한 번 재생하고 사라지는 짧은 그림 (보글보글 터지는 방울, 반짝임)")]
            public SpriteFlipbook Flipbook;
            public Color Color;
            [Tooltip("동시에 있을 수 있는 개수")]
            public int Count;
            [Tooltip("하나가 끝나고 다음이 생기기까지 초 (최소, 최대). 제각각이라 같은 박자로 안 터짐")]
            public Vector2 Interval;
        }

        [Header("움직임")]
        [Tooltip("범위 안 아무 데서나 가끔씩 생겼다 사라지는 것 (방울, 반짝임)")]
        public List<Spawn> Spawns = new List<Spawn>();
        [Tooltip("오브젝트 그림이 이 플립북들의 첫 프레임이면 그 플립북을 반복 재생")]
        public SpriteFlipbook[] PropAnimations;
        [Tooltip("베이스 위에 덮어 움직이는 조각")]
        public List<BaseOverlay> BaseOverlays = new List<BaseOverlay>();
        [Tooltip("점광원 일렁임 (0 = 없음, 0.15 정도)")]
        public float GlowFlicker = 0.15f;
        [Tooltip("떠다니는 입자 색 (알파 0 = 없음). 불티 / 재 / 반딧불 등")]
        public Color ParticleColor;
        public int ParticleCount = 20;
        [Tooltip("입자가 올라가는 속도 (화면 비율 / 초, 음수면 내려감)")]
        public float ParticleRise = 0.04f;

        /// <summary>
        /// 배경 고르기: 구역 몬스터 전용(가디언 등)이 먼저, 그다음 이 테마 / 층 (층을 정한 것 > Floor 0). 없으면 null
        /// </summary>
        public static StageBackdrop Find(string themeName, int floor, IEnumerable<string> monsterRows = null)
        {
            var all = Resources.LoadAll<StageBackdrop>(ResourceFolder);
            if (monsterRows != null)
            {
                foreach (var row in monsterRows)
                {
                    if (string.IsNullOrEmpty(row)) continue;
                    var own = Array.Find(all, b => b.MonsterRow == row);
                    if (own != null) return own;
                }
            }

            if (string.IsNullOrEmpty(themeName)) return null;
            StageBackdrop any = null;
            foreach (var b in all)
            {
                if (b.ThemeName != themeName || !string.IsNullOrEmpty(b.MonsterRow)) continue;
                if (b.Floor == floor) return b;
                if (b.Floor == 0) any = b;
            }
            return any;
        }
    }
}
