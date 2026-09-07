#nullable enable
using System.Collections;
using NUnit.Framework;
using SwitchControllerVisualizer.App;
using SwitchControllerVisualizer.App.KeyDisplay;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SwitchControllerVisualizer.App.Tests
{
    /*
        ランタイム生成 UI は組み立て中の例外に気づきにくいので、
        画面を一通り作って切り替えるところまでを PlayMode テストで通す。
        ( LogAssert により、例外が出ればテストが失敗する )
    */
    public class AppUiSmokeTests
    {
        sealed class TestControllerState : ControllerState
        {
            readonly GyroExtension _gyro = new();
            readonly SwitchControllerExtension _switch = new();

            public TestControllerState() : base(new StandardControllerState()) { }

            public override T? GetExtentState<T>() where T : default
            {
                if (_switch is T switchExtension) { return switchExtension; }
                if (_gyro is T gyro) { return gyro; }
                return default;
            }
        }

        [UnityTest]
        public IEnumerator AppRootBuildsEveryScreen()
        {
            var app = CreateAppRoot();
            Assert.IsNotNull(app);

            foreach (AppScreen screen in System.Enum.GetValues(typeof(AppScreen)))
            {
                app!.SetScreen(screen);
                yield return null;
                yield return null;
            }

            app!.SetScreen(AppScreen.MainMenu);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SettingsChangesAreAppliedWithoutErrors()
        {
            var app = CreateAppRoot();
            Assert.IsNotNull(app);
            var settings = app!.Settings;

            app.SetScreen(AppScreen.KeyDisplay2D);
            yield return null;

            foreach (var glyph in new[] { GlyphStyle.Vector, GlyphStyle.Numeric })
            {
                foreach (var mode in new[] { KeyDisplayRecordMode.OnChange, KeyDisplayRecordMode.EveryFrame })
                {
                    settings.Glyph = glyph;
                    settings.RecordMode = mode;
                    app.ApplySettings();
                    yield return null;
                }
            }

            foreach (var background in new[] { BackgroundColorMode.Blue, BackgroundColorMode.Green, BackgroundColorMode.Custom })
            {
                settings.BackgroundMode = background;
                app.SetScreen(AppScreen.Viewer3D);
                app.ApplySettings();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SpoutOutputCanBeToggled()
        {
            var app = CreateAppRoot();
            Assert.IsNotNull(app);

            app!.Settings.SpoutEnabled = true;
            foreach (var screen in new[] { AppScreen.KeyDisplay2D, AppScreen.Viewer3D })
            {
                app.SetScreen(screen);
                app.ApplySettings();
                yield return null;
                yield return null;
            }

            app.Settings.SpoutEnabled = false;
            app.ApplySettings();
            app.SetScreen(AppScreen.MainMenu);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RecorderProducesRowsForBothGlyphStyles()
        {
            var canvasObject = new GameObject("TestCanvas", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            var canvasRect = (RectTransform)canvasObject.transform;

            var state = new TestControllerState();

            foreach (var glyph in new[] { GlyphStyle.Vector, GlyphStyle.Numeric })
            {
                var settings = new AppSettings { Glyph = glyph, MaxRows = 6 };
                var recorder = new KeyDisplayRecorder { StickDeadZone = settings.StickDeadZone };
                var viewObject = new GameObject("TestView");
                var view = viewObject.AddComponent<KeyDisplayView>();
                view.Initialize(settings, recorder, canvasRect);

                for (var i = 0; i < 12; i += 1)
                {
                    state.Standard.A = i % 2 == 0;
                    state.Standard.Up = i % 3 == 0;
                    state.Standard.LStickX = i % 4 == 0 ? 1f : 0f;
                    state.Standard.RStickY = i % 5 == 0 ? -1f : 0f;
                    recorder.Update(KeyDisplayRecorder.FrameSeconds * 3f, state);
                    yield return null;
                }

                Assert.Greater(recorder.FrameIndex, 0);
                Object.Destroy(viewObject);
                yield return null;
            }

            Object.Destroy(canvasObject);
        }

        [Test]
        public void FrameCountAccumulatesWhileInputIsHeld()
        {
            var state = new TestControllerState();
            var recorder = new KeyDisplayRecorder();

            state.Standard.A = true;
            // 端数を足して浮動小数の誤差で 1 フレーム減らないようにする
            recorder.Update(KeyDisplayRecorder.FrameSeconds * 10.5f, state);

            Assert.IsNotNull(recorder.Current);
            Assert.AreEqual(10, recorder.Current!.FrameCount);
            Assert.AreEqual(10, recorder.FrameIndex);

            state.Standard.A = false;
            recorder.Update(KeyDisplayRecorder.FrameSeconds, state);
            Assert.AreEqual(1, recorder.Current!.FrameCount);
        }

        [Test]
        public void DirectionsMapToNumpadNotation()
        {
            Assert.AreEqual(5, DirectionUtility.FromBool(false, false, false, false).ToNumpad());
            Assert.AreEqual(1, DirectionUtility.FromBool(false, true, true, false).ToNumpad());
            Assert.AreEqual(9, DirectionUtility.FromBool(true, false, false, true).ToNumpad());
            // 上下 / 左右の同時入力は相殺してニュートラル扱いにする
            Assert.AreEqual(5, DirectionUtility.FromBool(true, true, true, true).ToNumpad());
            Assert.AreEqual(6, DirectionUtility.FromAxis(1f, 0f, 0.5f).ToNumpad());
            Assert.AreEqual(5, DirectionUtility.FromAxis(0.2f, 0.2f, 0.5f).ToNumpad());
        }

        static AppRoot? CreateAppRoot()
        {
            if (AppRoot.Instance != null) { return AppRoot.Instance; }
            var go = new GameObject("TestAppRoot");
            return go.AddComponent<AppRoot>();
        }
    }
}
