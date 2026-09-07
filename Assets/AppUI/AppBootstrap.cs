#nullable enable
using UnityEngine;

namespace SwitchControllerVisualizer.App
{
    /*
        シーンへコンポーネントを置かずにアプリ UI を起動する。
        既存の MainScene / Managers.prefab へ手を入れずに済ませるための仕組み。
    */
    public static class AppBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            if (AppRoot.Instance != null) { return; }
            var go = new GameObject("VisualSpyViewer App");
            go.AddComponent<AppRoot>();
        }
    }
}
