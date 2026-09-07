#nullable enable
using System;
using System.Buffers.Binary;
using System.Numerics;

namespace SwitchControllerVisualizer
{
    public static class ProtocolDeserializer
    {
        private const byte SwitchProReportId = 0x30;
        private const byte Switch2ProReportId = 0x09;
        private const int SwitchProMinimumReportLength = 49;
        private const int Switch2ProHeaderLength = 16;

        public static DeserializeResult TryDeserialize(ReadOnlySpan<byte> bytes, out SwitchControllerRawState state)
        {
            state = new();
            if (bytes.Length == 0) { return DeserializeResult.InvalidData; }

            return bytes[0] switch
            {
                SwitchProReportId => TryDeserializeSwitchPro(bytes, out state),
                Switch2ProReportId => TryDeserializeSwitch2Pro(bytes, out state),
                _ => DeserializeResult.OtherData,
            };
        }

        private static DeserializeResult TryDeserializeSwitchPro(
            ReadOnlySpan<byte> bytes, out SwitchControllerRawState state)
        {
            state = new();
            if (bytes.Length < SwitchProMinimumReportLength) { return DeserializeResult.InvalidData; }

            state.ControllerKind = SwitchControllerKind.SwitchPro;
            state.Timer = bytes[1];
            state.RawBatteryVal = bytes[2];
            state.BatterLevel = (BatterLevel)(state.RawBatteryVal >> 4);
            state.ConnectionInfo = (ConnectionInfo)((state.RawBatteryVal >> 1) & 3);
            state.ButtonStateRight = new(bytes[3]);
            state.ButtonStateShared = new(bytes[4]);
            state.ButtonStateLeft = new(bytes[5]);
            state.AnalogStickStateLeft = new(bytes.Slice(6, 3));
            state.AnalogStickStateRight = new(bytes.Slice(9, 3));
            state.AccGyro1 = new(bytes.Slice(13, 12));
            state.AccGyro2 = new(bytes.Slice(25, 12));
            state.AccGyro3 = new(bytes.Slice(37, 12));

            return DeserializeResult.Source;
        }

        private static DeserializeResult TryDeserializeSwitch2Pro(
            ReadOnlySpan<byte> bytes, out SwitchControllerRawState state)
        {
            state = new();
            if (bytes.Length < Switch2ProHeaderLength) { return DeserializeResult.InvalidData; }

            state.ControllerKind = SwitchControllerKind.Switch2Pro;
            state.Timer = bytes[1];
            state.RawBatteryVal = bytes[2];
            state.BatterLevel = ToBatteryLevel((bytes[2] >> 2) & 0x0f);

            var right = bytes[3];
            var left = bytes[4];
            var system = bytes[5];
            state.ButtonStateRight = new ButtonStateRight
            {
                B = IsSet(right, 0),
                A = IsSet(right, 1),
                Y = IsSet(right, 2),
                X = IsSet(right, 3),
                R = IsSet(right, 4),
                ZR = IsSet(right, 5),
            };
            state.ButtonStateLeft = new ButtonStateLeft
            {
                Down = IsSet(left, 0),
                Right = IsSet(left, 1),
                Left = IsSet(left, 2),
                Up = IsSet(left, 3),
                L = IsSet(left, 4),
                ZL = IsSet(left, 5),
            };
            state.ButtonStateShared = new ButtonStateShared
            {
                Plus = IsSet(right, 6),
                RStick = IsSet(right, 7),
                Minus = IsSet(left, 6),
                LStick = IsSet(left, 7),
                Home = IsSet(system, 0),
                Capture = IsSet(system, 1),
            };
            state.C = IsSet(system, 4);
            state.GL = IsSet(system, 3);
            state.GR = IsSet(system, 2);
            state.AnalogStickStateLeft = new(bytes.Slice(6, 3));
            state.AnalogStickStateRight = new(bytes.Slice(9, 3));

            state.MotionDataLength = bytes[15];
            if (state.MotionDataLength == 0) { return DeserializeResult.Source; }
            if (state.MotionDataLength is not 30 and not 40 ||
                bytes.Length < Switch2ProHeaderLength + state.MotionDataLength)
            {
                return DeserializeResult.InvalidData;
            }

            var motion = bytes.Slice(Switch2ProHeaderLength, state.MotionDataLength);
            if (Switch2MotionParser.IsQuaternionCarrier(motion))
            {
                if (!Switch2MotionParser.TryParseQuaternion(motion, out var quaternion))
                {
                    return DeserializeResult.InvalidData;
                }

                state.MotionQuaternion = quaternion;
            }
            else
            {
                state.MotionAngularPhase = Switch2MotionParser.ParseAngularPhase(motion);
            }
            return DeserializeResult.Source;

            static bool IsSet(byte value, int bit) => ((value >> bit) & 1) != 0;
        }

        private static BatterLevel ToBatteryLevel(int level)
        {
            if (level >= 8) return BatterLevel.Full;
            if (level >= 6) return BatterLevel.Medium;
            if (level >= 4) return BatterLevel.Low;
            if (level >= 2) return BatterLevel.Critical;
            return BatterLevel.Empty;
        }
    }

