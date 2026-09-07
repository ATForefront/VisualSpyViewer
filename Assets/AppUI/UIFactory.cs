#nullable enable
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App
{
    /*
        uGUI をランタイムで組み立てるためのヘルパー群。
        シーンやプレハブの YAML を手で書かずに済ませるためにここへ集約している。
    */
    public static class UIFactory
    {
        public static readonly Color Background = new(0.07f, 0.08f, 0.10f, 0.94f);
        public static readonly Color Surface = new(0.13f, 0.15f, 0.18f, 1f);
        public static readonly Color Accent = new(0.20f, 0.55f, 0.95f, 1f);
        public static readonly Color Text = new(0.93f, 0.95f, 0.97f, 1f);
        public static readonly Color SubText = new(0.65f, 0.69f, 0.74f, 1f);

        public static RectTransform CreateRect(string name, Transform? parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            if (parent != null)
            {
                go.layer = parent.gameObject.layer;
                rect.SetParent(parent, false);
            }
            return rect;
        }

        public static RectTransform FillParent(this RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static RectTransform SetSize(this RectTransform rect, float width, float height)
        {
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static Image CreatePanel(string name, Transform? parent, Color color)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = color.a > 0.001f;
            return image;
        }

        public static TextMeshProUGUI CreateText(string name, Transform? parent, string text, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            var rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        public static Button CreateButton(string name, Transform? parent, string label, Action? onClick, float fontSize = 24f)
        {
            var image = CreatePanel(name, parent, Surface);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            if (onClick != null) { button.onClick.AddListener(() => onClick()); }

            var text = CreateText("Label", image.transform, label, fontSize, Text, TextAlignmentOptions.Center);
            text.rectTransform.FillParent();
            text.margin = new Vector4(8f, 2f, 8f, 2f);
            return button;
        }

        public static Toggle CreateToggle(string name, Transform? parent, string label, bool value, Action<bool>? onChanged)
        {
            var root = CreateRect(name, parent);
            var toggle = root.gameObject.AddComponent<Toggle>();

            var box = CreatePanel("Box", root, Surface);
            box.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            box.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            box.rectTransform.pivot = new Vector2(0f, 0.5f);
            box.rectTransform.anchoredPosition = Vector2.zero;
            box.rectTransform.SetSize(28f, 28f);

            var check = CreatePanel("Checkmark", box.transform, Accent);
            check.raycastTarget = false;
            check.rectTransform.FillParent();
            check.rectTransform.offsetMin = new Vector2(5f, 5f);
            check.rectTransform.offsetMax = new Vector2(-5f, -5f);

            var text = CreateText("Label", root, label, 20f, Text);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(38f, 0f);
            text.rectTransform.offsetMax = Vector2.zero;

            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = value;
            if (onChanged != null) { toggle.onValueChanged.AddListener(v => onChanged(v)); }
            return toggle;
        }

        public static Slider CreateSlider(string name, Transform? parent, float min, float max, float value, Action<float>? onChanged)
        {
            var root = CreateRect(name, parent);
            var slider = root.gameObject.AddComponent<Slider>();

            var background = CreatePanel("Background", root, Surface);
            background.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            background.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            background.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            background.rectTransform.sizeDelta = new Vector2(0f, 10f);
            background.rectTransform.anchoredPosition = Vector2.zero;

            var fillArea = CreateRect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.sizeDelta = new Vector2(-20f, 10f);
            fillArea.anchoredPosition = Vector2.zero;
            var fill = CreatePanel("Fill", fillArea, Accent);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = new Vector2(20f, 0f);

            var handleArea = CreateRect("Handle Slide Area", root);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.sizeDelta = new Vector2(-20f, 0f);
            var handle = CreatePanel("Handle", handleArea, Text);
            handle.rectTransform.anchorMin = Vector2.zero;
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(20f, 0f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(Mathf.Clamp(value, min, max));
            if (onChanged != null) { slider.onValueChanged.AddListener(v => onChanged(v)); }
            return slider;
        }

        public static TMP_InputField CreateInputField(string name, Transform? parent, string value, Action<string>? onChanged)
        {
            var background = CreatePanel(name, parent, Surface);
            background.raycastTarget = true;
            // OnEnable が textComponent 未設定のまま走らないよう、組み立て終わるまで無効化しておく
            background.gameObject.SetActive(false);
            var input = background.gameObject.AddComponent<TMP_InputField>();

            var viewport = CreateRect("Text Area", background.transform);
            viewport.FillParent();
            viewport.offsetMin = new Vector2(10f, 6f);
            viewport.offsetMax = new Vector2(-10f, -6f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var text = CreateText("Text", viewport, value, 20f, Text);
            text.rectTransform.FillParent();

            input.textViewport = viewport;
            input.textComponent = text;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.SetTextWithoutNotify(value);
            if (onChanged != null) { input.onEndEdit.AddListener(v => onChanged(v)); }
            background.gameObject.SetActive(true);
            return input;
        }

        public static RectTransform CreateVerticalGroup(string name, Transform? parent, float spacing, RectOffset? padding = null)
        {
            var rect = CreateRect(name, parent);
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.UpperLeft;
            return rect;
        }

        public static RectTransform CreateHorizontalGroup(string name, Transform? parent, float spacing, RectOffset? padding = null)
        {
            var rect = CreateRect(name, parent);
            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.MiddleLeft;
            return rect;
        }

        public static LayoutElement SetLayoutSize(this GameObject go, float preferredWidth, float preferredHeight)
        {
            var element = go.GetComponent<LayoutElement>();
            if (element == null) { element = go.AddComponent<LayoutElement>(); }
            element.preferredWidth = preferredWidth;
            element.preferredHeight = preferredHeight;
            return element;
        }

        /*
            Dropdown はランタイム生成が煩雑なので、選択肢をボタンの列で表現する。
        */
        public sealed class SegmentedControl
        {
            readonly List<Image> _images = new();
            public RectTransform Root { get; }
            public int Value { get; private set; }
            public event Action<int>? OnValueChanged;

            public SegmentedControl(string name, Transform? parent, IReadOnlyList<string> options, int value, float buttonWidth = 150f, float height = 40f)
            {
                Root = CreateHorizontalGroup(name, parent, 6f);
                for (var i = 0; i < options.Count; i += 1)
                {
                    var index = i;
                    var button = CreateButton("Option" + i, Root, options[i], () => SetValue(index), 20f);
                    button.gameObject.SetLayoutSize(buttonWidth, height);
                    _images.Add(button.GetComponent<Image>());
                }

                Value = Mathf.Clamp(value, 0, Mathf.Max(0, options.Count - 1));
                ApplyHighlight();
            }

            public void SetValue(int index, bool notify = true)
            {
                if (index < 0 || index >= _images.Count) { return; }
                Value = index;
                ApplyHighlight();
                if (notify) { OnValueChanged?.Invoke(index); }
            }

            void ApplyHighlight()
            {
                for (var i = 0; i < _images.Count; i += 1)
                {
                    if (_images[i] == null) { continue; }
                    _images[i].color = i == Value ? Accent : Surface;
                }
            }
        }
    }
}
