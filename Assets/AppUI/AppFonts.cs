#nullable enable
using System;
using TMPro;
using UnityEngine;

namespace SwitchControllerVisualizer.App
{
    /*
        既定の TMP フォント (LiberationSans) には日本語グリフが無いため、
        OS にインストールされている日本語フォントを探してフォールバックに登録する。
        見つからない環境では英語表記へ切り替える ( Loc を参照 ) 。
    */
    public static class AppFonts
    {
        static readonly string[] CandidateFamilies =
        {
            "Yu Gothic UI",
            "Yu Gothic",
            "Meiryo",
            "MS Gothic",
            "Noto Sans CJK JP",
            "Noto Sans JP",
            "Hiragino Sans",
            "IPAGothic",
            "TakaoGothic",
            "VL Gothic",
        };

        static bool _initialized;

        public static bool JapaneseAvailable { get; private set; }
        public static TMP_FontAsset? JapaneseFont { get; private set; }

        public static void EnsureInitialized()
        {
            if (_initialized) { return; }
            _initialized = true;

            var defaultFont = TMP_Settings.defaultFontAsset;
            if (defaultFont == null) { return; }

            foreach (var family in CandidateFamilies)
            {
                TMP_FontAsset? created = null;
                try { created = TMP_FontAsset.CreateFontAsset(family, "Regular", 90); }
                catch (Exception e) { Debug.LogWarning($"[VisualSpyViewer] font '{family}' load failed: {e.Message}"); }

                if (created == null) { continue; }

                created.name = "VisualSpyViewer JP Fallback (" + family + ")";
                defaultFont.fallbackFontAssetTable ??= new();
                defaultFont.fallbackFontAssetTable.Add(created);
                JapaneseFont = created;
                JapaneseAvailable = true;
                return;
            }

            Debug.Log("[VisualSpyViewer] 日本語フォントが見つからなかったため UI は英語表記になります。");
        }
    }

    /*
        日本語フォントが使える環境なら日本語、そうでなければ英語を返すだけの簡易ローカライズ。
    */
    public static class Loc
    {
        public static string T(string japanese, string english)
            => AppFonts.JapaneseAvailable ? japanese : english;
    }
}
