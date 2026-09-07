#nullable enable
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App.KeyDisplay
{
    /*
        2D キーディスプレイの表示一式。

        専用レイヤーの Canvas を専用カメラで RenderTexture に描き、
        その RenderTexture を画面プレビューにも Spout 出力にも使う。
    */
    public sealed class KeyDisplayScreen : MonoBehaviour
    {
        AppSettings _settings = null!;
        Camera _camera = null!;
        Canvas _canvas = null!;
        CanvasScaler _scaler = null!;
        RectTransform _canvasRect = null!;
        OutputSurface _surface = null!;
        KeyDisplayView _view = null!;
        RawImage _preview = null!;

        public OutputSurface Surface => _surface;
        public KeyDisplayView View => _view;

        public void Initialize(AppSettings settings, KeyDisplayRecorder recorder, RectTransform previewParent)
        {
            _settings = settings;

            var cameraObject = new GameObject("KeyDisplayCamera");
            cameraObject.transform.SetParent(transform, false);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 5f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 100f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = AppLayers.KeyDisplay >= 0 ? 1 << AppLayers.KeyDisplay : 0;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.depth = -50f;
            _camera.enabled = false;

            var cameraData = _camera.GetUniversalAdditionalCameraData();
            cameraData.renderType = CameraRenderType.Base;
            cameraData.renderPostProcessing = false;
            cameraData.antialiasing = AntialiasingMode.None;
            cameraData.renderShadows = false;

            var canvasObject = new GameObject("KeyDisplayCanvas", typeof(RectTransform));
            canvasObject.layer = Mathf.Max(0, AppLayers.KeyDisplay);
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _camera;
            _canvas.planeDistance = 10f;
            _scaler = canvasObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _scaler.scaleFactor = 1f;
            _canvasRect = (RectTransform)canvasObject.transform;

            var viewObject = new GameObject("KeyDisplayView");
            viewObject.transform.SetParent(transform, false);
            _view = viewObject.AddComponent<KeyDisplayView>();
            _view.Initialize(settings, recorder, _canvasRect);

            var surfaceObject = new GameObject("KeyDisplayOutput");
            surfaceObject.transform.SetParent(transform, false);
            _surface = surfaceObject.AddComponent<OutputSurface>();

            _preview = UIFactory.CreateRect("KeyDisplayPreview", previewParent).gameObject.AddComponent<RawImage>();
            _preview.raycastTarget = false;
            _preview.rectTransform.FillParent();
            var fitter = _preview.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)settings.OutputWidth / Mathf.Max(1, settings.OutputHeight);

            ApplySettings();
            SetActive(false);
        }

        public void SetActive(bool isActive)
        {
            _camera.enabled = isActive;
            _canvas.gameObject.SetActive(isActive);
            _preview.gameObject.SetActive(isActive);
            if (isActive) { ApplySettings(); }
            else { _surface.SetSpoutEnabled(false); }
        }

        public void ApplySettings()
        {
            var texture = _surface.EnsureTexture(_settings.OutputWidth, _settings.OutputHeight);
            _camera.targetTexture = texture;
            _preview.texture = texture;

            var fitter = _preview.GetComponent<AspectRatioFitter>();
            if (fitter != null) { fitter.aspectRatio = (float)texture.width / Mathf.Max(1, texture.height); }

            _surface.SetSenderName(_settings.SpoutKeyDisplayName);
            _surface.SetSpoutEnabled(_camera.enabled && _settings.SpoutEnabled);

            _view.ApplySettings();
        }
    }
}
