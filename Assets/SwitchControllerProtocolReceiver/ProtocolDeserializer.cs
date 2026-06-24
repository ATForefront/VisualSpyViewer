#nullable enable
using System;
using System.Buffers.Binary;
using System.Numerics;

namespace SwitchControllerVisualizer
{
    public static class ProtocolDeserializer
    {
        public static DeserializeResult TryDeserialize(ReadOnlySpan<byte> bytes, out SwitchControllerRawState state)
        {
            state = new();
            if (bytes.Length == 0) { return DeserializeResult.OtherData; }

            if (TryDeserializeSwitch2ProController(bytes, out state))
            {
                return DeserializeResult.Source;
            }

            if (bytes[0] is not 0x30) { return DeserializeResult.OtherData; }

            state.Timer = bytes[1];
            state.RawBatteryVal = bytes[2];
            state.BatterLevel = (BatterLevel)(state.RawBatteryVal >> 4);//これは正しいのか ... ?
            state.ConnectionInfo = (ConnectionInfo)((state.RawBatteryVal >> 1) & 3);
            state.ButtonStateRight = new(bytes[3]);
            state.ButtonStateShared = new(bytes[4]);
            state.ButtonStateLeft = new(bytes[5]);
            state.AnalogStickStateLeft = new(bytes.Slice(6, 3));
            state.AnalogStickStateRight = new(bytes.Slice(9, 3));
            state.AccGyro1 = new(bytes.Slice(13, 12));
            state.AccGyro2 = new(bytes.Slice(13 + 12, 12));
            state.AccGyro3 = new(bytes.Slice(13 + 12 + 12, 12));

            return DeserializeResult.Source;
        }

        private static bool TryDeserializeSwitch2ProController(ReadOnlySpan<byte> bytes, out SwitchControllerRawState state)
        {
            state = new();

            // Switch 2 Pro Controller BLE reports are 63-byte payloads without a
            // report-id byte. Some bridges may prepend report id 0x09, so accept
            // both forms and parse the documented 63-byte body.
            if (bytes.Length >= 64 && bytes[0] == 0x09)
            {
                bytes = bytes.Slice(1);
            }

            if (bytes.Length < 63) { return false; }

            var sensorBlockLength = bytes[14];
            if (sensorBlockLength != 0 && sensorBlockLength != 30 && sensorBlockLength != 40)
            {
                return false;
            }

            state.Timer = bytes[0];
            state.RawBatteryVal = bytes[1];
            state.BatterLevel = BatterLevel.LSB;
            state.ConnectionInfo = ConnectionInfo.Switch2ProControllerBle;
            state.IsSwitch2ProController = true;

            state.ButtonStateRight = ButtonStateRight.FromSwitch2ProController(bytes[2], bytes[4]);
            state.ButtonStateShared = ButtonStateShared.FromSwitch2ProController(bytes[2], bytes[3], bytes[4]);
            state.ButtonStateLeft = ButtonStateLeft.FromSwitch2ProController(bytes[3], bytes[4]);
            state.AnalogStickStateLeft = new(bytes.Slice(5, 3));
            state.AnalogStickStateRight = new(bytes.Slice(8, 3));

            if (sensorBlockLength >= 30)
            {
                var accGyro = AccGyro.FromSwitch2ProController(bytes);
                state.AccGyro1 = accGyro;
                state.AccGyro2 = accGyro;
                state.AccGyro3 = accGyro;
            }

            return true;
        }
    }

    [Serializable]
    public struct SwitchControllerRawState
    {
        public byte Timer;
        public byte RawBatteryVal;
        public BatterLevel BatterLevel;
        public ConnectionInfo ConnectionInfo;
        public ButtonStateRight ButtonStateRight;
        public ButtonStateShared ButtonStateShared;
        public ButtonStateLeft ButtonStateLeft;
        public AnalogStickState AnalogStickStateLeft;
        public AnalogStickState AnalogStickStateRight;
        public bool IsSwitch2ProController;
        public AccGyro AccGyro1;
        public AccGyro AccGyro2;
        public AccGyro AccGyro3;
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
        Switch2ProControllerBle = 4,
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

        public static ButtonStateRight FromSwitch2ProController(byte rightButtons, byte systemButtons)
        {
            return new ButtonStateRight
            {
                B = ((rightButtons >> 0) & 1) == 1,
                A = ((rightButtons >> 1) & 1) == 1,
                Y = ((rightButtons >> 2) & 1) == 1,
                X = ((rightButtons >> 3) & 1) == 1,
                R = ((rightButtons >> 4) & 1) == 1,
                ZR = ((rightButtons >> 5) & 1) == 1,
                SR = ((systemButtons >> 6) & 1) == 1,
                SL = ((systemButtons >> 7) & 1) == 1,
            };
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

        public static ButtonStateShared FromSwitch2ProController(byte rightButtons, byte leftButtons, byte systemButtons)
        {
            return new ButtonStateShared
            {
                Minus = ((leftButtons >> 6) & 1) == 1,
                Plus = ((rightButtons >> 6) & 1) == 1,
                RStick = ((rightButtons >> 7) & 1) == 1,
                LStick = ((leftButtons >> 7) & 1) == 1,
                Home = ((systemButtons >> 0) & 1) == 1,
                Capture = ((systemButtons >> 1) & 1) == 1,
                Missing = ((systemButtons >> 4) & 1) == 1,
                ChargingGrip = false,
            };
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

        public static ButtonStateLeft FromSwitch2ProController(byte leftButtons, byte systemButtons)
        {
            return new ButtonStateLeft
            {
                Down = ((leftButtons >> 0) & 1) == 1,
                Right = ((leftButtons >> 1) & 1) == 1,
                Left = ((leftButtons >> 2) & 1) == 1,
                Up = ((leftButtons >> 3) & 1) == 1,
                L = ((leftButtons >> 4) & 1) == 1,
                ZL = ((leftButtons >> 5) & 1) == 1,
                SR = ((systemButtons >> 6) & 1) == 1,
                SL = ((systemButtons >> 7) & 1) == 1,
            };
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

        public static AccGyro FromSwitch2ProController(ReadOnlySpan<byte> bytes)
        {
            return new AccGyro
            {
                AccelX = ReadInt16BigEndian(bytes[24], bytes[26]),
                AccelY = ReadInt16BigEndian(bytes[31], bytes[30]),
                AccelZ = ReadInt16BigEndian(bytes[42], bytes[41]),
                GyroX = ReadSigned12(bytes[33], bytes[34]),
                GyroY = ReadSigned12(bytes[37], bytes[38]),
                GyroZ = 0,
            };
        }

        private static short ReadInt16BigEndian(byte high, byte low)
        {
            return unchecked((short)((high << 8) | low));
        }

        private static short ReadSigned12(byte lowNibbleInHighHalf, byte highByte)
        {
            var value = (lowNibbleInHighHalf >> 4) | (highByte << 4);
            if (value >= 2048) { value -= 4096; }
            return (short)value;
        }
    }

    public enum DeserializeResult
    {
        None = 0,
        Source = 1,
        OtherData = 2,
    }
}
