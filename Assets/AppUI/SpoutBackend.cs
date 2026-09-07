#nullable enable
using System;
using UnityEngine;

namespace SwitchControllerVisualizer.App
{
    /*
        Spout 送信の抽象化。

        KlakSpout は Windows 専用かつ任意の依存なので、実装は別アセンブリ
        ( controller-visualizer.app.spout ) に置き、そこから自己登録させる。
        パッケージが無い環境ではここが null のままになり、UI 側で無効表示になるだけ。
    */
    public interface ITextureSender : IDisposable
    {
        void SetSourceTexture(Texture? texture);
        void SetSenderName(string senderName);
        void SetActive(bool active);
    }

    public static class SpoutBackend
    {
        public static Func<GameObject, ITextureSender>? Factory;

        public static bool IsAvailable => Factory != null;

        public static ITextureSender? Create(GameObject host)
            => Factory?.Invoke(host);
    }
}
