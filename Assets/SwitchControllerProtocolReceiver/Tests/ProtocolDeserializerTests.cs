#nullable enable
using System.Buffers.Binary;
using NUnit.Framework;

namespace SwitchControllerVisualizer.Tests
{
    public class ProtocolDeserializerTests
    {
        [Test]
        public void EmptyAndTruncatedReportsAreRejected()
        {
            Assert.That(
                ProtocolDeserializer.TryDeserialize(System.ReadOnlySpan<byte>.Empty, out _),
                Is.EqualTo(DeserializeResult.InvalidData));
            Assert.That(
                ProtocolDeserializer.TryDeserialize(new byte[] { 0x30 }, out _),
                Is.EqualTo(DeserializeResult.InvalidData));
            Assert.That(
                ProtocolDeserializer.TryDeserialize(new byte[] { 0x09 }, out _),
                Is.EqualTo(DeserializeResult.InvalidData));
        }

        [Test]
        public void Switch2ReportMapsButtonsSticksAndExtraButtons()
        {
            var report = NewSwitch2Report(0);
            report[2] = 9 << 2;
            report[3] = 0b1111_1111;
            report[4] = 0b1111_1111;
            report[5] = 0b0001_1111;
            PackStick(report, 6, 0x123, 0xabc);
            PackStick(report, 9, 0x456, 0x789);

            var result = ProtocolDeserializer.TryDeserialize(report, out var state);

            Assert.That(result, Is.EqualTo(DeserializeResult.Source));
            Assert.That(state.ControllerKind, Is.EqualTo(SwitchControllerKind.Switch2Pro));
            Assert.That(state.BatterLevel, Is.EqualTo(BatterLevel.Full));
            Assert.That(state.ButtonStateRight.A && state.ButtonStateRight.B &&
                        state.ButtonStateRight.X && state.ButtonStateRight.Y, Is.True);
            Assert.That(state.ButtonStateLeft.Up && state.ButtonStateLeft.Down &&
                        state.ButtonStateLeft.Left && state.ButtonStateLeft.Right, Is.True);
            Assert.That(state.ButtonStateShared.Plus && state.ButtonStateShared.Minus &&
                        state.ButtonStateShared.LStick && state.ButtonStateShared.RStick, Is.True);
            Assert.That(state.ButtonStateShared.Home && state.ButtonStateShared.Capture, Is.True);
            Assert.That(state.C && state.GL && state.GR, Is.True);
            Assert.That(state.AnalogStickStateLeft.Horizontal, Is.EqualTo(0x123));
            Assert.That(state.AnalogStickStateLeft.Vertical, Is.EqualTo(0xabc));
            Assert.That(state.AnalogStickStateRight.Horizontal, Is.EqualTo(0x456));
            Assert.That(state.AnalogStickStateRight.Vertical, Is.EqualTo(0x789));
            Assert.That(state.MotionQuaternion, Is.Null);
        }

        [Test]
        public void Switch2MotionDecodesIdentityQuaternionAndAcceleration()
        {
            var report = NewSwitch2Report(30);
            var motion = new System.Span<byte>(report, 16, 30);

            // Identity quaternion: omit positive W and encode X/Y/Z at each lane midpoint.
            WriteOrientation(motion, 0x02000000, 0x01000000, 0x00800000, 0);
            motion[29] = 0x02;
            BinaryPrimitives.WriteInt32LittleEndian(motion.Slice(24, 4), 4096 << 16);

            var result = ProtocolDeserializer.TryDeserialize(report, out var state);

            Assert.That(result, Is.EqualTo(DeserializeResult.Source));
            Assert.That(state.MotionQuaternion.HasValue, Is.True);
            var quaternion = state.MotionQuaternion!.Value;
            Assert.That(quaternion.X, Is.EqualTo(0f).Within(0.00001f));
            Assert.That(quaternion.Y, Is.EqualTo(0f).Within(0.00001f));
            Assert.That(quaternion.Z, Is.EqualTo(0f).Within(0.00001f));
            Assert.That(quaternion.W, Is.EqualTo(1f).Within(0.00001f));

            var acceleration = Switch2MotionParser.ParseAccelerationG(motion);
            Assert.That(acceleration.X, Is.EqualTo(0f));
            Assert.That(acceleration.Y, Is.EqualTo(0f));
            Assert.That(acceleration.Z, Is.EqualTo(1f).Within(0.00001f));
        }

