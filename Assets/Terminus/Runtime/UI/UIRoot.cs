// 화면 하나 = UIDocument 하나 대신, UIDocument 하나에 레이어(UILayer) 순서대로 칸을 만들어 거기에 화면을 붙인다
// 언리얼 AddToViewport(ZOrder) 자리. 화면 쪽은 UIRoot.Instance.Show(UILayer.X, element) 만 부르면 됨
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Terminus.UI
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class UIRoot : MonoBehaviour
    {
        public static UIRoot Instance { get; private set; }

        [SerializeField] StyleSheet _theme;

        readonly Dictionary<UILayer, VisualElement> _layers = new Dictionary<UILayer, VisualElement>();
        UIDocument _document;

        public VisualElement Root => _document != null ? _document.rootVisualElement : null;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnEnable()
        {
            _document = GetComponent<UIDocument>();
            ApplyPixelScale();
            BuildLayers();
        }

        void Update()
        {
            if (Screen.height != _scaledHeight) ApplyPixelScale();
            ApplyFontFilter();   // 한글은 동적 아틀라스라 새 아틀라스 장이 생길 수 있음
        }

        void OnDisable() => SetFontFilter(FilterMode.Point);   // 에디터에서 에셋 텍스처에 Bilinear 가 남지 않게

        // 픽셀 UI 배율 (2026-12-02 결정): 화면은 1920x1080 단위로 짜여 있고, 디자인 1픽셀 = 1080p 에서 3 단위
        // -> 1080p 이상: 1/3 단계로 내림해서 디자인 1픽셀이 늘 정수 화면 픽셀 (1080p 1, 1440p 1.333, 4K 2)
        // -> 1080p 미만 (2026-12-03): 어차피 정수가 안 맞으니 화면에 맞춰 부드럽게 (높이/1080), 0.667 아래로는 안 내림
        //    (예전엔 720 미만이면 0.333 으로 떨어져 12px 글자가 4px -> 아예 안 보였음)
        public static float PixelScale(int screenHeight) =>
            screenHeight >= 1080 ? screenHeight / 360 / 3f : Mathf.Max(2f / 3f, screenHeight / 1080f);

        int _scaledHeight = -1;
        float _scale = 1f;

        void ApplyPixelScale()
        {
            _scaledHeight = Screen.height;
            _scale = PixelScale(Screen.height);
            var settings = _document != null ? _document.panelSettings : null;
            if (settings == null) return;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.scale = _scale;
        }

        // 갈무리 래스터 글꼴은 점 필터: 1배보다 작게 그리면 픽셀 줄을 건너뛰어 획이 사라짐 -> 1 미만에서만 Bilinear (살짝 흐려도 보임)
        int _filteredAtlases = -1;
        FilterMode _fontFilter = FilterMode.Point;

        void ApplyFontFilter()
        {
            var want = _scale < 1f ? FilterMode.Bilinear : FilterMode.Point;
            int atlases = 0;
            foreach (var fa in RasterFonts()) atlases += fa.atlasTextures != null ? fa.atlasTextures.Length : 0;
            if (want == _fontFilter && atlases == _filteredAtlases) return;
            _filteredAtlases = atlases;
            SetFontFilter(want);
        }

        void SetFontFilter(FilterMode mode)
        {
            _fontFilter = mode;
            foreach (var fa in RasterFonts())
                foreach (var tex in fa.atlasTextures)
                    if (tex != null) tex.filterMode = mode;
        }

        static readonly List<UnityEngine.TextCore.Text.FontAsset> _rasterFonts = new List<UnityEngine.TextCore.Text.FontAsset>();

        // USS 가 불러온 갈무리 _Raster 글꼴들 (처음 찾은 뒤 캐시, 못 찾았으면 다음 프레임에 다시)
        static List<UnityEngine.TextCore.Text.FontAsset> RasterFonts()
        {
            if (_rasterFonts.Count > 0) return _rasterFonts;
            foreach (var fa in Resources.FindObjectsOfTypeAll<UnityEngine.TextCore.Text.FontAsset>())
                if (fa.name.EndsWith("_Raster")) _rasterFonts.Add(fa);
            return _rasterFonts;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildLayers()
        {
            var root = Root;
            if (root == null) return;
            if (_theme != null && !root.styleSheets.Contains(_theme)) root.styleSheets.Add(_theme);

            _layers.Clear();
            root.Clear();
            var values = (UILayer[])Enum.GetValues(typeof(UILayer));
            Array.Sort(values, (a, b) => ((int)a).CompareTo((int)b));
            foreach (var layer in values)
            {
                var container = new VisualElement { name = "Layer_" + layer, pickingMode = PickingMode.Ignore };
                container.AddToClassList("t-layer");
                root.Add(container); // 뒤에 붙은 것이 위에 그려짐
                _layers[layer] = container;
            }
        }

        public VisualElement GetLayer(UILayer layer)
        {
            if (_layers.Count == 0) BuildLayers();
            return _layers.TryGetValue(layer, out var v) ? v : null;
        }

        /// <summary>그 레이어에 화면을 붙임. 이미 붙어 있으면 맨 위로</summary>
        public void Show(UILayer layer, VisualElement screen)
        {
            var container = GetLayer(layer);
            if (container == null || screen == null) return;
            if (screen.parent == container)
            {
                screen.BringToFront();
                return;
            }
            screen.RemoveFromHierarchy();
            screen.AddToClassList("t-layer");
            container.Add(screen);
        }

        public void Hide(VisualElement screen)
        {
            screen?.RemoveFromHierarchy();
        }
    }
}
