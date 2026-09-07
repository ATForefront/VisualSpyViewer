#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App.KeyDisplay
{
    /*
        キーディスプレイの描画。行は下に追加され、古い行が上へ流れていく。

        表示用の Canvas は専用カメラ + RenderTexture 経由で描かれるので、
        画面プレビューと Spout 出力がまったく同じ絵になる。
    */
    public sealed class KeyDisplayView : MonoBehaviour
    {
        readonly List<KeyDisplayRow> _rows = new();

        AppSettings _settings = null!;
        KeyDisplayRecorder _recorder = null!;
        RectTransform _content = null!;
        Image _background = null!;

        public void Initialize(AppSettings settings, KeyDisplayRecorder recorder, RectTransform parent)
        {
            _settings = settings;
            _recorder = recorder;

            _background = UIFactory.CreatePanel("KeyDisplayBackground", parent, settings.KeyDisplayBackgroundColor);
            _background.raycastTarget = false;
            _background.rectTransform.FillParent();

            _content = UIFactory.CreateVerticalGroup("Rows", _background.transform, 4f, new RectOffset(12, 12, 12, 12));
            _content.anchorMin = new Vector2(0f, 0f);
            _content.anchorMax = new Vector2(1f, 0f);
            _content.pivot = new Vector2(0.5f, 0f);
            _content.anchoredPosition = Vector2.zero;
            var fitter = _content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = _content.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.LowerLeft;

            _recorder.EntryAdded += OnEntryAdded;
            _recorder.EntryUpdated += OnEntryUpdated;
            _recorder.Cleared += ClearRows;
        }

        void OnDestroy()
        {
            if (_recorder == null) { return; }
            _recorder.EntryAdded -= OnEntryAdded;
            _recorder.EntryUpdated -= OnEntryUpdated;
            _recorder.Cleared -= ClearRows;
        }

        public void ApplySettings()
        {
            _background.color = _settings.KeyDisplayBackgroundColor;
            _background.raycastTarget = false;
            ClearRows();
        }

        public void ClearRows()
        {
            foreach (var row in _rows)
            {
                if (row.Root != null) { Destroy(row.Root.gameObject); }
            }
            _rows.Clear();
        }

        void OnEntryAdded(KeyDisplayEntry entry)
        {
            var row = KeyDisplayRow.Build(_content, entry, _settings);
            if (_rows.Count > 0) { _rows[^1].SetHighlight(false); }
            row.SetHighlight(true);
            _rows.Add(row);

            var maxRows = Mathf.Max(1, _settings.MaxRows);
            while (_rows.Count > maxRows)
            {
                var oldest = _rows[0];
                _rows.RemoveAt(0);
                if (oldest.Root != null) { Destroy(oldest.Root.gameObject); }
            }
        }

        void OnEntryUpdated(KeyDisplayEntry entry)
        {
            if (_rows.Count == 0) { return; }
            var number = _settings.RecordMode == KeyDisplayRecordMode.EveryFrame ? entry.FrameIndex : entry.FrameCount;
            _rows[^1].SetFrameNumber(number);
        }
    }
}