        [Test]
        public void Switch2FortyByteMotionUsesQuaternionCarrierPrefix()
        {
            var report = NewSwitch2Report(40);
            var motion = new System.Span<byte>(report, 16, 40);
            WriteOrientation(motion, 0x02000000, 0x01000000, 0x00800000, 0);

            Assert.That(ProtocolDeserializer.TryDeserialize(report, out var state),
                Is.EqualTo(DeserializeResult.Source));
            Assert.That(state.MotionQuaternion.HasValue, Is.True);
            Assert.That(state.MotionQuaternion!.Value.W, Is.EqualTo(1f).Within(0.00001f));
        }
        [Test]
        public void Switch2UsbMotionDecodesWrappedAngularPhase()
        {
            var previous = new Switch2AngularPhase(0xfffffff0, 0, 0);
            var current = new Switch2AngularPhase(0x00000010, 0, 0);

            var delta = current.DeltaRadians(previous);

            Assert.That(delta.X, Is.GreaterThan(0f));
            Assert.That(delta.X, Is.EqualTo(32f * (float)(System.Math.PI * 2.0 / 4294967296.0))
                .Within(0.0000000001f));

            var report = NewSwitch2Report(30);
            BinaryPrimitives.WriteUInt32LittleEndian(
                new System.Span<byte>(report, 20, 4), current.X);
            Assert.That(ProtocolDeserializer.TryDeserialize(report, out var state),
                Is.EqualTo(DeserializeResult.Source));
            Assert.That(state.MotionAngularPhase.HasValue, Is.True);
            Assert.That(state.MotionQuaternion.HasValue, Is.False);
        }
        [Test]
        public void Switch2MotionRejectsUnsupportedOrTruncatedPayloads()
        {
            var unsupported = NewSwitch2Report(31);
            Assert.That(
                ProtocolDeserializer.TryDeserialize(unsupported, out _),
                Is.EqualTo(DeserializeResult.InvalidData));

            var truncated = NewSwitch2Report(30);
            System.Array.Resize(ref truncated, 45);
            Assert.That(
                ProtocolDeserializer.TryDeserialize(truncated, out _),
                Is.EqualTo(DeserializeResult.InvalidData));
        }

        private static byte[] NewSwitch2Report(byte motionLength)
        {
            var report = new byte[16 + motionLength];
            report[0] = 0x09;
            report[15] = motionLength;
            return report;
        }

        private static void PackStick(byte[] report, int offset, int x, int y)
        {
            report[offset] = (byte)x;
            report[offset + 1] = (byte)((x >> 8) | ((y & 0x0f) << 4));
            report[offset + 2] = (byte)(y >> 4);
        }

        private static void WriteOrientation(
            System.Span<byte> motion, uint g0, uint g1, uint g2, byte omitted)
        {
            motion[4] = (byte)((motion[4] & 0xfc) | (omitted & 3));
            motion[5] = (byte)g0;
            motion[6] = (byte)(g0 >> 8);
            motion[7] = (byte)(g0 >> 16);
            motion[8] = (byte)((motion[8] & 0xfcU) | ((g0 >> 24) & 3U));
            motion[9] = (byte)g1;
            motion[10] = (byte)(g1 >> 8);
            motion[11] = (byte)(g1 >> 16);
            motion[12] = (byte)((motion[12] & 0xfcU) | ((g1 >> 24) & 3U));
            motion[13] = (byte)g2;
            motion[14] = (byte)(g2 >> 8);
            motion[15] = (byte)(g2 >> 16);
        }
    }
}
