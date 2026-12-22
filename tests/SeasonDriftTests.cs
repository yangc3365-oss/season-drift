using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace SeasonDrift.Tests
{
    internal static class Program
    {
        private static int _passed = 0;
        private static int _failed = 0;

        [STAThread]
        public static int Main()
        {
            Run("Config_Sanitize_ClampsInvalidValues", TestConfigSanitize);
            Run("Config_SaveAndLoad_RoundTripFidelity", TestConfigSaveLoadRoundTrip);
            Run("Config_LoadMalformedJson_ReportsWarningAndFallsBack", TestConfigMalformedJson);
            Run("Config_TrySave_InvalidPathReturnsError", TestConfigTrySaveFailure);
            Run("Engine_Accumulation_CapsAtHalfWindowHeight", TestEngineAccumulationCap);
            Run("Engine_ClearSnow_ResetsAccumulationToZero", TestEngineClearSnowResetsToZero);
            Run("Engine_AutoClearMode_TriggersAutomatically", TestEngineAutoClear);
            Run("Engine_SnowballGatherRollAndThrow_WorksCleanly", TestEngineSnowballPhysics);
            Run("Engine_AllFourThemes_StepAndRenderWithoutExceptions", TestEngineAllThemesRender);
            Run("Engine_EasterEggs_DoubleTapSnowmanAndIciclesSafe", TestEngineEasterEggs);

            Console.WriteLine();
            Console.WriteLine("Tests completed: {0} passed, {1} failed.", _passed, _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static void TestConfigSanitize()
        {
            var cfg = new SnowConfig
            {
                theme = "INVALID_SEASON",
                targetMode = "UNKNOWN",
                snowClearMode = "weird",
                snowflakeCount = -50,
                ridgeMaxHeightRatio = 0.99,
                autoClearTriggerRatio = 0.95,
                snowAccumulationPerMinute = -10.0,
                windStrength = 99.0
            };
            cfg.Sanitize();

            Assert(cfg.theme == "winter", "Invalid theme should default to winter");
            Assert(cfg.targetMode == "active", "Invalid targetMode should default to active");
            Assert(cfg.snowClearMode == "manual", "Invalid snowClearMode should default to manual");
            Assert(cfg.snowflakeCount == 15, "snowflakeCount should clamp to min 15");
            Assert(Math.Abs(cfg.ridgeMaxHeightRatio - 0.5) < 0.001, "ridgeMaxHeightRatio must cap at 0.5");
            Assert(cfg.autoClearTriggerRatio <= cfg.ridgeMaxHeightRatio, "autoClearTriggerRatio must not exceed ridgeMaxHeightRatio");
            Assert(cfg.snowAccumulationPerMinute == 0.0, "Negative accumulation should clamp to 0");
            Assert(cfg.windStrength == 2.0, "windStrength should clamp to max 2.0");
        }

        private static void TestConfigSaveLoadRoundTrip()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), "seasondrift_test_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var orig = new SnowConfig
                {
                    theme = "spring",
                    targetMode = "fullscreen",
                    pauseOnFullscreenApp = false,
                    snowflakeCount = 123,
                    windStrength = -0.75,
                    ridgeBottomOffset = 48.0,
                    snowClearMode = "auto",
                    snowmanEasterEggEnabled = false,
                    icicleTargetEnabled = false
                };

                string err;
                bool ok = orig.TrySave(tempPath, out err);
                Assert(ok && string.IsNullOrEmpty(err), "TrySave should succeed: " + err);

                string warn;
                var loaded = SnowConfig.Load(tempPath, out warn);
                Assert(string.IsNullOrEmpty(warn), "Load should not produce warnings: " + warn);
                Assert(loaded.theme == "spring", "theme mismatch");
                Assert(loaded.targetMode == "fullscreen", "targetMode mismatch");
                Assert(loaded.pauseOnFullscreenApp == false, "pauseOnFullscreenApp mismatch");
                Assert(loaded.snowflakeCount == 123, "snowflakeCount mismatch");
                Assert(Math.Abs(loaded.windStrength - (-0.75)) < 0.001, "windStrength mismatch");
                Assert(Math.Abs(loaded.ridgeBottomOffset - 48.0) < 0.001, "ridgeBottomOffset mismatch");
                Assert(loaded.snowClearMode == "auto", "snowClearMode mismatch");
                Assert(loaded.snowmanEasterEggEnabled == false, "snowmanEasterEggEnabled mismatch");
                Assert(loaded.icicleTargetEnabled == false, "icicleTargetEnabled mismatch");
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        private static void TestConfigMalformedJson()
        {
            string tempPath = Path.Combine(Path.GetTempPath(), "seasondrift_bad_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(tempPath, "{ broken json !!!");
                string warn;
                var cfg = SnowConfig.Load(tempPath, out warn);
                Assert(!string.IsNullOrEmpty(warn), "Malformed JSON must produce a non-empty warning");
                Assert(cfg.theme == "winter" && cfg.snowflakeCount == 85, "Malformed JSON must fall back to defaults");
            }
            finally
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
        }

        private static void TestConfigTrySaveFailure()
        {
            // Illegal path characters on Windows force a deterministic IO failure inside TrySave
            string badPath = Path.GetTempPath() + "bad<>|path\\config.json";
            var cfg = new SnowConfig();
            string err;
            bool ok = cfg.TrySave(badPath, out err);
            Assert(!ok, "TrySave to invalid path must return false");
            Assert(!string.IsNullOrEmpty(err), "TrySave failure must return a non-empty error message");
        }

        private static void TestEngineAccumulationCap()
        {
            var cfg = new SnowConfig
            {
                ridgeBaseHeight = 10.0,
                ridgeMaxHeightRatio = 0.5,
                snowAccumulationPerMinute = 180.0, // 3 px/sec
                snowClearMode = "manual"
            };
            var engine = new SnowEngine(cfg);
            engine.Resize(800, 400); // 50% cap = 200 px

            // Simulate 120 seconds of heavy snowfall
            for (int i = 0; i < 2400; i++)
            {
                engine.Step(0.05);
            }

            Assert(engine.AccumulatedDepth <= 200.001, "AccumulatedDepth exceeded 50% cap: " + engine.AccumulatedDepth);
            Assert(engine.AccumulatedDepth >= 195.0, "AccumulatedDepth did not reach expected cap: " + engine.AccumulatedDepth);
        }

        private static void TestEngineClearSnowResetsToZero()
        {
            var cfg = new SnowConfig
            {
                ridgeBaseHeight = 36.0,
                snowAccumulationPerMinute = 0.0
            };
            var engine = new SnowEngine(cfg);
            engine.Resize(800, 600);

            engine.TriggerClearSnow();
            Assert(engine.IsClearing, "Engine should enter clearing state");

            for (int i = 0; i < 45; i++)
            {
                engine.Step(0.05);
            }

            Assert(!engine.IsClearing, "Clearing animation should complete");
            Assert(engine.AccumulatedDepth < 0.01, "AccumulatedDepth should reset to 0 after clearing");
        }

        private static void TestEngineAutoClear()
        {
            var cfg = new SnowConfig
            {
                ridgeBaseHeight = 45.0,
                ridgeMaxHeightRatio = 0.5,
                autoClearTriggerRatio = 0.2,
                snowAccumulationPerMinute = 180.0,
                snowClearMode = "auto"
            };
            var engine = new SnowEngine(cfg);
            engine.Resize(800, 300); // 20% trigger = 60px

            bool sawClearing = false;
            for (int i = 0; i < 400; i++)
            {
                engine.Step(0.05);
                if (engine.IsClearing)
                {
                    sawClearing = true;
                    break;
                }
            }

            Assert(sawClearing, "Auto-clear mode did not trigger when snow passed threshold");
        }

        private static void TestEngineSnowballPhysics()
        {
            var cfg = new SnowConfig { ridgeBaseHeight = 14.0 };
            var engine = new SnowEngine(cfg);
            engine.Resize(800, 600);

            double surfaceY = engine.GetRidgeSurfaceYAt(300);
            // Press and roll along the snow ridge
            for (int i = 0; i < 20; i++)
            {
                engine.HandlePointerInput(300 + i * 4.0, surfaceY + 2.0, true, true, 0.03);
                engine.Step(0.03);
            }
            Assert(engine.IsGathering, "Engine should be gathering snowball while holding on ridge");

            // Flick upward and release
            engine.HandlePointerInput(390, surfaceY - 40.0, true, true, 0.02);
            engine.Step(0.02);
            engine.HandlePointerInput(410, surfaceY - 90.0, true, false, 0.02);
            engine.Step(0.02);
            Assert(!engine.IsGathering, "Engine should release snowball on mouse up");

            // Step flight to completion without throwing
            for (int i = 0; i < 60; i++) engine.Step(0.03);
        }

        private static void TestEngineAllThemesRender()
        {
            string[] themes = { "winter", "spring", "summer", "autumn" };
            var cfg = new SnowConfig();
            var engine = new SnowEngine(cfg);
            engine.Resize(640, 360);

            var visual = new DrawingVisual();
            foreach (var theme in themes)
            {
                cfg.theme = theme;
                engine.UpdateConfig(cfg, preservePositions: false);
                for (int i = 0; i < 10; i++)
                {
                    engine.HandlePointerInput(100 + i * 12, 180, true, false, 0.03);
                    engine.Step(0.03);
                }
                using (var dc = visual.RenderOpen())
                {
                    engine.Render(dc);
                }
            }
        }

        private static void TestEngineEasterEggs()
        {
            var cfg = new SnowConfig
            {
                theme = "winter",
                ridgeBaseHeight = 20.0,
                snowmanEasterEggEnabled = true,
                icicleTargetEnabled = true
            };
            var engine = new SnowEngine(cfg);
            engine.Resize(800, 600);

            double y = engine.GetRidgeSurfaceYAt(250) + 1.0;
            // Simulate quick double-tap on snow ridge to spawn minimalist snowman
            engine.HandlePointerInput(250, y, true, true, 0.02);
            engine.Step(0.02);
            engine.HandlePointerInput(250, y, true, false, 0.02);
            engine.Step(0.05);
            engine.HandlePointerInput(252, y, true, true, 0.02);
            engine.Step(0.02);
            engine.HandlePointerInput(252, y, true, false, 0.02);

            // Step enough time for icicles to spawn & render cleanly
            for (int i = 0; i < 200; i++) engine.Step(0.05);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                engine.Render(dc);
            }
        }
    }
}
