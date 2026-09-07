#nullable enable
using System;
using UnityEngine;

namespace SwitchControllerVisualizer.App
{
    /*
        アプリ全体の設定。 JsonUtility で PlayerPrefs に保存する。
        UI はすべてランタイム生成なので、設定値はここに集約してイベントで各画面へ伝える。
    */
    public enum AppScreen
    {
        MainMenu,
        Viewer3D,
        KeyDisplay2D,
        Settings,
    }

    public enum BackgroundColorMode
    {
        Blue,
        Green,
        Custom,
    }

    public enum GlyphStyle
    {
        // 図形をコードで描画するスタイル
        Vector,
        // 方向をテンキー表記、ボタンを略号テキストで表示するスタイル
        Numeric,
    }

    public enum KeyDisplayRecordMode
    {
        // 入力が変化したときだけ行を追加し、同じ入力が続いた分をフレーム数で表示する
        OnChange,
        // 1F ごとにすべての状態を流す
        EveryFrame,
    }

    [Serializable]
    public class AppSettings
    {
        public const string PlayerPrefsKey = "VisualSpyViewer.AppSettings";

        // --- 3D ビューア ---
        public BackgroundColorMode BackgroundMode = BackgroundColorMode.Green;
        public Color CustomBackgroundColor = new(0f, 1f, 0f, 1f);
        // 3D モデル以外 (床など) を隠して背景を単色で塗りつぶす
        public bool HideEnvironment = true;

        // --- 2D キーディスプレイ ---
        public GlyphStyle Glyph = GlyphStyle.Vector;
        public KeyDisplayRecordMode RecordMode = KeyDisplayRecordMode.OnChange;
        public int MaxRows = 20;
        public float StickDeadZone = 0.5f;
        public bool ShowRightStick = true;
        public bool ShowFrameCount = true;
        public float RowHeight = 64f;
        public Color KeyDisplayBackgroundColor = new(0f, 0f, 0f, 0f);
        public Color KeyDisplayTextColor = new(1f, 1f, 1f, 1f);

        // --- 出力 (Spout) ---
        public bool SpoutEnabled;
        public string Spout3DName = "VisualSpyViewer 3D";
        public string SpoutKeyDisplayName = "VisualSpyViewer KeyDisplay";
        public int OutputWidth = 1280;
        public int OutputHeight = 720;

        public Color ResolveBackgroundColor()
        {
            var color = BackgroundMode switch
            {
                BackgroundColorMode.Blue => new Color(0f, 0f, 1f, 1f),
                BackgroundColorMode.Green => new Color(0f, 1f, 0f, 1f),
                _ => CustomBackgroundColor,
            };
            color.a = 1f;
            return color;
        }

        public static AppSettings Load()
        {
            var json = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
            if (string.IsNullOrEmpty(json)) { return new AppSettings(); }
            try
            {
                var loaded = JsonUtility.FromJson<AppSettings>(json);
                return loaded ?? new AppSettings();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[VisualSpyViewer] 設定の読み込みに失敗したので初期値を使用します: {e.Message}");
                return new AppSettings();
            }
        }

        public void Save()
        {
            PlayerPrefs.SetString(PlayerPrefsKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
