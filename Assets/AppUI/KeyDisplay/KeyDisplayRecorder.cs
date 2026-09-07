#nullable enable
using System;
using UnityEngine;

namespace SwitchControllerVisualizer.App.KeyDisplay
{
    public sealed class KeyDisplayEntry
    {
        public InputSnapshot Snapshot;
        /// この入力が続いているフレーム数 ( 60fps 基準 )
        public int FrameCount;
        /// 記録開始からの通し番号 ( 60fps 基準のフレーム番号 )
        public int FrameIndex;
    }

    /*
        60fps を基準にコントローラーの状態をサンプリングし、キーディスプレイの行を作る。

        実際のレポート受信間隔や Unity のフレームレートは 60fps とは限らないので、
        経過時間を 1/60 秒ずつ消費しながら固定ステップで進める。
    */
    public sealed class KeyDisplayRecorder
    {
        public const float FrameSeconds = 1f / 60f;
        // ウィンドウ復帰直後などに大量のフレームを一気に流し込まないための上限
        const float MaxAccumulatedSeconds = 0.25f;
        const int MaxFrameCount = 9999;

        public KeyDisplayRecordMode RecordMode = KeyDisplayRecordMode.OnChange;
        public float StickDeadZone = 0.5f;

        /// 新しい行が生まれたとき
        public event Action<KeyDisplayEntry>? EntryAdded;
        /// 末尾の行のフレーム数が伸びたとき
        public event Action<KeyDisplayEntry>? EntryUpdated;
        /// 記録をリセットしたとき
        public event Action? Cleared;

        float _accumulator;
        int _frameIndex;
        KeyDisplayEntry? _current;

        public KeyDisplayEntry? Current => _current;
        public int FrameIndex => _frameIndex;

        public void Clear()
        {
            _accumulator = 0f;
            _frameIndex = 0;
            _current = null;
            Cleared?.Invoke();
        }

        public void Update(float deltaSeconds, ControllerState? state)
        {
            if (state is null)
            {
                // 接続されていない間は時間を進めない ( 復帰時に大量の行が出るのを防ぐ )
                _accumulator = 0f;
                return;
            }

            _accumulator += deltaSeconds;
            if (_accumulator > MaxAccumulatedSeconds) { _accumulator = MaxAccumulatedSeconds; }

            while (_accumulator >= FrameSeconds)
            {
                _accumulator -= FrameSeconds;
                Step(InputSnapshot.Capture(state, StickDeadZone));
            }
        }

        void Step(InputSnapshot snapshot)
        {
            _frameIndex += 1;

            if (RecordMode == KeyDisplayRecordMode.EveryFrame)
            {
                PushEntry(snapshot);
                return;
            }

            if (_current is not null && _current.Snapshot.Equals(snapshot))
            {
                if (_current.FrameCount < MaxFrameCount) { _current.FrameCount += 1; }
                EntryUpdated?.Invoke(_current);
                return;
            }

            PushEntry(snapshot);
        }

        void PushEntry(InputSnapshot snapshot)
        {
            _current = new KeyDisplayEntry { Snapshot = snapshot, FrameCount = 1, FrameIndex = _frameIndex };
            EntryAdded?.Invoke(_current);
        }
    }
}
