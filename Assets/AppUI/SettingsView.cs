#nullable enable
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App
{
    /*
        設定画面。ランタイム生成 UI で AppSettings を編集する。
        変更は即座に反映し、そのまま PlayerPrefs へ保存する。
    */
    public sealed class SettingsView
    {
        static readonly Vector2Int[] Resolutions =
        {
            new(1280, 720),
            new(1920, 1080),
            new(2560, 1440),
        };

        public RectTransform Root { get; }

        readonly AppRoot _app;
        readonly AppSettings _settings;
        UIFactory.SegmentedControl _backgroundMode = null!;

        public SettingsView(AppRoot app, AppSettings settings, RectTransform parent)
        {
            _app = app;
            _settings = settings;

            var panel = UIFactory.CreatePanel("SettingsPanel", parent, UIFactory.Background);
            panel.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            panel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            panel.rectTransform.pivot = new Vector2(0f, 0.5f);
            panel.rectTransform.anchoredPosition = new Vector2(40f, -20f);
            panel.rectTransform.SetSize(1180f, 800f);
            Root = panel.rectTransform;

            var columns = UIFactory.CreateHorizontalGroup("Columns", panel.transform, 24f, new RectOffset(28, 28, 24, 24));
            columns.FillParent();
            var columnLayout = columns.GetComponent<HorizontalLayoutGroup>();
            columnLayout.childAlignment = TextAnchor.UpperLeft;
            columnLayout.childForceExpandHeight = true;

            var left = UIFactory.CreateVerticalGroup("Left", columns, 10f);
            left.gameObject.SetLayoutSize(540f, 0f);
            var right = UIFactory.CreateVerticalGroup("Right", columns, 10f);
            right.gameObject.SetLayoutSize(540f, 0f);

            BuildBackgroundSection(left);
            BuildOutputSection(left);
            BuildKeyDisplaySection(right);
        }

        // ------------------------------------------------------------ セクション

        void BuildBackgroundSection(Transform parent)
        {
            Header(parent, Loc.T("3D ビューの背景", "3D View Background"));

            _backgroundMode = Segmented(parent, Loc.T("背景色", "Background"), new[]
            {
                Loc.T("青", "Blue"),
                Loc.T("緑", "Green"),
                Loc.T("カスタム", "Custom"),
            }, (int)_settings.BackgroundMode, index =>
            {
                _settings.BackgroundMode = (BackgroundColorMode)index;
                Apply();
            });

            var picker = new ColorPickerWidget("CustomColor", parent, _settings.CustomBackgroundColor);
            picker.Root.gameObject.SetLayoutSize(0f, 130f);
            picker.OnColorChanged += color =>
            {
                _settings.CustomBackgroundColor = color;
                // 色をいじったらカスタム色に切り替える
                _settings.BackgroundMode = BackgroundColorMode.Custom;
                _backgroundMode.SetValue((int)BackgroundColorMode.Custom, notify: false);
                Apply();
            };

            Toggle(parent, Loc.T("コントローラー以外を隠す ( 背景を単色で塗る )", "Hide everything but the controller"), _settings.HideEnvironment, value =>
            {
                _settings.HideEnvironment = value;
                Apply();
            });
        }

        void BuildOutputSection(Transform parent)
        {
            Header(parent, Loc.T("OBS への出力 ( Spout )", "Output to OBS (Spout)"));

            if (SpoutBackend.IsAvailable)
            {
                Toggle(parent, Loc.T("Spout 出力を有効にする", "Enable Spout output"), _settings.SpoutEnabled, value =>
                {
                    _settings.SpoutEnabled = value;
                    Apply();
                });
            }
            else
            {
                Note(parent, Loc.T(
                    "この環境では Spout を利用できません ( Windows のみ / KlakSpout が必要 )",
                    "Spout is unavailable here (Windows only, requires KlakSpout)"));
            }

            InputRow(parent, Loc.T("3D の送信名", "3D sender name"), _settings.Spout3DName, value =>
            {
                _settings.Spout3DName = string.IsNullOrWhiteSpace(value) ? "VisualSpyViewer 3D" : value;
                Apply();
            });

            InputRow(parent, Loc.T("キーディスプレイの送信名", "Key display sender name"), _settings.SpoutKeyDisplayName, value =>
            {
                _settings.SpoutKeyDisplayName = string.IsNullOrWhiteSpace(value) ? "VisualSpyViewer KeyDisplay" : value;
                Apply();
            });

            var current = 0;
            for (var i = 0; i < Resolutions.Length; i += 1)
            {
                if (Resolutions[i].x == _settings.OutputWidth && Resolutions[i].y == _settings.OutputHeight) { current = i; }
            }
            Segmented(parent, Loc.T("解像度", "Resolution"), new[] { "1280x720", "1920x1080", "2560x1440" }, current, index =>
            {
                _settings.OutputWidth = Resolutions[index].x;
                _settings.OutputHeight = Resolutions[index].y;
                Apply();
            });

            Note(parent, Loc.T(
                "OBS では Spout2 Capture ソースを追加し、上の名前を選んでください。背景はアルファで抜けます。",
                "In OBS add a Spout2 Capture source and pick the sender name above. The background stays transparent."));
        }

        void BuildKeyDisplaySection(Transform parent)
        {
            Header(parent, Loc.T("2D キーディスプレイ", "2D Key Display"));

            Segmented(parent, Loc.T("グリフ表示", "Glyph style"), new[]
            {
                Loc.T("図形", "Vector"),
                Loc.T("数字表記", "Numeric"),
            }, (int)_settings.Glyph, index =>
            {
                _settings.Glyph = (GlyphStyle)index;
                Apply();
            });

            Segmented(parent, Loc.T("記録モード", "Record mode"), new[]
            {
                Loc.T("変化時のみ", "On change"),
                Loc.T("1F ごと", "Every frame"),
            }, (int)_settings.RecordMode, index =>
            {
                _settings.RecordMode = (KeyDisplayRecordMode)index;
                Apply();
            });

            SliderRow(parent, Loc.T("表示行数", "Rows"), 4f, 60f, _settings.MaxRows, true, value =>
            {
                _settings.MaxRows = Mathf.RoundToInt(value);
                Apply();
            });

            SliderRow(parent, Loc.T("行の高さ", "Row height"), 32f, 120f, _settings.RowHeight, true, value =>
            {
                _settings.RowHeight = Mathf.Round(value);
                Apply();
            });

            SliderRow(parent, Loc.T("スティックの遊び", "Stick dead zone"), 0.1f, 0.95f, _settings.StickDeadZone, false, value =>
            {
                _settings.StickDeadZone = value;
                Apply();
            });

            SliderRow(parent, Loc.T("背景の不透明度", "Background opacity"), 0f, 1f, _settings.KeyDisplayBackgroundColor.a, false, value =>
            {
                var color = _settings.KeyDisplayBackgroundColor;
                color.a = value;
                _settings.KeyDisplayBackgroundColor = color;
                Apply();
            });

            Toggle(parent, Loc.T("右スティックも表示する", "Show right stick"), _settings.ShowRightStick, value =>
            {
                _settings.ShowRightStick = value;
                Apply();
            });

            Toggle(parent, Loc.T("フレーム数を表示する", "Show frame count"), _settings.ShowFrameCount, value =>
            {
                _settings.ShowFrameCount = value;
                Apply();
            });

            Note(parent, Loc.T(
                "フレーム数は 60fps 基準です。「1F ごと」ではフレーム番号を表示します。",
                "Frame counts assume 60fps. 'Every frame' shows the frame index instead."));
        }

        // ------------------------------------------------------------ 部品

        void Apply()
        {
            _app.ApplySettings();
            _app.SaveSettings();
        }

        static void Header(Transform parent, string label)
        {
            var text = UIFactory.CreateText("Header", parent, label, 24f, UIFactory.Text);
            text.fontStyle = FontStyles.Bold;
            text.gameObject.SetLayoutSize(0f, 40f);
        }

        static void Note(Transform parent, string label)
        {
            var text = UIFactory.CreateText("Note", parent, label, 15f, UIFactory.SubText);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.gameObject.SetLayoutSize(0f, 44f);
        }

        static void Toggle(Transform parent, string label, bool value, Action<bool> onChanged)
        {
            var toggle = UIFactory.CreateToggle("Toggle", parent, label, value, onChanged);
            toggle.gameObject.SetLayoutSize(0f, 34f);
        }

        static UIFactory.SegmentedControl Segmented(Transform parent, string label, IReadOnlyList<string> options, int value, Action<int> onChanged)
        {
            var row = UIFactory.CreateHorizontalGroup("Row", parent, 10f);
            row.gameObject.SetLayoutSize(0f, 42f);

            var text = UIFactory.CreateText("Label", row, label, 18f, UIFactory.SubText);
            text.gameObject.SetLayoutSize(180f, 36f);

            var control = new UIFactory.SegmentedControl("Options", row, options, value, 108f, 36f);
            control.Root.gameObject.SetLayoutSize(0f, 36f).flexibleWidth = 1f;
            control.OnValueChanged += index => onChanged(index);
            return control;
        }

        static void SliderRow(Transform parent, string label, float min, float max, float value, bool integer, Action<float> onChanged)
        {
            var row = UIFactory.CreateHorizontalGroup("Row", parent, 10f);
            row.gameObject.SetLayoutSize(0f, 38f);

            var text = UIFactory.CreateText("Label", row, label, 18f, UIFactory.SubText);
            text.gameObject.SetLayoutSize(180f, 32f);

            var valueText = UIFactory.CreateText("Value", row, Format(value, integer), 18f, UIFactory.Text, TextAlignmentOptions.Right);
            valueText.gameObject.SetLayoutSize(70f, 32f);

            var slider = UIFactory.CreateSlider("Slider", row, min, max, value, v =>
            {
                valueText.SetText(Format(v, integer));
                onChanged(v);
            });
            slider.wholeNumbers = integer;
            slider.gameObject.SetLayoutSize(0f, 32f).flexibleWidth = 1f;
            valueText.transform.SetAsLastSibling();
        }

        static string Format(float value, bool integer)
            => integer ? Mathf.RoundToInt(value).ToString() : value.ToString("0.00");

        static void InputRow(Transform parent, string label, string value, Action<string> onChanged)
        {
            var row = UIFactory.CreateHorizontalGroup("Row", parent, 10f);
            row.gameObject.SetLayoutSize(0f, 42f);

            var text = UIFactory.CreateText("Label", row, label, 18f, UIFactory.SubText);
            text.gameObject.SetLayoutSize(180f, 36f);

            var input = UIFactory.CreateInputField("Input", row, value, onChanged);
            input.gameObject.SetLayoutSize(0f, 36f).flexibleWidth = 1f;
        }
    }
}
