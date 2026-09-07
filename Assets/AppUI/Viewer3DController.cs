#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SwitchControllerVisualizer.App
{
    /*
        3D モデル表示まわり。

        - 画面に映る背景を青 / 緑 / 任意色で塗る ( クロマキー用 )
        - 3D モデル以外をアルファに落とした絵を作るキャプチャ用カメラを持ち、Spout へ流す
    */
    public sealed class Viewer3DController : MonoBehaviour
    {
        AppSettings _settings = null!;
        Camera? _mainCamera;
        Camera? _captureCamera;
        OutputSurface _surface = null!;

        readonly List<Transform> _controllerRoots = new();
        readonly List<Renderer> _hiddenRenderers = new();

        CameraClearFlags _originalClearFlags;
        Color _originalBackgroundColor;
        bool _isActive;

        public OutputSurface Surface => _surface;

        public void Initialize(AppSettings settings, Camera? mainCamera, IEnumerable<AbstractUnityVisualizer> visualizers)
        {
            _settings = settings;
            _mainCamera = mainCamera;

            if (_mainCamera != null)
            {
                _originalClearFlags = _mainCamera.clearFlags;
                _originalBackgroundColor = _mainCamera.backgroundColor;
            }

            foreach (var visualizer in visualizers)
            {
                if (visualizer == null) { continue; }
                var root = visualizer.transform.root;
                if (_controllerRoots.Contains(root)) { continue; }
                _controllerRoots.Add(root);
                AppLayers.SetLayerRecursively(root.gameObject, AppLayers.ControllerModel);
            }

            var surfaceObject = new GameObject("Viewer3DOutput");
            surfaceObject.transform.SetParent(transform, false);
            _surface = surfaceObject.AddComponent<OutputSurface>();

            CreateCaptureCamera();
            ApplySettings();
            SetActive(false);
        }

        void CreateCaptureCamera()
        {
            if (_mainCamera == null) { return; }

            var go = new GameObject("ControllerCaptureCamera");
            go.transform.SetParent(_mainCamera.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            _captureCamera = go.AddComponent<Camera>();
            _captureCamera.CopyFrom(_mainCamera);
            _captureCamera.clearFlags = CameraClearFlags.SolidColor;
            // アルファ 0 で塗ることで 3D モデル以外が透明になる
            _captureCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _captureCamera.cullingMask = AppLayers.ControllerModel >= 0 ? 1 << AppLayers.ControllerModel : _mainCamera.cullingMask;
            _captureCamera.allowHDR = false;
            _captureCamera.allowMSAA = false;
            _captureCamera.depth = _mainCamera.depth - 10f;
            _captureCamera.enabled = false;

            var data = _captureCamera.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Base;
            // ポストプロセスはアルファを潰すので使わない
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
            data.renderShadows = false;
        }

        public void SetActive(bool isActive)
        {
            _isActive = isActive;
            ApplySettings();
        }

        public void ApplySettings()
        {
            ApplyBackground();
            ApplyCapture();
        }

        void ApplyBackground()
        {
            if (_mainCamera == null) { return; }

            if (!_isActive)
            {
                _mainCamera.clearFlags = _originalClearFlags;
                _mainCamera.backgroundColor = _originalBackgroundColor;
                RestoreEnvironment();
                return;
            }

            _mainCamera.clearFlags = CameraClearFlags.SolidColor;
            _mainCamera.backgroundColor = _settings.ResolveBackgroundColor();

            if (_settings.HideEnvironment) { HideEnvironment(); }
            else { RestoreEnvironment(); }
        }

        void ApplyCapture()
        {
            if (_captureCamera == null) { return; }

            var wantSpout = _isActive && _settings.SpoutEnabled;
            if (!wantSpout)
            {
                _captureCamera.enabled = false;
                _captureCamera.targetTexture = null;
                _surface.SetSpoutEnabled(false);
                return;
            }

            // 画角などはメインカメラに追従させる
            var texture = _surface.EnsureTexture(_settings.OutputWidth, _settings.OutputHeight);
            _captureCamera.targetTexture = texture;
            _captureCamera.enabled = true;
            _surface.SetSenderName(_settings.Spout3DName);
            _surface.SetSpoutEnabled(true);
        }

        void LateUpdate()
        {
            if (_captureCamera == null || _mainCamera == null || !_captureCamera.enabled) { return; }
            _captureCamera.fieldOfView = _mainCamera.fieldOfView;
            _captureCamera.nearClipPlane = _mainCamera.nearClipPlane;
            _captureCamera.farClipPlane = _mainCamera.farClipPlane;
            _captureCamera.orthographic = _mainCamera.orthographic;
            _captureCamera.orthographicSize = _mainCamera.orthographicSize;
        }

        void HideEnvironment()
        {
            RestoreEnvironment();

            var renderers = FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var renderer in renderers)
            {
                if (!renderer.enabled) { continue; }
                if (IsControllerPart(renderer.transform)) { continue; }
                renderer.enabled = false;
                _hiddenRenderers.Add(renderer);
            }
        }

        void RestoreEnvironment()
        {
            foreach (var renderer in _hiddenRenderers)
            {
                if (renderer == null) { continue; }
                renderer.enabled = true;
            }
            _hiddenRenderers.Clear();
        }

        bool IsControllerPart(Transform target)
        {
            foreach (var root in _controllerRoots)
            {
                if (root == null) { continue; }
                if (target == root || target.IsChildOf(root)) { return true; }
            }
            return false;
        }

        void OnDestroy()
        {
            RestoreEnvironment();
            if (_captureCamera != null) { _captureCamera.targetTexture = null; }
        }
    }
}