    [Serializable]
    public struct SwitchControllerRawState
    {
        public SwitchControllerKind ControllerKind;
        public byte Timer;
        public byte RawBatteryVal;
        public BatterLevel BatterLevel;
        public ConnectionInfo ConnectionInfo;
        public ButtonStateRight ButtonStateRight;
        public ButtonStateShared ButtonStateShared;
        public ButtonStateLeft ButtonStateLeft;
        public AnalogStickState AnalogStickStateLeft;
        public AnalogStickState AnalogStickStateRight;
        public AccGyro AccGyro1;
        public AccGyro AccGyro2;
        public AccGyro AccGyro3;
        public byte MotionDataLength;
        public Quaternion? MotionQuaternion;
        public Switch2AngularPhase? MotionAngularPhase;
        public bool C;
        public bool GL;
        public bool GR;
    }
    public enum SwitchControllerKind
    {
        Unknown = 0,
        SwitchPro = 1,
        Switch2Pro = 2,
    }
    public enum BatterLevel
    {
        Full = 8,
        Medium = 6,
        Low = 4,
        Critical = 2,
        Empty = 0,

        LSB = -1,
    }
    public enum ConnectionInfo
    {
        JC = 3,
        ProOrChrGrip = 0,
        SwitchOrUSB = 1,
    }
    [Serializable]
    public struct ButtonStateRight
    {
        public bool Y;
        public bool X;
        public bool B;
        public bool A;
        public bool SR;
        public bool SL;
        public bool R;
        public bool ZR;

        public ButtonStateRight(byte v)
        {
            Y = ((v >> 0) & 1) == 1;
            X = ((v >> 1) & 1) == 1;
            B = ((v >> 2) & 1) == 1;
            A = ((v >> 3) & 1) == 1;
            SR = ((v >> 4) & 1) == 1;
            SL = ((v >> 5) & 1) == 1;
            R = ((v >> 6) & 1) == 1;
            ZR = ((v >> 7) & 1) == 1;
        }
    }

    [Serializable]
    public struct ButtonStateShared
    {
        public bool Minus;
        public bool Plus;
        public bool RStick;
        public bool LStick;
        public bool Home;
        public bool Capture;
        public bool Missing;
        public bool ChargingGrip;

        public ButtonStateShared(byte v)
        {
            Minus = ((v >> 0) & 1) == 1;
            Plus = ((v >> 1) & 1) == 1;
            RStick = ((v >> 2) & 1) == 1;
            LStick = ((v >> 3) & 1) == 1;
            Home = ((v >> 4) & 1) == 1;
            Capture = ((v >> 5) & 1) == 1;
            Missing = ((v >> 6) & 1) == 1;
            ChargingGrip = ((v >> 7) & 1) == 1;
        }
    }

    [Serializable]
    public struct ButtonStateLeft
    {
        public bool Down;
        public bool Up;
        public bool Right;
        public bool Left;
        public bool SR;
        public bool SL;
        public bool L;
        public bool ZL;

        public ButtonStateLeft(byte v)
        {
            Down = ((v >> 0) & 1) == 1;
            Up = ((v >> 1) & 1) == 1;
            Right = ((v >> 2) & 1) == 1;
            Left = ((v >> 3) & 1) == 1;
            SR = ((v >> 4) & 1) == 1;
            SL = ((v >> 5) & 1) == 1;
            L = ((v >> 6) & 1) == 1;
            ZL = ((v >> 7) & 1) == 1;
        }
    }
    [Serializable]
    public struct AnalogStickState
    {
        public ushort Horizontal;
        public ushort Vertical;
        public AnalogStickState(ReadOnlySpan<byte> bytes)
        {
            Horizontal = (ushort)(bytes[0] | ((bytes[1] & 0xf) << 8));
            Vertical = (ushort)((bytes[1] >> 4) | (bytes[2] << 4));
        }
    }
    [Serializable]
    public struct AccGyro
    {
        public short AccelX;
        public short AccelY;
        public short AccelZ;
        public short GyroX;
        public short GyroY;
        public short GyroZ;

        public AccGyro(ReadOnlySpan<byte> readOnlySpan)
        {
            AccelX = BinaryPrimitives.ReadInt16LittleEndian(readOnlySpan.Slice(0, 2));
            AccelY = BinaryPrimitives.ReadInt16LittleEndian(readOnlySpan.Slice(2, 2));
            AccelZ = BinaryPrimitives.ReadInt16LittleEndian(readOnlySpan.Slice(4, 2));
            GyroX = BinaryPrimitives.ReadInt16LittleEndian(readOnlySpan.Slice(6, 2));
            GyroY = BinaryPrimitives.ReadInt16LittleEndian(readOnlySpan.Slice(8, 2));
            GyroZ = BinaryPrimitives.ReadInt16LittleEndian(readOnlySpan.Slice(10, 2));
        }
    }

    public enum DeserializeResult
    {
        None = 0,
        Source = 1,
        OtherData = 2,
        InvalidData = 3,
    }
}
