#nullable enable
using UnityEngine;

namespace SwitchControllerVisualizer.App
{
    /*
        ProjectSettings/TagManager.asset に追加したレイヤーを参照する。
        レイヤーが無い環境でも落ちないように -1 を返す。
    */
    public static class AppLayers
    {
        public const string ControllerModelName = "ControllerModel";
        public const string KeyDisplayName = "KeyDisplay";

        static int _controllerModel = -2;
        static int _keyDisplay = -2;

        public static int ControllerModel
        {
            get
            {
                if (_controllerModel == -2) { _controllerModel = LayerMask.NameToLayer(ControllerModelName); }
                return _controllerModel;
            }
        }

        public static int KeyDisplay
        {
            get
            {
                if (_keyDisplay == -2) { _keyDisplay = LayerMask.NameToLayer(KeyDisplayName); }
                return _keyDisplay;
            }
        }

        public static void SetLayerRecursively(GameObject target, int layer)
        {
            if (layer < 0) { return; }
            target.layer = layer;
            for (var i = 0; i < target.transform.childCount; i += 1)
            {
                SetLayerRecursively(target.transform.GetChild(i).gameObject, layer);
            }
        }
    }
}
