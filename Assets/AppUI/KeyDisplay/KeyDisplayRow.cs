#nullable enable
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App.KeyDisplay
{
    /*
        キーディスプレイの 1 行。フレーム数の表示だけは後から更新される。
    */
    public sealed class KeyDisplayRow
    {
        static readonly List<(ControllerButton button, string label)> ButtonBuffer = new();
        static readonly StringBuilder TextBuffer = new();

        public RectTransform Root { get; }
        readonly TextMeshProUGUI? _frameText;

        KeyDisplayRow(RectTransform root, TextMeshProUGUI? frameText)
        {
            Root = root;
            _frameText = frameText;
        }

        public void SetFrameNumber(int value)
        {
            if (_frameText == null) { return; }
            _frameText.SetText("{0}", value);
        }

        public void SetHighlight(bool isNewest)
        {
            var image = Root.GetComponent<Image>();
            if (image == null) { return; }
            image.color = isNewest ? new Color(1f, 1f, 1f, 0.10f) : new Color(1f, 1f, 1f, 0.03f);
        }

        public static KeyDisplayRow Build(Transform parent, KeyDisplayEntry entry, AppSettings settings)
        {
            var background = UIFactory.CreatePanel("Row", parent, new Color(1f, 1f, 1f, 0.03f));
            background.raycastTarget = false;
            var root = background.rectTransform;
            root.gameObject.SetLayoutSize(0f, settings.RowHeight);

            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(10, 10, 4, 4);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            TextMeshProUGUI? frameText = null;
            if (settings.ShowFrameCount)
            {
                var number = settings.RecordMode == KeyDisplayRecordMode.EveryFrame ? entry.FrameIndex : entry.FrameCount;
                frameText = UIFactory.CreateText("Frame", root, number.ToString(), settings.RowHeight * 0.46f, settings.KeyDisplayTextColor, TextAlignmentOptions.Right);
                frameText.gameObject.SetLayoutSize(settings.RowHeight * 1.9f, settings.RowHeight - 8f);
                frameText.fontStyle = FontStyles.Bold;
            }

            var glyphArea = UIFactory.CreateHorizontalGroup("Glyphs", root, 6f);
            var glyphLayout = glyphArea.GetComponent<HorizontalLayoutGroup>();
            glyphLayout.childAlignment = TextAnchor.MiddleLeft;
            glyphArea.gameObject.SetLayoutSize(0f, settings.RowHeight - 8f).flexibleWidth = 1f;

            if (settings.Glyph == GlyphStyle.Vector) { BuildVector(glyphArea, entry.Snapshot, settings); }
            else { BuildNumeric(glyphArea, entry.Snapshot, settings); }

            return new KeyDisplayRow(root, frameText);
        }

        static void BuildVector(Transform parent, InputSnapshot snapshot, AppSettings settings)
        {
            var size = settings.RowHeight - 14f;
            CreateDirectionGlyph(parent, snapshot.MainDirection, size, new Color(0.95f, 0.95f, 1f, 1f), null);
            if (settings.ShowRightStick && snapshot.RStick != Direction8.Neutral)
            {
                CreateDirectionGlyph(parent, snapshot.RStick, size, new Color(0.85f, 0.75f, 1f, 1f), "R");
            }

            ButtonBuffer.Clear();
            snapshot.AppendPressedButtons(ButtonBuffer);
            foreach (var (button, label) in ButtonBuffer)
            {
                CreateButtonGlyph(parent, label, InputSnapshot.ButtonColor(button), size);
            }
        }

        static void CreateDirectionGlyph(Transform parent, Direction8 direction, float size, Color color, string? cornerLabel)
        {
            var root = UIFactory.CreateRect("Direction", parent);
            root.gameObject.SetLayoutSize(size, size);

            var circle = root.gameObject.AddComponent<CircleGraphic>();
            circle.color = new Color(1f, 1f, 1f, 0.12f);
            circle.raycastTarget = false;

            if (direction == Direction8.Neutral)
            {
                var dot = UIFactory.CreateRect("Neutral", root);
                dot.anchorMin = dot.anchorMax = new Vector2(0.5f, 0.5f);
                dot.pivot = new Vector2(0.5f, 0.5f);
                dot.anchoredPosition = Vector2.zero;
                dot.SetSize(size * 0.28f, size * 0.28f);
                var dotGraphic = dot.gameObject.AddComponent<CircleGraphic>();
                dotGraphic.color = new Color(color.r, color.g, color.b, 0.45f);
                dotGraphic.raycastTarget = false;
            }
            else
            {
                var arrow = UIFactory.CreateRect("Arrow", root);
                arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
                arrow.pivot = new Vector2(0.5f, 0.5f);
                arrow.anchoredPosition = Vector2.zero;
                arrow.SetSize(size * 0.78f, size * 0.78f);
                arrow.localEulerAngles = new Vector3(0f, 0f, -direction.ToDegree());
                var arrowGraphic = arrow.gameObject.AddComponent<ArrowGraphic>();
                arrowGraphic.color = color;
                arrowGraphic.raycastTarget = false;
            }

            if (cornerLabel is null || cornerLabel.Length == 0) { return; }
            var text = UIFactory.CreateText("Corner", root, cornerLabel, size * 0.34f, new Color(color.r, color.g, color.b, 0.9f), TextAlignmentOptions.BottomRight);
            text.rectTransform.FillParent();
        }

        static void CreateButtonGlyph(Transform parent, string label, Color color, float size)
        {
            var root = UIFactory.CreateRect("Button-" + label, parent);
            root.gameObject.SetLayoutSize(size, size);

            var circle = root.gameObject.AddComponent<CircleGraphic>();
            circle.color = color;
            circle.raycastTarget = false;

            var fontSize = label.Length >= 3 ? size * 0.34f : label.Length == 2 ? size * 0.44f : size * 0.56f;
            var text = UIFactory.CreateText("Label", root, label, fontSize, new Color(0.06f, 0.07f, 0.09f, 1f), TextAlignmentOptions.Center);
            text.rectTransform.FillParent();
            text.fontStyle = FontStyles.Bold;
        }

        static void BuildNumeric(Transform parent, InputSnapshot snapshot, AppSettings settings)
        {
            TextBuffer.Clear();
            TextBuffer.Append(snapshot.MainDirection.ToNumpad());

            ButtonBuffer.Clear();
            snapshot.AppendPressedButtons(ButtonBuffer);
            if (ButtonBuffer.Count > 0)
            {
                TextBuffer.Append(' ');
                for (var i = 0; i < ButtonBuffer.Count; i += 1)
                {
                    if (i > 0) { TextBuffer.Append('+'); }
                    TextBuffer.Append(ButtonBuffer[i].label);
                }
            }

            if (settings.ShowRightStick && snapshot.RStick != Direction8.Neutral)
            {
                TextBuffer.Append(" R").Append(snapshot.RStick.ToNumpad());
            }

            var text = UIFactory.CreateText("Notation", parent, TextBuffer.ToString(), (settings.RowHeight - 14f) * 0.62f, settings.KeyDisplayTextColor);
            text.fontStyle = FontStyles.Bold;
            text.gameObject.SetLayoutSize(0f, settings.RowHeight - 8f).flexibleWidth = 1f;
        }
    }
}
