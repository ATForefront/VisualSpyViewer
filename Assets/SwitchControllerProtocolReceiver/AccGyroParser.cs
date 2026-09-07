#nullable enable
using System;
using System.Numerics;

namespace SwitchControllerVisualizer
{
    public static class AccGyroParser
    {
        const float ACCEL_SCALER = 16000f / 65535f / 1000f;
        // const float GYRO_SCALER = 4000f / 65535f / 360f;
        // Unity の方の関数の都合かわからないけれど、 90f にしたほうが正しい姿勢情報が取得できる。
        const float GYRO_SCALER = 4000f / 65535f / 90f;

        // これは実測値の夜いい感じの値、コントローラーから提供されるやつがあるっぽいからそれを使えると良いね
        static readonly Vector3 GYRO_NEUTRAL = new Vector3(6, -3, -16);
        public static int GetDeltaTime(SwitchControllerRawState beforeState, SwitchControllerRawState nowState)
        {
            var deltaTime = nowState.Timer - beforeState.Timer;
            if (deltaTime <= 0) { deltaTime += byte.MaxValue; }
            return deltaTime;
        }
        public static (Vector3 posVec, Vector3 rotVex) RawToVec(AccGyro source)
        {
            var posVec = new Vector3(source.AccelY, source.AccelZ, source.AccelX) * ACCEL_SCALER;
            posVec.Y *= -1;
            posVec.Z *= -1;

            var rotVec3 = (new Vector3(source.GyroY, source.GyroZ, source.GyroX) - GYRO_NEUTRAL) * GYRO_SCALER;
            rotVec3.Y *= -1;
            rotVec3.Z *= -1;

            return (posVec, rotVec3);
        }

        public static Quaternion Switch2ToViewerQuaternion(Quaternion source)
        {
            // Pro Controller 2 carrier axes are {-Switch 1 Y, +Switch 1 X, +Switch 1 Z}.
            // Remap them into the same viewer space used by the legacy quaternion parser.
            return Quaternion.Normalize(new Quaternion(-source.X, -source.Z, -source.Y, source.W));
        }

        public static Quaternion Switch2AngularDeltaToViewerQuaternion(Vector3 sourceRadians)
        {
            var angle = sourceRadians.Length();
            if (angle <= float.Epsilon) { return Quaternion.Identity; }

            var source = Quaternion.CreateFromAxisAngle(sourceRadians / angle, angle);
            return Switch2ToViewerQuaternion(source);
        }
        // public static Vector3 AccToRot(Vector3 v)
        // {
        //     var x = MathF.Atan2(v.y, v.z) * Mathf.Rad2Deg;
        //     var y = MathF.Atan2(v.z, v.x) * Mathf.Rad2Deg;
        //     var z = MathF.Atan2(v.y, v.x * -1) * Mathf.Rad2Deg;
        //     x += 90f;
        //     x = x % 360f;
        //     if (x > 180f) { x -= 360f; }
        //     // y -= 90f;
        //     z += 90f;
        //     z = z % 360f;
        //     if (z > 180f) { z -= 360f; }
        //     // z *= -1;
        //     return new(x, 0, z);
        // }
    }
}
