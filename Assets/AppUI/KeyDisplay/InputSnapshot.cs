#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SwitchControllerVisualizer.App.KeyDisplay
{
    [Flags]
    public enum ControllerButton : uint
    {
        None = 0,
        A = 1u << 0,
        B = 1u << 1,
        X = 1u << 2,
        Y = 1u << 3,
        L = 1u << 4,
        R = 1u << 5,
        ZL = 1u << 6,
        ZR = 1u << 7,
        SystemL = 1u << 8,
        SystemR = 1u << 9,
        LStickClick = 1u << 10,
        RStickClick = 1u << 11,
        Home = 1u << 12,
        Capture = 1u << 13,
        C = 1u << 14,
        GL = 1u << 15,
        GR = 1u << 16,
    }

    /*
        8 方向 + ニュートラル。テンキー表記に対応する。
    */
    public enum Direction8
    {
        Neutral = 0,
        Up,
        UpRight,
        Right,
        DownRight,
        Down,
        DownLeft,
        Left,
        UpLeft,
    }

    public static class DirectionUtility
    {
        public static int ToNumpad(this Direction8 direction) => direction switch
        {
            Direction8.Up => 8,
            Direction8.UpRight => 9,
            Direction8.Right => 6,
            Direction8.DownRight => 3,
            Direction8.Down => 2,
            Direction8.DownLeft => 1,
            Direction8.Left => 4,
            Direction8.UpLeft => 7,
            _ => 5,
        };

        /// 上を 0 度として時計回りの角度。 Neutral では 0 を返す。
        public static float ToDegree(this Direction8 direction) => direction switch
        {
            Direction8.Up => 0f,
            Direction8.UpRight => 45f,
            Direction8.Right => 90f,
            Direction8.DownRight => 135f,
            Direction8.Down => 180f,
            Direction8.DownLeft => 225f,
            Direction8.Left => 270f,
            Direction8.UpLeft => 315f,
            _ => 0f,
        };

        public static Direction8 FromAxis(float x, float y, float deadZone)
        {
            var right = x >= deadZone;
            var left = x <= -deadZone;
            var up = y >= deadZone;
            var down = y <= -deadZone;
            return FromBool(up, down, left, right);
        }

        public static Direction8 FromBool(bool up, bool down, bool left, bool right)
        {
            // 同時押しは相殺する
            if (up && down) { up = down = false; }
            if (left && right) { left = right = false; }

            if (up && right) { return Direction8.UpRight; }
            if (up && left) { return Direction8.UpLeft; }
            if (down && right) { return Direction8.DownRight; }
            if (down && left) { return Direction8.DownLeft; }
            if (up) { return Direction8.Up; }
            if (down) { return Direction8.Down; }
            if (left) { return Direction8.Left; }
            if (right) { return Direction8.Right; }
            return Direction8.Neutral;
        }
    }

    /*
        ある 1 フレームのコントローラー状態を、キーディスプレイで比較できる粒度に落としたもの。
    */
    public readonly struct InputSnapshot : IEquatable<InputSnapshot>
    {
        public readonly ControllerButton Buttons;
        public readonly Direction8 DPad;
        public readonly Direction8 LStick;
        public readonly Direction8 RStick;

        public InputSnapshot(ControllerButton buttons, Direction8 dPad, Direction8 lStick, Direction8 rStick)
        {
            Buttons = buttons;
            DPad = dPad;
            LStick = lStick;
            RStick = rStick;
        }

        /// 格ゲー表記で使う「方向」。十字キーを優先し、無ければ左スティックを使う。
        public Direction8 MainDirection => DPad != Direction8.Neutral ? DPad : LStick;

        public bool IsNeutral => Buttons == ControllerButton.None
            && DPad == Direction8.Neutral
            && LStick == Direction8.Neutral
            && RStick == Direction8.Neutral;

        public bool Equals(InputSnapshot other)
            => Buttons == other.Buttons && DPad == other.DPad && LStick == other.LStick && RStick == other.RStick;

        public override bool Equals(object? obj) => obj is InputSnapshot other && Equals(other);

        public override int GetHashCode()
            => ((int)Buttons * 397) ^ ((int)DPad << 16) ^ ((int)LStick << 8) ^ (int)RStick;

        public static InputSnapshot Capture(ControllerState state, float deadZone)
        {
            var standard = state.Standard;
            var buttons = ControllerButton.None;
            if (standard.A) { buttons |= ControllerButton.A; }
            if (standard.B) { buttons |= ControllerButton.B; }
            if (standard.X) { buttons |= ControllerButton.X; }
            if (standard.Y) { buttons |= ControllerButton.Y; }
            if (standard.L) { buttons |= ControllerButton.L; }
            if (standard.R) { buttons |= ControllerButton.R; }
            if (standard.ZL) { buttons |= ControllerButton.ZL; }
            if (standard.ZR) { buttons |= ControllerButton.ZR; }
            if (standard.SystemL) { buttons |= ControllerButton.SystemL; }
            if (standard.SystemR) { buttons |= ControllerButton.SystemR; }
            if (standard.LStickClick) { buttons |= ControllerButton.LStickClick; }
            if (standard.RStickClick) { buttons |= ControllerButton.RStickClick; }

            var switchExtension = state.GetExtentState<SwitchControllerExtension>();
            if (switchExtension is not null)
            {
                if (switchExtension.Home) { buttons |= ControllerButton.Home; }
                if (switchExtension.Capture) { buttons |= ControllerButton.Capture; }
                if (switchExtension.C) { buttons |= ControllerButton.C; }
                if (switchExtension.GL) { buttons |= ControllerButton.GL; }
                if (switchExtension.GR) { buttons |= ControllerButton.GR; }
            }

            var dPad = DirectionUtility.FromBool(standard.Up, standard.Down, standard.Left, standard.Right);
            var lStick = DirectionUtility.FromAxis(standard.LStickX, standard.LStickY, deadZone);
            var rStick = DirectionUtility.FromAxis(standard.RStickX, standard.RStickY, deadZone);
            return new InputSnapshot(buttons, dPad, lStick, rStick);
        }

        static readonly (ControllerButton button, string label)[] ButtonOrder =
        {
            (ControllerButton.A, "A"),
            (ControllerButton.B, "B"),
            (ControllerButton.X, "X"),
            (ControllerButton.Y, "Y"),
            (ControllerButton.L, "L"),
            (ControllerButton.R, "R"),
            (ControllerButton.ZL, "ZL"),
            (ControllerButton.ZR, "ZR"),
            (ControllerButton.LStickClick, "LS"),
            (ControllerButton.RStickClick, "RS"),
            (ControllerButton.SystemL, "-"),
            (ControllerButton.SystemR, "+"),
            (ControllerButton.Home, "H"),
            (ControllerButton.Capture, "CAP"),
            (ControllerButton.C, "C"),
            (ControllerButton.GL, "GL"),
            (ControllerButton.GR, "GR"),
        };

        public void AppendPressedButtons(List<(ControllerButton button, string label)> buffer)
        {
            foreach (var entry in ButtonOrder)
            {
                if ((Buttons & entry.button) != 0) { buffer.Add(entry); }
            }
        }

        public static Color ButtonColor(ControllerButton button) => button switch
        {
            ControllerButton.A => new Color(0.95f, 0.35f, 0.30f, 1f),
            ControllerButton.B => new Color(0.98f, 0.80f, 0.25f, 1f),
            ControllerButton.X => new Color(0.35f, 0.65f, 0.98f, 1f),
            ControllerButton.Y => new Color(0.40f, 0.85f, 0.50f, 1f),
            ControllerButton.L or ControllerButton.ZL => new Color(0.62f, 0.62f, 0.70f, 1f),
            ControllerButton.R or ControllerButton.ZR => new Color(0.62f, 0.62f, 0.70f, 1f),
            ControllerButton.LStickClick or ControllerButton.RStickClick => new Color(0.50f, 0.55f, 0.62f, 1f),
            ControllerButton.Home => new Color(0.85f, 0.85f, 0.85f, 1f),
            ControllerButton.Capture => new Color(0.75f, 0.75f, 0.80f, 1f),
            ControllerButton.C => new Color(0.75f, 0.55f, 0.95f, 1f),
            ControllerButton.GL or ControllerButton.GR => new Color(0.55f, 0.70f, 0.80f, 1f),
            _ => new Color(0.70f, 0.72f, 0.78f, 1f),
        };
    }
}
