#nullable enable
using Klak.Spout;
using SwitchControllerVisualizer.App;
using UnityEngine;

namespace SwitchControllerVisualizer.App.Spout
{
    /*
        KlakSpout を使った ITextureSender の実装。
        アセンブリ定義の versionDefines により、KlakSpout が入っているときだけコンパイルされる。
    */
    public static class KlakSpoutBackend
    {
        const string ResourcesName = "VisualSpyViewerSpoutResources";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            if (Application.platform is not (RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor))
            {
                Debug.Log("[VisualSpyViewer] Spout は Windows でのみ利用できます。");
                return;
            }
            SpoutBackend.Factory = host => new KlakTextureSender(host);
        }

        static SpoutResources? _resources;

        internal static SpoutResources? Resources()
        {
            if (_resources != null) { return _resources; }

            _resources = UnityEngine.Resources.Load<SpoutResources>(ResourcesName);
            if (_resources != null) { return _resources; }

            // Resources に置いた asset が壊れている場合の保険
            var shader = Shader.Find("Hidden/Klak/Spout/Blit");
            if (shader == null)
            {
                Debug.LogError("[VisualSpyViewer] Spout の Blit シェーダーが見つかりませんでした。");
                return null;
            }
            _resources = ScriptableObject.CreateInstance<SpoutResources>();
            _resources.blitShader = shader;
            return _resources;
        }
    }

    sealed class KlakTextureSender : ITextureSender
    {
        readonly GameObject _holder;
        readonly SpoutSender _sender;
        bool _active;

        public KlakTextureSender(GameObject host)
        {
            // OnEnable が走る前に設定を終えたいので、非アクティブな子オブジェクトへ載せる
            _holder = new GameObject("SpoutSender");
            _holder.transform.SetParent(host.transform, false);
            _holder.SetActive(false);

            _sender = _holder.AddComponent<SpoutSender>();
            _sender.SetResources(KlakSpoutBackend.Resources());
            _sender.captureMethod = CaptureMethod.Texture;
            _sender.keepAlpha = true;
        }

        public void SetSourceTexture(Texture? texture)
        {
            if (_sender == null) { return; }
            _sender.sourceTexture = texture;
            ApplyActive();
        }

        public void SetSenderName(string senderName)
        {
            if (_sender == null || string.IsNullOrWhiteSpace(senderName)) { return; }
            if (_sender.spoutName == senderName) { return; }
            _sender.spoutName = senderName;
        }

        public void SetActive(bool active)
        {
            _active = active;
            ApplyActive();
        }

        void ApplyActive()
        {
            if (_holder == null) { return; }
            _holder.SetActive(_active && _sender != null && _sender.sourceTexture != null);
        }

        public void Dispose()
        {
            if (_holder == null) { return; }
            Object.Destroy(_holder);
        }
    }
}
