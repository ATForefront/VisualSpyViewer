#nullable enable
using UnityEngine;

namespace SwitchControllerVisualizer.App
{
    /*
        アルファ付き RenderTexture を保持し、必要なら Spout へ流す出力面。
        画面プレビューも同じ RenderTexture を表示するので、見たままが OBS へ送られる。
    */
    public sealed class OutputSurface : MonoBehaviour
    {
        RenderTexture? _texture;
        ITextureSender? _sender;
        bool _spoutRequested;
        string _senderName = "VisualSpyViewer";

        public RenderTexture? Texture => _texture;

        public RenderTexture EnsureTexture(int width, int height)
        {
            width = Mathf.Clamp(width, 64, 7680);
            height = Mathf.Clamp(height, 64, 4320);

            if (_texture != null && _texture.width == width && _texture.height == height) { return _texture; }

            ReleaseTexture();
            _texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
            {
                name = name + " Output",
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false,
            };
            _texture.Create();

            _sender?.SetSourceTexture(_texture);
            return _texture;
        }

        public void SetSenderName(string senderName)
        {
            _senderName = senderName;
            _sender?.SetSenderName(senderName);
        }

        public void SetSpoutEnabled(bool enabled)
        {
            _spoutRequested = enabled;

            if (enabled && _sender == null && SpoutBackend.IsAvailable)
            {
                _sender = SpoutBackend.Create(gameObject);
                _sender?.SetSenderName(_senderName);
                _sender?.SetSourceTexture(_texture);
            }

            _sender?.SetActive(_spoutRequested);
        }

        void ReleaseTexture()
        {
            if (_texture == null) { return; }
            _sender?.SetSourceTexture(null);
            _texture.Release();
            Destroy(_texture);
            _texture = null;
        }

        void OnDestroy()
        {
            _sender?.Dispose();
            _sender = null;
            ReleaseTexture();
        }
    }
}
