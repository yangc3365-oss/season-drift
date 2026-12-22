using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace SeasonDrift
{
    public class SnowConfig
    {
        public string theme = "winter"; // "winter", "spring", "summer", "autumn"
        public string targetMode = "active"; // "active" (current window) or "fullscreen"
        public bool pauseOnFullscreenApp = true;
        public bool snowEnabled = true;
        public bool interactionEnabled = true;

        // Easter eggs
        public bool snowmanEasterEggEnabled = true;
        public bool icicleTargetEnabled = true;

        // Snowfall & wind
        public int snowflakeCount = 85;
        public double snowSpeedScale = 1.0;
        public double windStrength = 0.35;
        public bool gustEnabled = true;

        // Cursor air wake
        public double cursorWakeRadius = 28.0;
        public double cursorWakeStrength = 1.0;

        // Snow ridge accumulation & clearing
        public double ridgeBaseHeight = 8.0;
        public double ridgeMaxHeightRatio = 0.5;
        public double snowAccumulationPerMinute = 14.0;
        public double shovelShowThreshold = 24.0;
        public string snowClearMode = "manual"; // "manual" or "auto"
        public double autoClearTriggerRatio = 0.42;
        public double ridgeBottomOffset = 0.0;
        public double ridgeSideMargin = 12.0;

        // Sweep & snowball physics
        public double sweepBandPadding = 18.0;
        public double sweepSpeedThreshold = 2.2;
        public double sweepParticleScale = 1.0;
        public double snowballMaxRadius = 16.0;
        public double snowballGrowSeconds = 1.1;
        public double rollingGrowFactor = 0.045;
        public double throwMaxSpeed = 1350.0;
        public double throwGravity = 1450.0;

        public static SnowConfig Load(string path)
        {
            string warning;
            return Load(path, out warning);
        }

        public static SnowConfig Load(string path, out string warning)
        {
            warning = null;
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    var serializer = new JavaScriptSerializer();
                    var cfg = serializer.Deserialize<SnowConfig>(json);
                    if (cfg != null)
                    {
                        cfg.Sanitize();
                        return cfg;
                    }
                    warning = "config.json 内容为空，已回退默认配置。";
                    AppLogger.Warn(warning);
                }
            }
            catch (Exception ex)
            {
                warning = "config.json 解析失败，已回退默认配置：" + ex.Message;
                AppLogger.Error("Failed to load config from " + path, ex);
            }

            var fallback = new SnowConfig();
            fallback.Sanitize();
            return fallback;
        }

        public bool TrySave(string path, out string error)
        {
            error = null;
            try
            {
                Save(path);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                AppLogger.Error("Failed to save config to " + path, ex);
                return false;
            }
        }

        public void Save(string path)
        {
            Sanitize();
            var sb = new StringBuilder();
            sb.AppendLine("{");
            AppendStr(sb, "theme", theme, true);
            AppendStr(sb, "targetMode", targetMode, true);
            AppendBool(sb, "pauseOnFullscreenApp", pauseOnFullscreenApp, true);
            AppendBool(sb, "snowEnabled", snowEnabled, true);
            AppendBool(sb, "interactionEnabled", interactionEnabled, true);
            AppendBool(sb, "snowmanEasterEggEnabled", snowmanEasterEggEnabled, true);
            AppendBool(sb, "icicleTargetEnabled", icicleTargetEnabled, true);
            AppendInt(sb, "snowflakeCount", snowflakeCount, true);
            AppendDouble(sb, "snowSpeedScale", snowSpeedScale, true);
            AppendDouble(sb, "windStrength", windStrength, true);
            AppendBool(sb, "gustEnabled", gustEnabled, true);
            AppendDouble(sb, "cursorWakeRadius", cursorWakeRadius, true);
            AppendDouble(sb, "cursorWakeStrength", cursorWakeStrength, true);
            AppendDouble(sb, "ridgeBaseHeight", ridgeBaseHeight, true);
            AppendDouble(sb, "ridgeMaxHeightRatio", ridgeMaxHeightRatio, true);
            AppendDouble(sb, "snowAccumulationPerMinute", snowAccumulationPerMinute, true);
            AppendDouble(sb, "shovelShowThreshold", shovelShowThreshold, true);
            AppendStr(sb, "snowClearMode", snowClearMode, true);
            AppendDouble(sb, "autoClearTriggerRatio", autoClearTriggerRatio, true);
            AppendDouble(sb, "ridgeBottomOffset", ridgeBottomOffset, true);
            AppendDouble(sb, "ridgeSideMargin", ridgeSideMargin, true);
            AppendDouble(sb, "sweepBandPadding", sweepBandPadding, true);
            AppendDouble(sb, "sweepSpeedThreshold", sweepSpeedThreshold, true);
            AppendDouble(sb, "sweepParticleScale", sweepParticleScale, true);
            AppendDouble(sb, "snowballMaxRadius", snowballMaxRadius, true);
            AppendDouble(sb, "snowballGrowSeconds", snowballGrowSeconds, true);
            AppendDouble(sb, "rollingGrowFactor", rollingGrowFactor, true);
            AppendDouble(sb, "throwMaxSpeed", throwMaxSpeed, true);
            AppendDouble(sb, "throwGravity", throwGravity, false);
            sb.AppendLine("}");

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            // Atomic temp-file write to prevent partial/corrupted config files
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, sb.ToString(), new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Copy(tempPath, path, true);
                File.Delete(tempPath);
            }
            else
            {
                File.Move(tempPath, path);
            }
        }

        private static void AppendStr(StringBuilder sb, string k, string v, bool comma)
        {
            string esc = (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
            sb.AppendFormat("  \"{0}\": \"{1}\"{2}\r\n", k, esc, comma ? "," : "");
        }

        private static void AppendBool(StringBuilder sb, string k, bool v, bool comma)
        {
            sb.AppendFormat("  \"{0}\": {1}{2}\r\n", k, v ? "true" : "false", comma ? "," : "");
        }

        private static void AppendInt(StringBuilder sb, string k, int v, bool comma)
        {
            sb.AppendFormat("  \"{0}\": {1}{2}\r\n", k, v.ToString(CultureInfo.InvariantCulture), comma ? "," : "");
        }

        private static void AppendDouble(StringBuilder sb, string k, double v, bool comma)
        {
            sb.AppendFormat("  \"{0}\": {1}{2}\r\n", k, Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture), comma ? "," : "");
        }

        public void Sanitize()
        {
            if (string.IsNullOrWhiteSpace(theme)) theme = "winter";
            string tl = theme.Trim().ToLowerInvariant();
            if (tl != "winter" && tl != "spring" && tl != "summer" && tl != "autumn")
                theme = "winter";
            else
                theme = tl;

            if (string.IsNullOrWhiteSpace(targetMode)) targetMode = "active";
            string tm = targetMode.Trim().ToLowerInvariant();
            if (tm != "active" && tm != "fullscreen")
                targetMode = "active";
            else
                targetMode = tm;

            if (string.IsNullOrWhiteSpace(snowClearMode)) snowClearMode = "manual";
            string cm = snowClearMode.Trim().ToLowerInvariant();
            snowClearMode = (cm == "auto") ? "auto" : "manual";

            snowflakeCount = ClampInt(snowflakeCount, 15, 250);
            snowSpeedScale = Clamp(snowSpeedScale, 0.2, 3.0);
            windStrength = Clamp(windStrength, -2.0, 2.0);
            cursorWakeRadius = Clamp(cursorWakeRadius, 0.0, 80.0);
            cursorWakeStrength = Clamp(cursorWakeStrength, 0.0, 3.0);

            ridgeBaseHeight = Clamp(ridgeBaseHeight, 0.0, 48.0);
            ridgeMaxHeightRatio = Clamp(ridgeMaxHeightRatio, 0.1, 0.5);
            snowAccumulationPerMinute = Clamp(snowAccumulationPerMinute, 0.0, 180.0);
            shovelShowThreshold = Clamp(shovelShowThreshold, 8.0, 160.0);
            autoClearTriggerRatio = Clamp(autoClearTriggerRatio, 0.1, ridgeMaxHeightRatio);
            ridgeBottomOffset = Clamp(ridgeBottomOffset, 0.0, 200.0);
            ridgeSideMargin = Clamp(ridgeSideMargin, 0.0, 200.0);

            sweepBandPadding = Clamp(sweepBandPadding, 8.0, 50.0);
            sweepSpeedThreshold = Clamp(sweepSpeedThreshold, 0.5, 15.0);
            sweepParticleScale = Clamp(sweepParticleScale, 0.2, 2.5);
            snowballMaxRadius = Clamp(snowballMaxRadius, 8.0, 28.0);
            snowballGrowSeconds = Clamp(snowballGrowSeconds, 0.3, 3.0);
            rollingGrowFactor = Clamp(rollingGrowFactor, 0.0, 0.2);
            throwMaxSpeed = Clamp(throwMaxSpeed, 400.0, 2500.0);
            throwGravity = Clamp(throwGravity, 400.0, 3000.0);
        }

        private static double Clamp(double v, double min, double max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private static int ClampInt(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }
    }
}
