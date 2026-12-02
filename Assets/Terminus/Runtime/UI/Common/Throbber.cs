// 로딩 표시 (언리얼 UCircularThrobber 자리). 픽셀 UI 템플릿 6.10 (2026-12-03):
// 돌아가는 원 대신 보석 4개가 차례로 켜짐 (회전하면 픽셀이 뭉개짐). 보석 = 전투 에너지 구슬 그림 (9x9 픽셀)
using UnityEngine;
using UnityEngine.UIElements;

namespace Terminus.UI.Common
{
    public sealed class Throbber : VisualElement
    {
        /// <summary>한 바퀴(보석 전부 켜졌다 꺼짐) 시간 (초)</summary>
        public float Period = 0.75f;

        readonly VisualElement[] _gems;
        readonly Texture2D _on, _off;
        IVisualElementScheduledItem _tick;
        float _startTime;
        int _shown = -1;

        /// <param name="radius">예전 원 반지름. 보석 한 개 크기 = radius (디자인 픽셀 3 배수로 맞춤)</param>
        public Throbber(float radius = 28f, int pieces = 4, Color? color = null)
        {
            pickingMode = PickingMode.Ignore;
            style.flexDirection = FlexDirection.Row;
            style.flexShrink = 0;
            style.alignItems = Align.Center;

            _on = UiTextures.LoadUnreal("/Game/UI/Textures/Combat/T_Orb_Energy");
            _off = UiTextures.LoadUnreal("/Game/UI/Textures/Combat/T_Orb_EnergyEmpty");
            float size = Mathf.Max(18f, Mathf.Round(radius * 0.9f / 9f) * 9f);   // 9px 보석의 정수 배
            pieces = Mathf.Max(2, pieces);
            _gems = new VisualElement[pieces];
            for (int i = 0; i < pieces; ++i)
            {
                var g = new VisualElement { pickingMode = PickingMode.Ignore };
                g.style.width = size;
                g.style.height = size;
                g.style.marginLeft = i == 0 ? 0 : size * 0.33f;
                if (color.HasValue) g.style.unityBackgroundImageTintColor = color.Value;
                _gems[i] = g;
                Add(g);
            }
            Show(0);

            RegisterCallback<AttachToPanelEvent>(_ => Start());
            RegisterCallback<DetachFromPanelEvent>(_ => _tick?.Pause());
        }

        void Start()
        {
            _startTime = Time.realtimeSinceStartup;
            if (_tick == null) _tick = schedule.Execute(Step).Every(50);
            else _tick.Resume();
        }

        void Step()
        {
            float t = (Time.realtimeSinceStartup - _startTime) / Mathf.Max(0.05f, Period);
            Show(Mathf.FloorToInt((t % 1f) * (_gems.Length + 1)));
        }

        // 앞에서부터 count 개 켬
        void Show(int count)
        {
            if (count == _shown) return;
            _shown = count;
            for (int i = 0; i < _gems.Length; ++i)
            {
                var tex = i < count ? _on : _off;
                _gems[i].style.backgroundImage = tex != null ? new StyleBackground(tex) : new StyleBackground(StyleKeyword.None);
            }
        }
    }
}
