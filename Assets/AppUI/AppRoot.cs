#nullable enable
using System.Collections.Generic;
using SwitchControllerVisualizer.App.KeyDisplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App
{
    /*
        アプリ全体の画面 ( メインメニュー / 3D ビューア / 2D キーディスプレイ / 設定 ) を束ねるルート。

        UI はすべてここからランタイムで生成する。シーンやプレハブには手を入れず、
        既存の接続 UI ( Managers.prefab ) はそのまま生かしている。
    */
    public sealed class AppRoot : MonoBehaviour
    {
        public static AppRoot? Instance { get; private set; }

        AppSettings _settings = null!;
        ControllerManager? _manager;
        KeyDisplayRecorder _recorder = null!;
        Viewer3DController _viewer3D = null!;
        KeyDisplayScreen _keyDisplayScreen = null!;

        RectTransform _uiRoot = null!;
        RectTransform _previewLayer = null!;
        RectTransform _menuPanel = null!;
        RectTransform _settingsPanel = null!;
        TextMeshProUGUI _titleText = null!;
        TextMeshProUGUI _statusText = null!;

        AppScreen _screen = AppScreen.MainMenu;

        public AppSettings Settings => _settings;
        public AppScreen Screen => _screen;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            AppFonts.EnsureInitialized();
            _settings = AppSettings.Load();

            _recorder = new KeyDisplayRecorder
            {
                RecordMode = _settings.RecordMode,
                StickDeadZone = _settings.StickDeadZone,
            };

            _manager = FindFirstObjectByType<ControllerManager>();

            BuildCanvas();

            var viewer3DObject = new GameObject("Viewer3D");
            viewer3DObject.transform.SetParent(transform, false);
            _viewer3D = viewer3DObject.AddComponent<Viewer3DController>();
            _viewer3D.Initialize(_settings, Camera.main, CollectVisualizers());

            var keyDisplayObject = new GameObject("KeyDisplay");
            keyDisplayObject.transform.SetParent(transform, false);
            _keyDisplayScreen = keyDisplayObject.AddComponent<KeyDisplayScreen>();
            _keyDisplayScreen.Initialize(_settings, _recorder, _previewLayer);

            SetScreen(AppScreen.MainMenu);
        }

        IEnumerable<AbstractUnityVisualizer> CollectVisualizers()
        {
            if (_manager != null && _manager.Visualizers.Count > 0) { return _manager.Visualizers; }
            return FindObjectsByType<AbstractUnityVisualizer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SetScreen(_screen == AppScreen.MainMenu ? AppScreen.Viewer3D : AppScreen.MainMenu);
            }

            var state = _manager != null ? _manager.CurrentReceiver?.ControllerState : null;
            if (_screen == AppScreen.KeyDisplay2D) { _recorder.Update(Time.unscaledDeltaTime, state); }

            UpdateStatusText(state != null);
        }

        void UpdateStatusText(bool connected)
        {
            var spout = SpoutBackend.IsAvailable
                ? (_settings.SpoutEnabled ? Loc.T("Spout 送信中", "Spout sending") : Loc.T("Spout 停止", "Spout off"))
                : Loc.T("Spout 利用不可", "Spout unavailable");
            var connection = connected ? Loc.T("接続中", "Connected") : Loc.T("未接続", "Disconnected");
            _statusText.text = connection + "  /  " + spout;
        }

        // ------------------------------------------------------------ UI 構築

        void BuildCanvas()
        {
            var canvasObject = new GameObject("AppCanvas", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            _uiRoot = (RectTransform)canvasObject.transform;

            _previewLayer = UIFactory.CreateRect("PreviewLayer", _uiRoot).FillParent();
            _previewLayer.offsetMin = new Vector2(40f, 40f);
            _previewLayer.offsetMax = new Vector2(-40f, -110f);

            BuildTopBar();
            BuildMenuPanel();
            _settingsPanel = new SettingsView(this, _settings, _uiRoot).Root;
        }

        void BuildTopBar()
        {
            var bar = UIFactory.CreatePanel("TopBar", _uiRoot, UIFactory.Background);
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(0f, 1f);
            bar.rectTransform.pivot = new Vector2(0f, 1f);
            bar.rectTransform.anchoredPosition = new Vector2(16f, -16f);
            bar.rectTransform.SetSize(880f, 64f);

            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(12, 12, 8, 8);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            _titleText = UIFactory.CreateText("Title", bar.transform, "VisualSpyViewer", 22f, UIFactory.Text);
            _titleText.gameObject.SetLayoutSize(280f, 40f);
            _titleText.fontStyle = FontStyles.Bold;

            UIFactory.CreateButton("Menu", bar.transform, Loc.T("メニュー", "Menu"), () => SetScreen(AppScreen.MainMenu), 18f)
                .gameObject.SetLayoutSize(120f, 40f);
            UIFactory.CreateButton("Viewer3D", bar.transform, Loc.T("3D", "3D"), () => SetScreen(AppScreen.Viewer3D), 18f)
                .gameObject.SetLayoutSize(90f, 40f);
            UIFactory.CreateButton("KeyDisplay", bar.transform, Loc.T("2D キー", "2D Keys"), () => SetScreen(AppScreen.KeyDisplay2D), 18f)
                .gameObject.SetLayoutSize(140f, 40f);
            UIFactory.CreateButton("Settings", bar.transform, Loc.T("設定", "Settings"), () => SetScreen(AppScreen.Settings), 18f)
                .gameObject.SetLayoutSize(120f, 40f);

            _statusText = UIFactory.CreateText("Status", _uiRoot, string.Empty, 18f, UIFactory.SubText);
            _statusText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _statusText.rectTransform.anchorMax = new Vector2(0f, 0f);
            _statusText.rectTransform.pivot = new Vector2(0f, 0f);
            _statusText.rectTransform.anchoredPosition = new Vector2(20f, 16f);
            _statusText.rectTransform.SetSize(600f, 28f);
        }

        void BuildMenuPanel()
        {
            var panel = UIFactory.CreatePanel("MainMenu", _uiRoot, UIFactory.Background);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            panel.rectTransform.anchoredPosition = Vector2.zero;
            panel.rectTransform.SetSize(560f, 520f);
            _menuPanel = panel.rectTransform;

            var content = UIFactory.CreateVerticalGroup("Content", panel.transform, 14f, new RectOffset(36, 36, 32, 32));
            content.FillParent();

            var title = UIFactory.CreateText("Title", content, "VisualSpyViewer", 40f, UIFactory.Text, TextAlignmentOptions.Center);
            title.gameObject.SetLayoutSize(0f, 56f);
            title.fontStyle = FontStyles.Bold;

            var subtitle = UIFactory.CreateText("Subtitle", content, Loc.T("表示するモードを選んでください", "Choose a mode"), 18f, UIFactory.SubText, TextAlignmentOptions.Center);
            subtitle.gameObject.SetLayoutSize(0f, 30f);

            UIFactory.CreateButton("Viewer3D", content, Loc.T("3D コントローラービュー", "3D Controller View"), () => SetScreen(AppScreen.Viewer3D))
                .gameObject.SetLayoutSize(0f, 68f);
            UIFactory.CreateButton("KeyDisplay", content, Loc.T("2D キーディスプレイ", "2D Key Display"), () => SetScreen(AppScreen.KeyDisplay2D))
                .gameObject.SetLayoutSize(0f, 68f);
            UIFactory.CreateButton("Settings", content, Loc.T("設定", "Settings"), () => SetScreen(AppScreen.Settings))
                .gameObject.SetLayoutSize(0f, 68f);
            UIFactory.CreateButton("Quit", content, Loc.T("終了", "Quit"), Quit)
                .gameObject.SetLayoutSize(0f, 68f);

            var hint = UIFactory.CreateText("Hint", content, Loc.T("Esc でメニューと 3D ビューを行き来できます", "Esc toggles menu / 3D view"), 15f, UIFactory.SubText, TextAlignmentOptions.Center);
            hint.gameObject.SetLayoutSize(0f, 24f);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------ 画面遷移

        public void SetScreen(AppScreen screen)
        {
            _screen = screen;

            _menuPanel.gameObject.SetActive(screen == AppScreen.MainMenu);
            _settingsPanel.gameObject.SetActive(screen == AppScreen.Settings);

            _viewer3D.SetActive(screen == AppScreen.Viewer3D);
            _keyDisplayScreen.SetActive(screen == AppScreen.KeyDisplay2D);

            if (screen == AppScreen.KeyDisplay2D) { _recorder.Clear(); }

            _titleText.SetText(screen switch
            {
                AppScreen.Viewer3D => Loc.T("VisualSpyViewer - 3D ビュー", "VisualSpyViewer - 3D View"),
                AppScreen.KeyDisplay2D => Loc.T("VisualSpyViewer - キーディスプレイ", "VisualSpyViewer - Key Display"),
                AppScreen.Settings => Loc.T("VisualSpyViewer - 設定", "VisualSpyViewer - Settings"),
                _ => "VisualSpyViewer",
            });
        }

        /// 設定 UI から変更が入ったときに全体へ反映する
        public void ApplySettings()
        {
            _recorder.RecordMode = _settings.RecordMode;
            _recorder.StickDeadZone = _settings.StickDeadZone;
            _recorder.Clear();

            _viewer3D.ApplySettings();
            _keyDisplayScreen.ApplySettings();
        }

        public void SaveSettings()
        {
            _settings.Save();
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; }
        }
    }
}
