// [클라] 전투 무대 뒤 배경: 지금 층 테마(+층)의 StageBackdrop (베이스 + 오브젝트 + 환경광) 을 카메라에 맞춰 깔기
//  - 화면은 640x360 도트 격자 (PixelPerfectCamera, 정수배로만 키움: 720p 2 / 1080p 3 / 1440p 4 / 4K 6, 16:9 가 아니면 검은 띠)
//  - 베이스는 정수 배율(보통 1)로 깔고 화면 밖은 잘림, 오브젝트는 화면 비율 자리에 발밑을 맞춤
//  - 오브젝트 배치는 방 번호 시드로 방마다 조금씩 다름 (같은 방은 늘 같음)
//  - 배경 그림은 정렬 레이어 Background (캐릭터 / 몬스터의 Default 보다 항상 뒤)
//  - 빛: 배경 레이어에 분위기 전역광, Default 레이어에 캐릭터용 전역광 (따로 둬야 배경을 어둡게 해도 캐릭터가 잘 보임),
//        오브젝트에 붙은 점광원은 두 레이어 모두. 블룸은 이 카메라 후처리
using System.Collections.Generic;
using Terminus.Art;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Terminus.Game.Client
{
    public sealed class StageBackgroundView : MonoBehaviour
    {
        public const string SortingLayerName = "Background";

        // 화면 도트 격자: 화면 높이 360도트, 그림 64px = 1유닛 (모든 그림을 배율 1 로 그리면 도트 크기가 다 같음)
        public const int GridWidth = 640, GridHeight = 360, GridPPU = 64;
        public const float GridOrthoSize = GridHeight / (2f * GridPPU);

        /// <summary>카메라를 640x360 격자로: 낮은 해상도로 그려 정수배로 키움 (큰 화면에서 도트가 들쭉날쭉하지 않게)</summary>
        public static void UsePixelGrid(Camera cam)
        {
            if (cam == null) return;
            cam.orthographicSize = GridOrthoSize;
            if (!Application.isPlaying || cam.GetComponent<PixelPerfectCamera>() != null) return;
            var ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = GridPPU;
            ppc.refResolutionX = GridWidth;
            ppc.refResolutionY = GridHeight;
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;   // shortcut: 16:9 가 아니면 검은 띠, 배경을 864x400 으로 넉넉히 그리면 None 으로 바꿔 더 보이게
        }

        // 오브젝트를 화면 끝에서 이만큼(화면 비율) 안쪽에 둠
        const float EdgeMargin = 0.015f;

        StageBackdrop _shown;
        int _shownSeed;
        float _shownAspect;
        VolumeProfile _profile;

        // 번개 (StageBackdrop.LightningBolts 가 있을 때만)
        SpriteRenderer _bolt;
        Light2D _ambient;   // 번쩍일 때 이 빛을 잠깐 밝힘 (2D 렌더러는 레이어당 전역광 하나만 써서 따로 못 둠)
        Color _ambientColor;
        float _ambientIntensity;
        float _nextBolt;
        float _boltT = -1f;

        // 가끔씩 생겼다 사라지는 것 (방울, 반짝임)
        sealed class SpawnState { public SpriteRenderer Sr; public FlipbookPlayer Player; public StageBackdrop.Spawn Spawn; public Sprite Base; public float Wait; }
        readonly List<SpawnState> _spawns = new List<SpawnState>();
        readonly List<(SpriteRenderer sr, float speed, float phase)> _pulses = new List<(SpriteRenderer, float, float)>();
        sealed class BeatState { public SpriteRenderer Sr; public Vector2 Interval; public float Next, Since; }
        readonly List<BeatState> _beats = new List<BeatState>();

        // 움직임: 점광원 일렁임 / 떠다니는 입자
        readonly List<(Light2D light, float baseIntensity, float phase)> _flickers = new List<(Light2D, float, float)>();
        readonly List<(SpriteRenderer sr, Vector2 view, float life, float age, float speed)> _motes = new List<(SpriteRenderer, Vector2, float, float, float)>();

        public static StageBackgroundView Create()
        {
            var go = new GameObject("StageBackground");
            return go.AddComponent<StageBackgroundView>();
        }

        void OnEnable()
        {
            ClientState.MapChanged += Refresh;
            ClientState.AreasChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            ClientState.MapChanged -= Refresh;
            ClientState.AreasChanged -= Refresh;
        }

        void OnDestroy()
        {
            if (_profile != null) DestroyImmediate(_profile);
        }

        // 창 크기가 바뀌면 다시 맞춤
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null && _shown != null && !Mathf.Approximately(cam.aspect, _shownAspect)) Build(_shown, cam, _shownSeed);

            if (cam != null) TickMotion(cam, Time.time, Time.deltaTime);
            if (_bolt == null || cam == null) return;
            if (_boltT < 0f && Time.time >= _nextBolt)
            {
                // 새 번개: 그림 / 자리 / 뒤집기 고르기 (보기용이라 방 시드와 무관한 무작위)
                var bolts = _shown.LightningBolts;
                _bolt.sprite = bolts[Random.Range(0, bolts.Length)];
                _bolt.flipX = Random.value < 0.5f;
                var view = _shown.LightningViewPos + new Vector2(Random.Range(-1f, 1f) * _shown.LightningXJitter, 0f);
                _bolt.transform.position = ViewToWorld(cam, view);
                _boltT = 0f;
            }
            if (_boltT >= 0f)
            {
                _boltT += Time.deltaTime;
                ShowLightning(_boltT);
                if (_boltT > 0.6f)
                {
                    _boltT = -1f;
                    _nextBolt = Time.time + Random.Range(_shown.LightningInterval.x, _shown.LightningInterval.y);
                }
            }
        }

        /// <summary>번개 시작 후 t 초의 모습 (번쩍 - 잠깐 꺼짐 - 다시 번쩍 - 사그라듦). 미리보기에서 t=0 으로 씀</summary>
        public void ShowLightning(float t)
        {
            if (_bolt == null) return;
            float f = t < 0.07f ? 1f : t < 0.13f ? 0.15f : t < 0.22f ? 0.85f : Mathf.Max(0f, 0.85f * (1f - (t - 0.22f) / 0.35f));
            _bolt.enabled = t < 0.3f && f > 0.3f;
            if (_ambient == null) return;
            _ambient.color = Color.Lerp(_ambientColor, _shown.LightningColor, f);
            _ambient.intensity = _ambientIntensity + f * _shown.LightningIntensity;
        }

        void Refresh()
        {
            if (this == null) return;
            var map = ClientState.Map;
            int floor = map != null ? map.Floor : 0;
            var area = AreaView.ShownArea;
            var rows = area != null && area.bInUse ? area.Monsters.ConvertAll(m => m.Row) : null;
            var backdrop = StageBackdrop.Find(map != null ? map.ThemeName : "", floor, rows);
            // 같은 방은 늘 같은 배치 (층 * 1000 + 방 번호)
            int seed = floor * 1000 + (area != null && area.bInUse ? area.Room.RoomId : 0);
            if (backdrop != _shown || seed != _shownSeed) Build(backdrop, Camera.main, seed);
        }

        /// <summary>배경을 지우고 다시 깔기. seed 로 방마다 오브젝트 배치가 달라짐 (에디터 미리보기도 씀)</summary>
        public void Build(StageBackdrop backdrop, Camera cam, int seed = 0)
        {
            for (int i = transform.childCount - 1; i >= 0; --i)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            _shown = backdrop;
            _shownSeed = seed;
            _bolt = null;
            _ambient = null;
            _boltT = -1f;
            _flickers.Clear();
            _motes.Clear();
            _spawns.Clear();
            _pulses.Clear();
            _beats.Clear();
            if (backdrop == null || cam == null) return;
            UsePixelGrid(cam);
            _shownAspect = cam.aspect;

            float camH = cam.orthographicSize * 2f;
            float camW = camH * cam.aspect;
            var center = cam.transform.position;
            center.z = 0f;

            // 방마다: 베이스 고르기 / 뒤집기 / 배경 빛 흔들기 (늘 같은 횟수로 뽑아 오브젝트 쪽 결과가 이 설정에 안 흔들리게)
            var rng = new System.Random(Mix(seed));
            int basePick = rng.Next(1 + (backdrop.BaseAlternates != null ? backdrop.BaseAlternates.Length : 0));
            bool baseFlip = backdrop.BaseRandomFlip && rng.Next(2) == 1;
            float ambientRoll = (float)rng.NextDouble() * 2f - 1f;
            float tintRoll = (float)rng.NextDouble();

            var baseSprite = basePick == 0 ? backdrop.Base : backdrop.BaseAlternates[basePick - 1];
            if (baseSprite == null) baseSprite = backdrop.Base;
            if (baseSprite != null)
            {
                var size = baseSprite.bounds.size;
                // 정수 배율만 (보통 1: 688x384 베이스가 640x360 화면을 덮음)
                float scale = Mathf.Max(1f, Mathf.Ceil(Mathf.Max(camW / size.x, camH / size.y) - 0.01f));
                var sr = MakeSprite("Base", baseSprite, -100);
                var pos = center;
                if (backdrop.BaseGroundLine > 0f)
                {
                    // 바닥 줄이 발 높이에 오게. 그만큼 위아래가 모자라면 남는 쪽이 생기지 않게 더 키움
                    float lineFromCenter = (size.y * 0.5f - backdrop.BaseGroundLine / baseSprite.pixelsPerUnit);   // 베이스 안 (배율 1)
                    float target = (AreaView.GroundViewY - 0.5f) * camH;                                               // 카메라 가운데 기준
                    float shift = target - lineFromCenter * scale;
                    for (int i = 0; i < 4 && size.y * scale < Mathf.Abs(shift) * 2f + camH; ++i)
                    {
                        scale = Mathf.Ceil((Mathf.Abs(shift) * 2f + camH) / size.y - 0.01f);
                        shift = target - lineFromCenter * scale;
                    }
                    pos.y += shift;
                }
                sr.transform.position = pos;
                // 뒤집기는 음수 배율로: 위에 얹는 움직이는 조각(자식)도 같이 뒤집힘
                sr.transform.localScale = new Vector3(baseFlip ? -scale : scale, scale, 1f);

                if (backdrop.BaseOverlays != null)
                    foreach (var ov in backdrop.BaseOverlays)
                    {
                        if (ov.Flipbook == null || ov.Flipbook.FrameCount == 0) continue;
                        if (ov.OnlyBase > 0 && ov.OnlyBase != basePick + 1) continue;
                        var first = ov.Flipbook.Frames[0];
                        float ppu = baseSprite.pixelsPerUnit, w = first.rect.width, h = first.rect.height;
                        var osr = MakeSprite("Overlay", first, -99);
                        osr.transform.SetParent(sr.transform, false);
                        // 베이스 피벗(가운데) 기준 위치, 베이스 배율 1 단위
                        osr.transform.localPosition = BasePixelToLocal(baseSprite, ov.Pixel, w, h);
                        if (ov.BeatInterval.x > 0f) _beats.Add(new BeatState { Sr = osr, Interval = ov.BeatInterval, Next = Random.Range(1f, ov.BeatInterval.y) });
                        else if (ov.Pulse > 0f) _pulses.Add((osr, ov.Pulse, Random.value * 100f));
                        else osr.gameObject.AddComponent<FlipbookPlayer>().Play(ov.Flipbook, true);
                    }

                if (backdrop.Spawns != null)
                    foreach (var sp in backdrop.Spawns)
                    {
                        if (sp.Flipbook == null || sp.Flipbook.FrameCount == 0) continue;
                        if (sp.OnlyBase > 0 && sp.OnlyBase != basePick + 1) continue;
                        for (int i = 0; i < sp.Count; ++i)
                        {
                            var ssr = MakeSprite("Spawn", sp.Flipbook.Frames[0], -98);
                            ssr.transform.SetParent(sr.transform, false);   // 베이스 자식: 배율 / 뒤집기를 같이 받음
                            ssr.color = sp.Color;
                            ssr.enabled = false;
                            // 처음 기다림도 제각각이라 시작부터 박자가 안 맞음
                            _spawns.Add(new SpawnState { Sr = ssr, Player = ssr.gameObject.AddComponent<FlipbookPlayer>(), Spawn = sp, Base = baseSprite, Wait = Random.Range(0f, sp.Interval.y) });
                        }
                    }
            }

            var glows = new List<(Vector2 view, StageBackdrop.Prop prop)>();
            foreach (var prop in backdrop.Props)
            {
                // 방마다: 빠지기 / 그림 고르기 / 뒤집기 / 좌우 흔들기 (자리마다 같은 횟수로 뽑아 자리끼리 영향 없게)
                float skipRoll = (float)rng.NextDouble();
                int pick = rng.Next(1 + (prop.Alternates != null ? prop.Alternates.Length : 0));
                bool flipRoll = rng.Next(2) == 1;
                float jitter = ((float)rng.NextDouble() * 2f - 1f) * prop.XJitter;
                if (skipRoll < prop.SkipChance) continue;
                if (prop.OnlyBase > 0 && prop.OnlyBase != basePick + 1) continue;

                // 그림 없이 빛만 둔 자리도 됨 (베이스에 그려진 화로 / 창문 등에 빛만 얹을 때)
                var sprite = pick == 0 ? prop.Sprite : prop.Alternates[pick - 1];
                if (sprite == null && prop.GlowIntensity <= 0f) continue;
                bool flip = prop.FlipX ^ (prop.RandomFlip && flipRoll);
                var view = prop.ViewPos + new Vector2(jitter, 0f);
                // 베이스 전용 자리는 베이스 그림에 맞춘 자리라, 베이스를 뒤집으면 같이 뒤집음
                if (prop.OnlyBase > 0 && baseFlip)
                {
                    view.x = 1f - view.x;
                    flip = !flip;
                }
                if (sprite != null)
                {
                    float scale = prop.Scale > 0f ? prop.Scale : 1f;
                    // 그림 전체가 화면 안에 들어오게 (화면 끝 소품이 잘리지 않게. 비율이 달라도)
                    float half = sprite.bounds.extents.x * scale / camW + EdgeMargin;
                    view.x = half < 0.5f ? Mathf.Clamp(view.x, half, 1f - half) : 0.5f;
                    var sr = MakeSprite(sprite.name, sprite, prop.Order);
                    sr.flipX = flip;
                    sr.transform.localScale = new Vector3(scale, scale, 1f);
                    // 피벗이 가운데여도 발밑이 그 자리에 닿게
                    sr.transform.position = ViewToWorld(cam, view) + new Vector3(0f, -sprite.bounds.min.y * scale, 0f);
                    var anim = backdrop.PropAnimations != null ? System.Array.Find(backdrop.PropAnimations, fb => fb != null && fb.FrameCount > 0 && fb.Frames[0] == sprite) : null;
                    if (anim != null) sr.gameObject.AddComponent<FlipbookPlayer>().Play(anim, true);

                    // 발밑 그림자: 없으면 바닥 위에 떠 보임
                    var shadow = MakeSprite("Shadow", ShadowSprite(), prop.Order - 1);
                    shadow.color = new Color(0f, 0f, 0f, 0.6f);
                    // 그림보다 넓고 발밑 앞쪽으로 깔아야 보임 (그림 뒤에 그려지므로)
                    float w = sprite.bounds.size.x * scale * 1.2f / shadow.sprite.bounds.size.x;
                    float h = Mathf.Max(1f, w * 0.45f);
                    shadow.transform.localScale = new Vector3(w, h, 1f);
                    shadow.transform.position = ViewToWorld(cam, view) - new Vector3(0f, shadow.sprite.bounds.size.y * h * 0.15f, 0f);
                }

                if (prop.GlowIntensity > 0f)
                {
                    var offset = prop.GlowOffset;
                    if (flip) offset.x = -offset.x;
                    glows.Add((view + offset, prop));
                }
            }

            var ambientColor = backdrop.AmbientTintVariant.a > 0f
                ? Color.Lerp(backdrop.AmbientColor, backdrop.AmbientTintVariant, tintRoll)
                : backdrop.AmbientColor;
            float ambientIntensity = Mathf.Max(0f, backdrop.AmbientIntensity + ambientRoll * backdrop.AmbientIntensityJitter);
            BuildLights(backdrop, cam, glows, ambientColor, ambientIntensity);
            _flickerAmount = backdrop.GlowFlicker;


            if (backdrop.ParticleColor.a > 0f)
                for (int i = 0; i < backdrop.ParticleCount; ++i)
                {
                    // 캐릭터(10)보다 뒤, 배경보다 앞. Default 레이어라 캐릭터 빛을 받아 또렷함
                    var m = new GameObject("Mote").AddComponent<SpriteRenderer>();
                    m.transform.SetParent(transform, false);
                    m.sprite = MoteSprite();
                    m.sortingOrder = 5;
                    m.color = backdrop.ParticleColor;
                    float life = Random.Range(3f, 7f);
                    _motes.Add((m, new Vector2(Random.value, Random.Range(0.3f, 1f)), life, Random.value * life, backdrop.ParticleRise * Random.Range(0.6f, 1.4f)));
                }

            if (backdrop.LightningBolts != null && backdrop.LightningBolts.Length > 0)
            {
                // 베이스 바로 앞 (오브젝트 뒤), 평소엔 숨김
                _bolt = MakeSprite("Lightning", backdrop.LightningBolts[0], -90);
                _bolt.enabled = false;
                _bolt.transform.position = ViewToWorld(cam, backdrop.LightningViewPos);
                _nextBolt = Time.time + Random.Range(1f, backdrop.LightningInterval.y);
            }
        }

        void BuildLights(StageBackdrop backdrop, Camera cam, List<(Vector2 view, StageBackdrop.Prop prop)> glows, Color ambientColor, float ambientIntensity)
        {
            int bgLayer = SortingLayer.NameToID(SortingLayerName);
            if (!SortingLayer.IsValid(bgLayer) || bgLayer == 0)
            {
                // 레이어가 없으면 배경용 어두운 빛이 캐릭터까지 덮음 -> 빛 없이 (메뉴 Terminus/Setup 에서 레이어 추가)
                Debug.LogWarning("[Backdrop] 정렬 레이어 '" + SortingLayerName + "' 가 없어 환경광을 끔");
                return;
            }
            int actorLayer = SortingLayer.NameToID("Default");

            _ambient = MakeLight("AmbientLight", Light2D.LightType.Global, ambientColor, ambientIntensity, new[] { bgLayer });
            _ambientColor = ambientColor;
            _ambientIntensity = ambientIntensity;
            MakeLight("ActorLight", Light2D.LightType.Global, backdrop.ActorLightColor, backdrop.ActorLightIntensity, new[] { actorLayer });
            foreach (var (view, prop) in glows)
            {
                var light = MakeLight("Glow", Light2D.LightType.Point, prop.GlowColor, prop.GlowIntensity, new[] { bgLayer, actorLayer });
                light.transform.position = ViewToWorld(cam, view);
                light.pointLightOuterRadius = prop.GlowRadius;
                light.pointLightInnerRadius = prop.GlowRadius * 0.15f;
                light.falloffIntensity = 0.6f;
                if (backdrop.GlowFlicker > 0f) _flickers.Add((light, prop.GlowIntensity, Random.value * 100f));
            }

            if (backdrop.BloomIntensity > 0f)
            {
                if (_profile == null)
                {
                    _profile = ScriptableObject.CreateInstance<VolumeProfile>();
                    _profile.hideFlags = HideFlags.DontSave;
                    _profile.Add<Bloom>(true);
                }
                _profile.TryGet(out Bloom bloom);
                bloom.intensity.Override(backdrop.BloomIntensity);
                bloom.threshold.Override(0.75f);
                bloom.scatter.Override(0.55f);
                var volGo = new GameObject("Bloom");
                volGo.transform.SetParent(transform, false);
                var vol = volGo.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = _profile;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
        }

        Light2D MakeLight(string name, Light2D.LightType type, Color color, float intensity, int[] layers)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = type;
            light.color = color;
            light.intensity = intensity;
            light.targetSortingLayers = layers;
            return light;
        }

        // System.Random 은 붙어 있는 시드(방 1, 2, 3...)끼리 첫 값이 비슷해서 한 번 섞음 (murmur3 마무리)
        static int Mix(int seed)
        {
            uint h = (uint)seed;
            h ^= h >> 16; h *= 0x85ebca6b;
            h ^= h >> 13; h *= 0xc2b2ae35;
            h ^= h >> 16;
            return (int)(h & 0x7fffffff);
        }

        static Vector3 ViewToWorld(Camera cam, Vector2 view)
        {
            var p = cam.ViewportToWorldPoint(new Vector3(view.x, view.y, Mathf.Abs(cam.transform.position.z)));
            p.z = 0f;
            return p;
        }

        float _flickerAmount;

        /// <summary>점광원 일렁임 + 입자 이동. t = 지금 시각, dt = 지난 프레임부터 (미리보기에서도 부름)</summary>
        public void TickMotion(Camera cam, float t, float dt)
        {
            // 천천히, 고르지 않게 밝아졌다 옅어짐 (노이즈라 박자가 일정하지 않음)
            // 두근: 간격이 매번 달라 박자가 안 생김. 쿵(0.0s) - 쿵(0.35s) 하고 1초쯤 가라앉음
            foreach (var bt in _beats)
            {
                if (bt.Sr == null) continue;
                bt.Since += dt;
                if (bt.Since >= bt.Next) { bt.Since = 0f; bt.Next = Random.Range(bt.Interval.x, bt.Interval.y); }
                float s = bt.Since;
                float k = Mathf.Exp(-s * 5f) + 0.6f * (s > 0.35f ? Mathf.Exp(-(s - 0.35f) * 4f) : 0f);
                bt.Sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.08f + 0.8f * k));
            }
            foreach (var (psr, speed, phase) in _pulses)
                if (psr != null) psr.color = new Color(1f, 1f, 1f, 0.1f + 0.6f * Mathf.PerlinNoise(t * speed + phase, phase));

            foreach (var st in _spawns)
            {
                if (st.Sr == null || st.Player.IsPlaying) continue;
                st.Sr.enabled = false;
                st.Wait -= dt;
                if (st.Wait > 0f) continue;
                // 범위 안 아무 데나 (베이스 피벗 기준, 베이스 배율 1 단위)
                var b = st.Base;
                float ppu = b.pixelsPerUnit;
                float px = Random.Range(st.Spawn.PixelMin.x, st.Spawn.PixelMax.x), py = Random.Range(st.Spawn.PixelMin.y, st.Spawn.PixelMax.y);
                st.Sr.transform.localPosition = new Vector3((px - b.rect.width * 0.5f) / ppu, (b.rect.height * 0.5f - py) / ppu, 0f);
                st.Sr.enabled = true;
                st.Player.Play(st.Spawn.Flipbook, false);
                st.Wait = Random.Range(st.Spawn.Interval.x, st.Spawn.Interval.y);
            }


            foreach (var (light, baseI, phase) in _flickers)
                if (light != null) light.intensity = baseI * (1f + _flickerAmount * (Mathf.PerlinNoise(t * 4f + phase, phase) * 2f - 1f));

            for (int i = 0; i < _motes.Count; ++i)
            {
                var (sr, view, life, age, speed) = _motes[i];
                if (sr == null) continue;
                age += dt;
                view.y += speed * dt;
                view.x += Mathf.Sin(t * 1.3f + i) * 0.004f * dt;
                if (age > life || view.y > 1.02f || view.y < 0.28f)
                {
                    // 다시 아래(위로 가는 입자) / 위(내려가는 입자)에서 시작
                    age = 0f;
                    view = new Vector2(Random.value, speed >= 0f ? Random.Range(0.32f, 0.6f) : Random.Range(0.7f, 1f));
                }
                var c = sr.color;
                c.a = _shown.ParticleColor.a * Mathf.Sin(Mathf.Clamp01(age / life) * Mathf.PI);   // 생겨나고 사라질 때 흐리게
                sr.color = c;
                sr.transform.position = ViewToWorld(cam, view);
                _motes[i] = (sr, view, life, age, speed);
            }
        }

        // 입자 한 점 (2x2 픽셀)
        static Sprite _moteSprite;
        static Sprite MoteSprite()
        {
            if (_moteSprite != null) return _moteSprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _moteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 64f);
            _moteSprite.hideFlags = HideFlags.DontSave;
            return _moteSprite;
        }

        // 픽셀 그림자 한 장 (가로 24 x 세로 6, 가운데가 진한 타원). 모든 오브젝트가 같이 씀
        static Sprite _shadowSprite;
        public static Sprite ShadowSprite()
        {
            if (_shadowSprite != null) return _shadowSprite;
            const int W = 24, H = 6;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < H; ++y)
                for (int x = 0; x < W; ++x)
                {
                    float dx = (x + 0.5f - W * 0.5f) / (W * 0.5f), dy = (y + 0.5f - H * 0.5f) / (H * 0.5f);
                    float d = dx * dx + dy * dy;
                    // 두 단계만 (픽셀 그림에 맞게): 안쪽 진하게, 바깥 옅게
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d < 0.45f ? 1f : d < 1f ? 0.5f : 0f));
                }
            tex.Apply();
            _shadowSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 64f);
            _shadowSprite.hideFlags = HideFlags.DontSave;
            return _shadowSprite;
        }

        // 베이스 그림의 왼쪽 위 픽셀 자리 -> 베이스 자식 위치 (베이스 피벗 가운데, 배율 1 단위). 조각 / 레이어의 피벗도 가운데
        static Vector3 BasePixelToLocal(Sprite baseSprite, Vector2Int pixel, float w, float h)
        {
            float ppu = baseSprite.pixelsPerUnit;
            return new Vector3((pixel.x + w * 0.5f - baseSprite.rect.width * 0.5f) / ppu, (baseSprite.rect.height * 0.5f - pixel.y - h * 0.5f) / ppu, 0f);
        }

        SpriteRenderer MakeSprite(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = SortingLayerName;
            sr.sortingOrder = order;
            return sr;
        }
    }
}
