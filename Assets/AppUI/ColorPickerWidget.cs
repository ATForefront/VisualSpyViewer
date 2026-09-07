#nullable enable
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App
{
    /*
        RGB スライダー + HEX 入力の簡易カラーピッカー。
        背景色をクロマキー用の任意色にするために使う。
    */
    public sealed class ColorPickerWidget
    {
        public RectTransform Root { get; }
        public event Action<Color>? OnColorChanged;

        readonly Slider _red;
        readonly Slider _green;
        readonly Slider _blue;
        readonly Image _preview;
        readonly TMP_InputField _hex;
        Color _color;
        bool _suppress;

        public Color Color => _color;

        public ColorPickerWidget(string name, Transform? parent, Color initial)
        {
            _color = initial;
            _color.a = 1f;

            Root = UIFactory.CreateVerticalGroup(name, parent, 6f);

            var header = UIFactory.CreateHorizontalGroup("Header", Root, 8f);
            header.gameObject.SetLayoutSize(0f, 34f);

            _preview = UIFactory.CreatePanel("Preview", header, _color);
            _preview.gameObject.SetLayoutSize(48f, 30f);

            _hex = UIFactory.CreateInputField("Hex", header, ToHex(_color), OnHexChanged);
            _hex.gameObject.SetLayoutSize(120f, 30f);
            _hex.characterLimit = 7;

            _red = CreateChannel("R", _color.r, v => SetChannel(0, v));
            _green = CreateChannel("G", _color.g, v => SetChannel(1, v));
            _blue = CreateChannel("B", _color.b, v => SetChannel(2, v));
        }

        Slider CreateChannel(string label, float value, Action<float> onChanged)
        {
            var row = UIFactory.CreateHorizontalGroup("Channel" + label, Root, 8f);
            row.gameObject.SetLayoutSize(0f, 28f);

            var text = UIFactory.CreateText("Label", row, label, 18f, UIFactory.SubText);
            text.gameObject.SetLayoutSize(20f, 24f);

            var slider = UIFactory.CreateSlider("Slider", row, 0f, 1f, value, onChanged);
            slider.gameObject.SetLayoutSize(220f, 24f).flexibleWidth = 1f;
            return slider;
        }

        void SetChannel(int index, float value)
        {
            if (_suppress) { return; }
            var color = _color;
            if (index == 0) { color.r = value; }
            else if (index == 1) { color.g = value; }
            else { color.b = value; }
            SetColor(color, updateSliders: false);
        }

        void OnHexChanged(string text)
        {
            if (_suppress) { return; }
            if (!ColorUtility.TryParseHtmlString(text.StartsWith("#") ? text : "#" + text, out var parsed))
            {
                _hex.SetTextWithoutNotify(ToHex(_color));
                return;
            }
            parsed.a = 1f;
            SetColor(parsed, updateSliders: true);
        }

        public void SetColor(Color color, bool updateSliders = true, bool notify = true)
        {
            color.a = 1f;
            _color = color;

            _suppress = true;
            if (updateSliders)
            {
                _red.SetValueWithoutNotify(color.r);
                _green.SetValueWithoutNotify(color.g);
                _blue.SetValueWithoutNotify(color.b);
            }
            _preview.color = color;
            _hex.SetTextWithoutNotify(ToHex(color));
            _suppress = false;

            if (notify) { OnColorChanged?.Invoke(color); }
        }

        static string ToHex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);
    }
}
