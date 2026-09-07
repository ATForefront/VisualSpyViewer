#nullable enable
using System;
using System.Buffers.Binary;
using System.Numerics;

namespace SwitchControllerVisualizer
{
    /// <summary>Decodes the common first 30 bytes of a Pro Controller 2 motion PDU.</summary>
    public static class Switch2MotionParser
    {
        public const int MinimumMotionLength = 30;
        private const double Sqrt2 = 1.4142135623730950488;
        private const double QuaternionTolerance = 0.002;

        // The hardware-observed quaternion carrier ends in 00 02. The direct USB
        // angular-phase format ends in 00 00.
        public static bool IsQuaternionCarrier(ReadOnlySpan<byte> motion)
            => motion.Length >= 40 ||
               (motion.Length >= MinimumMotionLength && motion[28] == 0x00 && motion[29] == 0x02);

        public static Switch2AngularPhase ParseAngularPhase(ReadOnlySpan<byte> motion)
        {
            ValidateLength(motion);
            return new Switch2AngularPhase(
                BinaryPrimitives.ReadUInt32LittleEndian(motion.Slice(4, 4)),
                BinaryPrimitives.ReadUInt32LittleEndian(motion.Slice(8, 4)),
                BinaryPrimitives.ReadUInt32LittleEndian(motion.Slice(12, 4)));
        }

        public static bool TryParseQuaternion(ReadOnlySpan<byte> motion, out Quaternion quaternion)
        {
            quaternion = Quaternion.Identity;
            if (!IsQuaternionCarrier(motion)) { return false; }

            uint g0 = (uint)(motion[5] | (motion[6] << 8) | (motion[7] << 16) |
                             ((motion[8] & 0x03) << 24));
            uint g1 = (uint)(motion[9] | (motion[10] << 8) | (motion[11] << 16) |
                             ((motion[12] & 0x03) << 24));
            uint g2 = (uint)(motion[13] | (motion[14] << 8) | (motion[15] << 16));
            int omitted = motion[4] & 0x03;

            double c0 = DecodeComponent(g0, 1u << 26);
            double c1 = DecodeComponent(g1, 1u << 25);
            double c2 = DecodeComponent(g2, 1u << 24);
            double omittedSquared = 1.0 - c0 * c0 - c1 * c1 - c2 * c2;
            if (omittedSquared < -QuaternionTolerance) { return false; }

            Span<double> wire = stackalloc double[4]; // w, x, y, z
            wire[(omitted + 1) & 3] = c0;
            wire[(omitted + 2) & 3] = c1;
            wire[(omitted + 3) & 3] = c2;
            wire[omitted] = Math.Sqrt(Math.Max(0.0, omittedSquared));

            quaternion = Quaternion.Normalize(new Quaternion(
                (float)wire[1], (float)wire[2], (float)wire[3], (float)wire[0]));
            return IsFinite(quaternion);
        }

        public static Vector3 ParseAccelerationG(ReadOnlySpan<byte> motion)
        {
            ValidateLength(motion);
            const float q16CountsPerG = 65536f * 4096f;
            return new Vector3(
                BinaryPrimitives.ReadInt32LittleEndian(motion.Slice(16, 4)) / q16CountsPerG,
                BinaryPrimitives.ReadInt32LittleEndian(motion.Slice(20, 4)) / q16CountsPerG,
                BinaryPrimitives.ReadInt32LittleEndian(motion.Slice(24, 4)) / q16CountsPerG);
        }

        private static void ValidateLength(ReadOnlySpan<byte> motion)
        {
            if (motion.Length < MinimumMotionLength)
                throw new ArgumentException("A Switch 2 motion PDU must contain at least 30 bytes.", nameof(motion));
        }

        private static double DecodeComponent(uint encoded, uint range)
            => (((double)encoded / range) - 0.5) * Sqrt2;

        private static bool IsFinite(Quaternion value)
            => !float.IsNaN(value.X) && !float.IsInfinity(value.X) &&
               !float.IsNaN(value.Y) && !float.IsInfinity(value.Y) &&
               !float.IsNaN(value.Z) && !float.IsInfinity(value.Z) &&
               !float.IsNaN(value.W) && !float.IsInfinity(value.W);
    }

    public readonly struct Switch2AngularPhase
    {
        private const double RadiansPerUnit = Math.PI * 2.0 / 4294967296.0;

        public readonly uint X;
        public readonly uint Y;
        public readonly uint Z;

        public Switch2AngularPhase(uint x, uint y, uint z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public Vector3 DeltaRadians(Switch2AngularPhase previous)
        {
            return new Vector3(
                (float)(unchecked((int)(X - previous.X)) * RadiansPerUnit),
                (float)(unchecked((int)(Y - previous.Y)) * RadiansPerUnit),
                (float)(unchecked((int)(Z - previous.Z)) * RadiansPerUnit));
        }
    }
}
