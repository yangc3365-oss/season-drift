using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace SeasonDrift
{
    public class SnowEngine
    {
        private struct Snowflake
        {
            public double X;
            public double Y;
            public double WakeVx;
            public double WakeVy;
            public double Radius;
            public double SpeedY;
            public double SwayAmp;
            public double SwayFreq;
            public double Phase;
            public double Angle;
            public double SpinSpeed;
            public double Alpha;
            public int DepthLayer;
            public int ColorVariant;
        }

        private struct KickParticle
        {
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double Radius;
            public double Angle;
            public double Spin;
            public double Life;
            public double MaxLife;
            public double Alpha;
            public int ColorVariant;
            public bool PullToCursor;
            public bool IsIceShard;
        }

        private struct ThrownSnowball
        {
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double Radius;
            public double TrailTimer;
            public int Bounces;
        }

        private struct DecalBlob
        {
            public double Ox;
            public double Oy;
            public double R;
        }

        private class SnowSplatDecal
        {
            public double X;
            public double Y;
            public double Life;
            public double MaxLife;
            public double SlideSpeed;
            public DecalBlob[] Blobs;
        }

        private class RidgeOrnament
        {
            public double X;
            public double PopScale;
            public double TiltAngle;
            public double TiltVel;
        }

        private class TopIcicle
        {
            public double X;
            public double Length;
            public double TargetLength;
            public double HalfWidth;
        }

        private struct RidgeAccent
        {
            public double T;         // Normalized horizontal position [0.02..0.98]
            public double DepthFrac; // Depth below ridge crest [0.02..0.75]
            public double Radius;
            public double Angle;
            public int ColorVariant;
            public double Alpha;
        }

        private struct CursorSample
        {
            public double X;
            public double Y;
            public double Time;
        }

        private readonly Random _rng = new Random();
        private SnowConfig _config;
        private string _activeTheme = "";
        private double _width = 1280;
        private double _height = 800;
        private double _time = 0.0;

        // Ambient particles
        private Snowflake[] _flakes = new Snowflake[0];

        // 1D heightfield for the bottom snow / petal / leaf bed
        private const int RidgeSegments = 180;
        private readonly double[] _ridgeBump = new double[RidgeSegments + 1];
        private readonly double[] _edgeTaper = new double[RidgeSegments + 1];
        private readonly double[] _ridge = new double[RidgeSegments + 1];
        private RidgeAccent[] _ridgeAccents = new RidgeAccent[0];
        private double _accumulatedDepth = 8.0;

        // Border snow-clearing tool & sweep animation
        private double _shovelAlpha = 0.0;
        private bool _shovelHovered = false;
        private bool _isClearing = false;
        private double _clearProgress = 0.0;
        private double _clearX = 0.0;
        private double _clearParticleTimer = 0.0;
        private bool _wasLeftDownOnShovel = false;

        // Natural wind gusts
        private double _nextGustTimer = 10.0;
        private double _gustElapsed = 0.0;
        private double _gustDuration = 0.0;
        private double _gustPeak = 0.0;
        private double _currentGust = 0.0;
        private double _gustWispTimer = 0.0;

        // Easter eggs: minimalist snowman/seasonal ornaments & top icicle targets
        private readonly List<RidgeOrnament> _ornaments = new List<RidgeOrnament>(3);
        private readonly List<TopIcicle> _icicles = new List<TopIcicle>(3);
        private double _icicleRespawnTimer = 6.0;
        private double _lastTapTime = -10.0;
        private double _lastTapX = 0.0;

        // Dynamic particles
        private readonly List<KickParticle> _particles = new List<KickParticle>(280);
        private const int MaxParticles = 260;

        // Flying balls & wall melting decals
        private readonly List<ThrownSnowball> _snowballs = new List<ThrownSnowball>(12);
        private readonly List<SnowSplatDecal> _decals = new List<SnowSplatDecal>(16);

        // Mouse & snowball gathering/rolling state
        private bool _hasLastCursor;
        private double _lastCursorX;
        private double _lastCursorY;
        private double _sweepCooldown;

        private bool _isGathering;
        private double _gatherX;
        private double _gatherY;
        private double _gatherTime;
        private double _gatherRadius;
        private double _gatherParticleTimer;
        private readonly Queue<CursorSample> _cursorHistory = new Queue<CursorSample>(24);

        // Theme-dependent brushes/pens
        private SolidColorBrush[,] _particleBrushes;
        private SolidColorBrush[] _decalBrushes;
        private RadialGradientBrush[] _fireflyGlowBrushes;
        private LinearGradientBrush _ridgeFillBrush;
        private Pen _ridgeHighlightPen;
        private RadialGradientBrush _snowballBrush;
        private Pen _snowballOutlinePen;

        // Static UI & easter egg brushes
        private readonly SolidColorBrush _shovelBgBrush;
        private readonly SolidColorBrush _shovelBgHoverBrush;
        private readonly Pen _shovelBorderPen;
        private readonly Pen _shovelBorderHoverPen;
        private readonly Pen _shovelIconPen;
        private readonly SolidColorBrush _shovelBladeBrush;

        private readonly SolidColorBrush _snowmanEyeBrush;
        private readonly SolidColorBrush _snowmanNoseBrush;
        private readonly Pen _snowmanScarfPen;
        private readonly SolidColorBrush _lanternBodyBrush;
        private readonly SolidColorBrush _lanternCapBrush;
        private readonly SolidColorBrush _pumpkinBodyBrush;
        private readonly Pen _pumpkinStemPen;
        private readonly LinearGradientBrush _icicleFillBrush;
        private readonly Pen _icicleHighlightPen;
        private readonly SolidColorBrush _iceShardBrush;

        public bool IsGathering { get { return _isGathering; } }
        public bool IsClearing { get { return _isClearing; } }
        public double AccumulatedDepth { get { return _accumulatedDepth; } }

        private bool IsSummer { get { return _activeTheme == "summer"; } }
        private bool IsPetalOrLeaf { get { return _activeTheme == "spring" || _activeTheme == "autumn"; } }

        public SnowEngine(SnowConfig config)
        {
            _config = config;
            _accumulatedDepth = _config.ridgeBaseHeight;

            _shovelBgBrush = FreezeBrush(Color.FromArgb(175, 22, 28, 38));
            _shovelBgHoverBrush = FreezeBrush(Color.FromArgb(215, 34, 46, 62));
            _shovelBorderPen = FreezePen(Color.FromArgb(115, 210, 232, 255), 1.0);
            _shovelBorderHoverPen = FreezePen(Color.FromArgb(210, 235, 246, 255), 1.25);

            var iconBrush = FreezeBrush(Color.FromArgb(238, 236, 246, 255));
            _shovelIconPen = new Pen(iconBrush, 1.8)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            _shovelIconPen.Freeze();
            _shovelBladeBrush = FreezeBrush(Color.FromArgb(230, 216, 234, 252));

            // Easter egg brushes
            _snowmanEyeBrush = FreezeBrush(Color.FromArgb(230, 32, 42, 56));
            _snowmanNoseBrush = FreezeBrush(Color.FromArgb(240, 242, 134, 58));
            _snowmanScarfPen = FreezePen(Color.FromArgb(225, 218, 76, 76), 2.0);
            _lanternBodyBrush = FreezeBrush(Color.FromArgb(225, 255, 198, 218));
            _lanternCapBrush = FreezeBrush(Color.FromArgb(230, 238, 196, 108));
            _pumpkinBodyBrush = FreezeBrush(Color.FromArgb(235, 232, 124, 52));
            _pumpkinStemPen = FreezePen(Color.FromArgb(230, 108, 152, 82), 1.6);

            _icicleFillBrush = new LinearGradientBrush(
                Color.FromArgb(185, 224, 244, 255),
                Color.FromArgb(110, 172, 218, 248),
                new Point(0, 0),
                new Point(0, 1));
            _icicleFillBrush.Freeze();
            _icicleHighlightPen = FreezePen(Color.FromArgb(180, 246, 252, 255), 0.9);
            _iceShardBrush = FreezeBrush(Color.FromArgb(215, 206, 238, 255));

            RebuildThemePalette(_config.theme);
            InitRidge();
            InitFlakes();
        }

        private static SolidColorBrush FreezeBrush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static Pen FreezePen(Color c, double thickness)
        {
            var p = new Pen(FreezeBrush(c), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            p.Freeze();
            return p;
        }

        private void RebuildThemePalette(string theme)
        {
            string norm = string.IsNullOrWhiteSpace(theme) ? "winter" : theme.Trim().ToLowerInvariant();
            if (norm != "winter" && norm != "spring" && norm != "summer" && norm != "autumn")
                norm = "winter";
            if (_activeTheme == norm && _particleBrushes != null) return;
            _activeTheme = norm;

            Color[] variants;
            Color ridgeTop, ridgeBottom, ridgeStroke;
            Color ballHi, ballMid, ballShade;
            Color decalColor;

            if (norm == "spring")
            {
                variants = new[]
                {
                    Color.FromRgb(255, 214, 228),
                    Color.FromRgb(255, 184, 210),
                    Color.FromRgb(255, 236, 244)
                };
                ridgeTop = Color.FromArgb(208, 255, 218, 234);
                ridgeBottom = Color.FromArgb(172, 244, 178, 206);
                ridgeStroke = Color.FromArgb(228, 238, 158, 192);
                ballHi = Color.FromArgb(250, 255, 242, 247);
                ballMid = Color.FromArgb(245, 255, 198, 220);
                ballShade = Color.FromArgb(235, 226, 146, 178);
                decalColor = Color.FromRgb(255, 198, 218);
            }
            else if (norm == "summer")
            {
                variants = new[]
                {
                    Color.FromRgb(255, 236, 142),
                    Color.FromRgb(255, 214, 96),
                    Color.FromRgb(220, 252, 152)
                };
                ridgeTop = Color.FromArgb(88, 146, 204, 138);
                ridgeBottom = Color.FromArgb(46, 68, 112, 72);
                ridgeStroke = Color.FromArgb(128, 198, 238, 162);
                ballHi = Color.FromArgb(250, 255, 252, 210);
                ballMid = Color.FromArgb(245, 255, 224, 120);
                ballShade = Color.FromArgb(235, 204, 156, 62);
                decalColor = Color.FromRgb(255, 228, 128);
            }
            else if (norm == "autumn")
            {
                variants = new[]
                {
                    Color.FromRgb(242, 156, 74),
                    Color.FromRgb(219, 98, 58),
                    Color.FromRgb(246, 196, 94)
                };
                ridgeTop = Color.FromArgb(206, 242, 168, 96);
                ridgeBottom = Color.FromArgb(174, 186, 92, 50);
                ridgeStroke = Color.FromArgb(225, 218, 124, 62);
                ballHi = Color.FromArgb(250, 252, 210, 132);
                ballMid = Color.FromArgb(245, 232, 138, 68);
                ballShade = Color.FromArgb(235, 168, 74, 42);
                decalColor = Color.FromRgb(234, 134, 68);
            }
            else
            {
                variants = new[]
                {
                    Color.FromRgb(236, 245, 255),
                    Color.FromRgb(226, 240, 255),
                    Color.FromRgb(246, 251, 255)
                };
                ridgeTop = Color.FromArgb(204, 214, 234, 252);
                ridgeBottom = Color.FromArgb(162, 168, 204, 242);
                ridgeStroke = Color.FromArgb(225, 152, 196, 238);
                ballHi = Color.FromArgb(250, 255, 255, 255);
                ballMid = Color.FromArgb(245, 232, 243, 255);
                ballShade = Color.FromArgb(235, 186, 209, 232);
                decalColor = Color.FromRgb(228, 240, 252);
            }

            _particleBrushes = new SolidColorBrush[3, 10];
            _decalBrushes = new SolidColorBrush[10];
            _fireflyGlowBrushes = new RadialGradientBrush[10];

            for (int i = 0; i < 10; i++)
            {
                byte alpha = (byte)(35 + i * 24);
                for (int v = 0; v < 3; v++)
                {
                    _particleBrushes[v, i] = FreezeBrush(Color.FromArgb(alpha, variants[v].R, variants[v].G, variants[v].B));
                }

                byte dAlpha = (byte)(22 + i * 19);
                _decalBrushes[i] = FreezeBrush(Color.FromArgb(dAlpha, decalColor.R, decalColor.G, decalColor.B));

                byte gAlpha = (byte)(18 + i * 18);
                var gb = new RadialGradientBrush();
                gb.GradientStops.Add(new GradientStop(Color.FromArgb(gAlpha, 255, 236, 138), 0.0));
                gb.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(gAlpha / 3), 255, 210, 90), 0.55));
                gb.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 200, 80), 1.0));
                gb.Freeze();
                _fireflyGlowBrushes[i] = gb;
            }

            _ridgeFillBrush = new LinearGradientBrush(ridgeTop, ridgeBottom, new Point(0, 0), new Point(0, 1));
            _ridgeFillBrush.Freeze();
            _ridgeHighlightPen = FreezePen(ridgeStroke, 1.25);

            _snowballBrush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.35, 0.3),
                Center = new Point(0.45, 0.45),
                RadiusX = 0.65,
                RadiusY = 0.65
            };
            _snowballBrush.GradientStops.Add(new GradientStop(ballHi, 0.0));
            _snowballBrush.GradientStops.Add(new GradientStop(ballMid, 0.65));
            _snowballBrush.GradientStops.Add(new GradientStop(ballShade, 1.0));
            _snowballBrush.Freeze();

            _snowballOutlinePen = FreezePen(Color.FromArgb(95, 255, 255, 255), 0.9);
        }

        public void UpdateConfig(SnowConfig config, bool preservePositions = false)
        {
            string prevTheme = _activeTheme;
            int prevCount = _flakes.Length;
            _config = config;
            RebuildThemePalette(_config.theme);

            if (!_config.snowmanEasterEggEnabled || IsSummer) _ornaments.Clear();
            if (!_config.icicleTargetEnabled || _activeTheme != "winter") _icicles.Clear();

            double maxH = GetMaxRidgeHeight();
            if (_accumulatedDepth > maxH) _accumulatedDepth = maxH;

            if (!preservePositions || prevCount != _config.snowflakeCount || prevTheme != _activeTheme)
            {
                InitFlakes();
            }
            if (prevTheme != _activeTheme)
            {
                GenerateRandomRidgeProfile(resetCurrent: false);
            }
        }

        public void Resize(double width, double height)
        {
            if (width <= 10 || height <= 10) return;
            bool firstOrBigChange = Math.Abs(width - _width) > 1 || Math.Abs(height - _height) > 1;
            _width = width;
            _height = height;
            double maxH = GetMaxRidgeHeight();
            if (_accumulatedDepth > maxH) _accumulatedDepth = maxH;

            // Keep ornaments and icicles within new window width
            for (int i = _ornaments.Count - 1; i >= 0; i--)
            {
                if (_ornaments[i].X > _width - 24) _ornaments[i].X = _width - 24;
            }
            for (int i = _icicles.Count - 1; i >= 0; i--)
            {
                if (_icicles[i].X > _width - 24) _icicles.RemoveAt(i);
            }

            if (firstOrBigChange && _flakes.Length == 0)
            {
                InitFlakes();
            }
        }

        public void TriggerClearSnow()
        {
            if (_isClearing || IsSummer) return;
            if (_accumulatedDepth < 1.0)
            {
                _accumulatedDepth = 0.0;
                for (int i = 0; i <= RidgeSegments; i++) _ridge[i] = 0.0;
                _ornaments.Clear();
                return;
            }

            _isClearing = true;
            _clearProgress = 0.0;
            _clearX = _width + 26.0;
            _clearParticleTimer = 0.0;
            if (_isGathering) CancelGather();
        }

        private double GetMaxRidgeHeight()
        {
            return Math.Max(24.0, _height * _config.ridgeMaxHeightRatio);
        }

        private void InitRidge()
        {
            GenerateRandomRidgeProfile(resetCurrent: true);
        }

        private double[] BuildSmoothNoiseOctave(int controlCount)
        {
            var ctrl = new double[controlCount + 1];
            for (int c = 0; c <= controlCount; c++)
            {
                ctrl[c] = _rng.NextDouble() * 2.0 - 1.0;
            }

            var samples = new double[RidgeSegments + 1];
            for (int i = 0; i <= RidgeSegments; i++)
            {
                double u = (double)i / RidgeSegments * controlCount;
                int idx = (int)u;
                if (idx >= controlCount) idx = controlCount - 1;
                double f = u - idx;
                // Quintic smoothstep for organic, non-angular interpolation
                double s = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                samples[i] = ctrl[idx] * (1.0 - s) + ctrl[idx + 1] * s;
            }
            return samples;
        }

        private void GenerateRandomRidgeProfile(bool resetCurrent)
        {
            // Season-tuned multi-octave random irregular silhouette (inspired by organic hand-drawn drift)
            int broadNodes = 7 + _rng.Next(5);     // Asymmetric rolling hills
            int midNodes = 18 + _rng.Next(9);      // Medium uneven swells
            int fineNodes = 44 + _rng.Next(18);    // Fine organic crest crinkles

            double wBroad, wMid, wFine;
            if (_activeTheme == "autumn")
            {
                // Autumn leaf pile: slightly rougher, crisper leaf-mound irregularity
                wBroad = 2.6;
                wMid = 1.65;
                wFine = 1.15;
            }
            else if (_activeTheme == "spring")
            {
                // Spring sakura bed: soft fluffy scalloped petal drifts
                wBroad = 2.4;
                wMid = 1.45;
                wFine = 0.85;
            }
            else if (_activeTheme == "summer")
            {
                // Summer night: low, delicate irregular meadow mist contour
                wBroad = 1.7;
                wMid = 0.95;
                wFine = 0.55;
            }
            else
            {
                // Winter snowbank: natural wind-sculpted drifts + crisp snow crust crinkles
                wBroad = 2.55;
                wMid = 1.35;
                wFine = 0.80;
            }

            var oct1 = BuildSmoothNoiseOctave(broadNodes);
            var oct2 = BuildSmoothNoiseOctave(midNodes);
            var oct3 = BuildSmoothNoiseOctave(fineNodes);

            for (int i = 0; i <= RidgeSegments; i++)
            {
                double t = (double)i / RidgeSegments;
                double bump = oct1[i] * wBroad + oct2[i] * wMid + oct3[i] * wFine;

                // Smooth rounded arc tapering to 0 at left and right edges
                double edgeTaper = 1.0;
                double edgeZone = 0.036;
                if (t < edgeZone)
                {
                    double u = t / edgeZone;
                    edgeTaper = Math.Sqrt(Math.Max(0.0, 1.0 - (1.0 - u) * (1.0 - u)));
                }
                else if (t > 1.0 - edgeZone)
                {
                    double u = (1.0 - t) / edgeZone;
                    edgeTaper = Math.Sqrt(Math.Max(0.0, 1.0 - (1.0 - u) * (1.0 - u)));
                }

                _ridgeBump[i] = bump;
                _edgeTaper[i] = edgeTaper;
                if (resetCurrent)
                {
                    double depth = IsSummer ? 6.5 : _accumulatedDepth;
                    _ridge[i] = Math.Max(0.0, (depth + bump) * edgeTaper);
                }
            }

            // Generate subtle seasonal surface texture accents nestled inside the irregular pile
            int accentCount = IsSummer ? 22 : (IsPetalOrLeaf ? 48 : 26);
            _ridgeAccents = new RidgeAccent[accentCount];
            for (int k = 0; k < accentCount; k++)
            {
                _ridgeAccents[k] = new RidgeAccent
                {
                    T = 0.025 + _rng.NextDouble() * 0.95,
                    DepthFrac = 0.06 + _rng.NextDouble() * 0.68,
                    Radius = (IsPetalOrLeaf ? 2.1 : 1.0) + _rng.NextDouble() * (IsPetalOrLeaf ? 1.8 : 1.1),
                    Angle = _rng.NextDouble() * 360.0,
                    ColorVariant = _rng.Next(3),
                    Alpha = 0.38 + _rng.NextDouble() * 0.36
                };
            }
        }

        private void InitFlakes()
        {
            int count = _config.snowflakeCount;
            if (IsSummer) count = Math.Max(16, Math.Min(55, count / 2));
            _flakes = new Snowflake[count];
            for (int i = 0; i < count; i++)
            {
                _flakes[i] = CreateFlake(randomY: true);
            }
        }

        private Snowflake CreateFlake(bool randomY)
        {
            double roll = _rng.NextDouble();
            int layer = roll < 0.45 ? 0 : (roll < 0.82 ? 1 : 2);

            double radius, speedY, alpha, swayAmp;
            if (IsSummer)
            {
                radius = 1.5 + _rng.NextDouble() * 1.6;
                speedY = (6.0 + _rng.NextDouble() * 12.0) * (_rng.NextDouble() < 0.5 ? -1.0 : 1.0);
                alpha = 0.35 + _rng.NextDouble() * 0.55;
                swayAmp = 14.0 + _rng.NextDouble() * 18.0;
            }
            else if (IsPetalOrLeaf)
            {
                double sizeMul = _activeTheme == "autumn" ? 1.45 : 1.25;
                if (layer == 0)
                {
                    radius = (1.4 + _rng.NextDouble() * 0.9) * sizeMul;
                    speedY = 16.0 + _rng.NextDouble() * 14.0;
                    alpha = 0.35 + _rng.NextDouble() * 0.25;
                    swayAmp = 14.0 + _rng.NextDouble() * 14.0;
                }
                else if (layer == 1)
                {
                    radius = (2.0 + _rng.NextDouble() * 1.0) * sizeMul;
                    speedY = 26.0 + _rng.NextDouble() * 18.0;
                    alpha = 0.55 + _rng.NextDouble() * 0.28;
                    swayAmp = 18.0 + _rng.NextDouble() * 16.0;
                }
                else
                {
                    radius = (2.6 + _rng.NextDouble() * 1.1) * sizeMul;
                    speedY = 36.0 + _rng.NextDouble() * 20.0;
                    alpha = 0.72 + _rng.NextDouble() * 0.24;
                    swayAmp = 22.0 + _rng.NextDouble() * 18.0;
                }
            }
            else
            {
                if (layer == 0)
                {
                    radius = 0.9 + _rng.NextDouble() * 0.8;
                    speedY = 18.0 + _rng.NextDouble() * 16.0;
                    alpha = 0.25 + _rng.NextDouble() * 0.25;
                    swayAmp = 6.0 + _rng.NextDouble() * 8.0;
                }
                else if (layer == 1)
                {
                    radius = 1.4 + _rng.NextDouble() * 1.0;
                    speedY = 30.0 + _rng.NextDouble() * 20.0;
                    alpha = 0.45 + _rng.NextDouble() * 0.30;
                    swayAmp = 10.0 + _rng.NextDouble() * 10.0;
                }
                else
                {
                    radius = 2.0 + _rng.NextDouble() * 1.1;
                    speedY = 44.0 + _rng.NextDouble() * 24.0;
                    alpha = 0.68 + _rng.NextDouble() * 0.28;
                    swayAmp = 14.0 + _rng.NextDouble() * 12.0;
                }
            }

            return new Snowflake
            {
                X = _rng.NextDouble() * _width,
                Y = randomY ? _rng.NextDouble() * _height : -radius * 3.0 - _rng.NextDouble() * 18.0,
                WakeVx = 0.0,
                WakeVy = 0.0,
                Radius = radius,
                SpeedY = speedY,
                SwayAmp = swayAmp,
                SwayFreq = 0.45 + _rng.NextDouble() * 0.75,
                Phase = _rng.NextDouble() * Math.PI * 2.0,
                Angle = _rng.NextDouble() * 360.0,
                SpinSpeed = (_rng.NextDouble() - 0.5) * 95.0,
                Alpha = alpha,
                DepthLayer = layer,
                ColorVariant = _rng.Next(3)
            };
        }

        public double GetRidgeFloorY()
        {
            return _height - _config.ridgeBottomOffset;
        }

        public double GetRidgeSurfaceYAt(double x)
        {
            if (IsSummer) return GetRidgeFloorY();
            double left = _config.ridgeSideMargin;
            double span = Math.Max(10.0, _width - _config.ridgeSideMargin * 2.0);
            double t = (x - left) / span;
            if (t < 0.0 || t > 1.0) return GetRidgeFloorY();

            double idxF = t * RidgeSegments;
            int idx = (int)idxF;
            if (idx >= RidgeSegments) idx = RidgeSegments - 1;
            double frac = idxF - idx;
            double h = _ridge[idx] * (1.0 - frac) + _ridge[idx + 1] * frac;
            return GetRidgeFloorY() - h;
        }

        public Rect GetShovelButtonRect()
        {
            double size = 34.0;
            double x = _width - size - 8.0;
            double floorY = GetRidgeFloorY();
            double rightSurfaceY = GetRidgeSurfaceYAt(Math.Max(_config.ridgeSideMargin + 10.0, _width - 40.0));
            double y = Math.Max(18.0, Math.Min(floorY - size - 10.0, rightSurfaceY - size - 10.0));
            return new Rect(x, y, size, size);
        }

        public bool IsPointOnShovelButton(double x, double y)
        {
            if (IsSummer || _shovelAlpha < 0.35 || _isClearing) return false;
            return GetShovelButtonRect().Contains(x, y);
        }

        public bool IsPointInSnowInteractionZone(double x, double y)
        {
            if (IsSummer || _isClearing) return false;
            if (IsPointOnShovelButton(x, y)) return true;
            if (_accumulatedDepth < 2.5) return false;
            if (x < _config.ridgeSideMargin - 8 || x > _width - _config.ridgeSideMargin + 8)
                return false;

            double floorY = GetRidgeFloorY();
            double surfaceY = GetRidgeSurfaceYAt(x);
            return y >= surfaceY - 10.0 && y <= floorY + 4.0;
        }

        private void TrySpawnOrnament(double x)
        {
            if (!_config.snowmanEasterEggEnabled || IsSummer || _isClearing || _accumulatedDepth < 4.0)
                return;

            double clampedX = Math.Max(_config.ridgeSideMargin + 22.0, Math.Min(_width - _config.ridgeSideMargin - 52.0, x));
            // Avoid stacking directly on top of an existing ornament
            for (int i = 0; i < _ornaments.Count; i++)
            {
                if (Math.Abs(_ornaments[i].X - clampedX) < 34.0) return;
            }
            if (_ornaments.Count >= 2)
            {
                _ornaments.RemoveAt(0);
            }

            _ornaments.Add(new RidgeOrnament
            {
                X = clampedX,
                PopScale = 0.05,
                TiltAngle = 0.0,
                TiltVel = (_rng.NextDouble() - 0.5) * 40.0
            });
            SpawnSplat(clampedX, GetRidgeSurfaceYAt(clampedX) - 6.0, 6, 55.0);
        }

        public void HandlePointerInput(double x, double y, bool isInsideWindow, bool wantGatherHold, double dt)
        {
            if (!_config.interactionEnabled)
            {
                if (_isGathering) CancelGather();
                _shovelHovered = false;
                _wasLeftDownOnShovel = false;
                _hasLastCursor = false;
                return;
            }

            if (_sweepCooldown > 0) _sweepCooldown -= dt;

            if (!isInsideWindow)
            {
                _shovelHovered = false;
                _wasLeftDownOnShovel = false;
                if (_isGathering && !wantGatherHold)
                {
                    ReleaseSnowball();
                }
                _hasLastCursor = false;
                return;
            }

            double dx = _hasLastCursor ? (x - _lastCursorX) : 0.0;
            double dy = _hasLastCursor ? (y - _lastCursorY) : 0.0;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            // 0. Cursor air wake
            if (_hasLastCursor && dist > 0.4 && _config.snowEnabled && _config.cursorWakeRadius > 2.0 && _config.cursorWakeStrength > 0.01)
            {
                ApplyCursorWake(x, y, dx, dy, dt);
            }

            if (IsSummer)
            {
                _lastCursorX = x;
                _lastCursorY = y;
                _hasLastCursor = true;
                return;
            }

            // 0.5 Mouse sweep interaction with minimalist snowmen/ornaments
            if (_hasLastCursor && dist > 1.0 && _ornaments.Count > 0 && !_isGathering)
            {
                double speed = dist / Math.Max(0.006, dt);
                for (int i = _ornaments.Count - 1; i >= 0; i--)
                {
                    var o = _ornaments[i];
                    double oy = GetRidgeSurfaceYAt(o.X) - 11.0;
                    double odx = x - o.X;
                    double ody = y - oy;
                    if (odx * odx + ody * ody < 20.0 * 20.0)
                    {
                        if (speed > 520.0)
                        {
                            // Fast sweep scatters the ornament into snow/petals
                            SpawnSplat(o.X, oy, 11, 130.0);
                            _ornaments.RemoveAt(i);
                        }
                        else if (speed > 65.0)
                        {
                            // Gentle sweep makes it wobble adorably
                            double dir = dx >= 0 ? 1.0 : -1.0;
                            o.TiltVel += dir * Math.Min(260.0, speed * 0.65);
                        }
                    }
                }
            }

            // 1. Border snow-shovel button click handling
            bool onShovel = IsPointOnShovelButton(x, y);
            _shovelHovered = onShovel;
            if (onShovel && !_isGathering)
            {
                if (wantGatherHold && !_wasLeftDownOnShovel)
                {
                    _wasLeftDownOnShovel = true;
                }
                else if (!wantGatherHold && _wasLeftDownOnShovel)
                {
                    _wasLeftDownOnShovel = false;
                    TriggerClearSnow();
                }
                _lastCursorX = x;
                _lastCursorY = y;
                _hasLastCursor = true;
                return;
            }
            if (!wantGatherHold) _wasLeftDownOnShovel = false;

            if (_isClearing)
            {
                _lastCursorX = x;
                _lastCursorY = y;
                _hasLastCursor = true;
                return;
            }

            // 2. Snowball / petal-ball gathering & rolling state machine
            if (_isGathering)
            {
                _gatherX = x;
                _gatherY = y;
                RecordCursorSample(x, y);

                if (!wantGatherHold)
                {
                    ReleaseSnowball();
                }
                else
                {
                    _gatherTime += dt;
                    double baseGrowPerSec = (_config.snowballMaxRadius - 3.2) / Math.Max(0.25, _config.snowballGrowSeconds);
                    double radiusGain = baseGrowPerSec * dt * 0.72;

                    double surfaceY = GetRidgeSurfaceYAt(x);
                    bool nearSnow = Math.Abs(y - surfaceY) < 42.0 && y <= GetRidgeFloorY() + 8.0 && _accumulatedDepth >= 2.5;
                    if (nearSnow && dist > 0.8)
                    {
                        radiusGain += dist * _config.rollingGrowFactor;
                        DeformRidge(x, -Math.Min(3.4, 0.35 + dist * 0.16), Math.Max(14.0, _gatherRadius * 1.45));
                        if (_particles.Count < MaxParticles && _rng.NextDouble() < 0.45)
                        {
                            _particles.Add(new KickParticle
                            {
                                X = x - dx * 0.4 + (_rng.NextDouble() - 0.5) * 8.0,
                                Y = surfaceY + (_rng.NextDouble() - 0.4) * 3.0,
                                Vx = -dx * 2.2 + (_rng.NextDouble() - 0.5) * 28.0,
                                Vy = -(22.0 + _rng.NextDouble() * 34.0),
                                Radius = (IsPetalOrLeaf ? 1.8 : 0.85) + _rng.NextDouble() * 1.25,
                                Angle = _rng.NextDouble() * 360.0,
                                Spin = (_rng.NextDouble() - 0.5) * 180.0,
                                Life = 0.35,
                                MaxLife = 0.35,
                                Alpha = 0.58,
                                ColorVariant = _rng.Next(3),
                                PullToCursor = false,
                                IsIceShard = false
                            });
                        }
                    }
                    else if (nearSnow)
                    {
                        DeformRidge(x, -0.35 * dt * 10.0, 20.0);
                    }

                    _gatherRadius = Math.Min(_config.snowballMaxRadius, _gatherRadius + radiusGain);

                    _gatherParticleTimer -= dt;
                    if (_gatherParticleTimer <= 0 && _gatherRadius < _config.snowballMaxRadius - 0.25)
                    {
                        _gatherParticleTimer = 0.048;
                        SpawnGatherGrain(x, y, _gatherRadius);
                    }
                }
            }
            else if (wantGatherHold && _accumulatedDepth >= 2.5 && IsPointInSnowInteractionZone(x, y) && !onShovel)
            {
                _isGathering = true;
                _gatherX = x;
                _gatherY = y;
                _gatherTime = 0.0;
                _gatherRadius = 3.2;
                _gatherParticleTimer = 0.0;
                _cursorHistory.Clear();
                RecordCursorSample(x, y);
            }
            else if (_hasLastCursor && _accumulatedDepth >= 2.5 && dist >= _config.sweepSpeedThreshold && _sweepCooldown <= 0)
            {
                double surfaceY = GetRidgeSurfaceYAt(x);
                double floorY = GetRidgeFloorY();
                if (x >= _config.ridgeSideMargin && x <= _width - _config.ridgeSideMargin &&
                    y >= surfaceY - _config.sweepBandPadding && y <= floorY + 6.0)
                {
                    TriggerSweepKickup(x, surfaceY, dx, dy, dist, dt);
                    _sweepCooldown = 0.022;
                }
            }

            _lastCursorX = x;
            _lastCursorY = y;
            _hasLastCursor = true;
        }

        private void ApplyCursorWake(double cx, double cy, double dx, double dy, double dt)
        {
            double radius = IsSummer ? Math.Max(58.0, _config.cursorWakeRadius * 2.1) : _config.cursorWakeRadius;
            double rSq = radius * radius;
            double invDt = 1.0 / Math.Max(0.006, dt);
            double cvx = Math.Max(-520.0, Math.Min(520.0, dx * invDt));
            double cvy = Math.Max(-520.0, Math.Min(520.0, dy * invDt));
            double strength = _config.cursorWakeStrength;

            for (int i = 0; i < _flakes.Length; i++)
            {
                var f = _flakes[i];
                double rx = f.X - cx;
                double ry = f.Y - cy;
                double dSq = rx * rx + ry * ry;
                if (dSq >= rSq || dSq < 0.25) continue;

                double d = Math.Sqrt(dSq);
                double falloff = 1.0 - (d / radius);
                double nx = rx / d;
                double ny = ry / d;

                if (IsSummer)
                {
                    double push = falloff * strength * 1.15;
                    f.WakeVx += nx * 82.0 * push;
                    f.WakeVy += ny * 82.0 * push;
                }
                else
                {
                    double push = falloff * strength * (0.45 + f.DepthLayer * 0.25);
                    f.WakeVx += (nx * 46.0 + cvx * 0.14) * push;
                    f.WakeVy += (ny * 36.0 + cvy * 0.10) * push;
                }

                double maxW = IsSummer ? 175.0 : 145.0;
                double wSq = f.WakeVx * f.WakeVx + f.WakeVy * f.WakeVy;
                if (wSq > maxW * maxW)
                {
                    double s = maxW / Math.Sqrt(wSq);
                    f.WakeVx *= s;
                    f.WakeVy *= s;
                }

                _flakes[i] = f;
            }
        }

        private void RecordCursorSample(double x, double y)
        {
            _cursorHistory.Enqueue(new CursorSample { X = x, Y = y, Time = _time });
            while (_cursorHistory.Count > 14 || (_cursorHistory.Count > 2 && _time - _cursorHistory.Peek().Time > 0.11))
            {
                _cursorHistory.Dequeue();
            }
        }

        private void CancelGather()
        {
            _isGathering = false;
            _gatherTime = 0.0;
            _gatherRadius = 0.0;
            _cursorHistory.Clear();
        }

        private void ReleaseSnowball()
        {
            double vx = 0.0;
            double vy = 0.0;

            if (_cursorHistory.Count >= 2)
            {
                CursorSample oldest = _cursorHistory.Peek();
                CursorSample newest = oldest;
                foreach (var s in _cursorHistory) newest = s;
                double spanT = newest.Time - oldest.Time;
                if (spanT > 0.008)
                {
                    vx = (newest.X - oldest.X) / spanT;
                    vy = (newest.Y - oldest.Y) / spanT;
                }
            }

            double speed = Math.Sqrt(vx * vx + vy * vy);
            if (speed > _config.throwMaxSpeed)
            {
                double scale = _config.throwMaxSpeed / speed;
                vx *= scale;
                vy *= scale;
            }

            if (speed > 140.0 && vy > -60.0 && vy < 120.0)
            {
                vy -= Math.Min(160.0, speed * 0.18);
            }

            if (_gatherRadius >= 4.4)
            {
                _snowballs.Add(new ThrownSnowball
                {
                    X = _gatherX,
                    Y = _gatherY,
                    Vx = vx,
                    Vy = vy,
                    Radius = _gatherRadius,
                    TrailTimer = 0.0,
                    Bounces = 0
                });
            }
            else
            {
                // Quick tap on snow ridge -> detect double-click to spawn minimalist snowman/ornament!
                if (_gatherTime < 0.22 && _time - _lastTapTime < 0.42 && Math.Abs(_gatherX - _lastTapX) < 22.0)
                {
                    TrySpawnOrnament(_gatherX);
                    _lastTapTime = -10.0;
                }
                else
                {
                    _lastTapTime = _time;
                    _lastTapX = _gatherX;
                    SpawnSplat(_gatherX, _gatherY, 4, 55.0);
                }
            }

            CancelGather();
        }

        private void TriggerSweepKickup(double x, double surfaceY, double dx, double dy, double dist, double dt)
        {
            double speed = Math.Min(1200.0, dist / Math.Max(0.004, dt));
            double normX = dx / Math.Max(0.001, dist);

            int count = (int)Math.Round((2 + Math.Min(4, speed / 220.0)) * _config.sweepParticleScale);
            count = Math.Max(1, Math.Min(7, count));

            for (int i = 0; i < count; i++)
            {
                if (_particles.Count >= MaxParticles) break;

                double spreadX = (_rng.NextDouble() - 0.5) * 42.0;
                double kickVx = normX * (35.0 + Math.Min(110.0, speed * 0.16)) + spreadX;
                double kickVy = -(38.0 + Math.Min(95.0, speed * 0.11) + _rng.NextDouble() * 36.0);
                double maxLife = 0.45 + _rng.NextDouble() * 0.45;

                _particles.Add(new KickParticle
                {
                    X = x + (_rng.NextDouble() - 0.5) * 14.0,
                    Y = surfaceY + (_rng.NextDouble() - 0.3) * 4.0,
                    Vx = kickVx,
                    Vy = kickVy,
                    Radius = (IsPetalOrLeaf ? 1.8 : 0.85) + _rng.NextDouble() * 1.45,
                    Angle = _rng.NextDouble() * 360.0,
                    Spin = (_rng.NextDouble() - 0.5) * 200.0,
                    Life = maxLife,
                    MaxLife = maxLife,
                    Alpha = 0.48 + _rng.NextDouble() * 0.36,
                    ColorVariant = _rng.Next(3),
                    PullToCursor = false,
                    IsIceShard = false
                });
            }

            DeformRidge(x, -Math.Min(1.6, 0.35 + speed * 0.0012), 18.0);
        }

        private void SpawnGatherGrain(double cx, double cy, double currentRadius)
        {
            if (_particles.Count >= MaxParticles) return;

            double angle = _rng.NextDouble() * Math.PI * 2.0;
            double dist = currentRadius + 14.0 + _rng.NextDouble() * 20.0;
            double px = cx + Math.Cos(angle) * dist;
            double py = cy + Math.Sin(angle) * dist;
            if (_rng.NextDouble() < 0.65)
            {
                py = Math.Min(GetRidgeFloorY() - 1.0, GetRidgeSurfaceYAt(px) + (_rng.NextDouble() - 0.5) * 4.0);
            }

            double maxLife = 0.26 + _rng.NextDouble() * 0.16;
            _particles.Add(new KickParticle
            {
                X = px,
                Y = py,
                Vx = 0,
                Vy = 0,
                Radius = (IsPetalOrLeaf ? 1.7 : 0.9) + _rng.NextDouble() * 1.1,
                Angle = _rng.NextDouble() * 360.0,
                Spin = (_rng.NextDouble() - 0.5) * 140.0,
                Life = maxLife,
                MaxLife = maxLife,
                Alpha = 0.68,
                ColorVariant = _rng.Next(3),
                PullToCursor = true,
                IsIceShard = false
            });
        }

        private void SpawnSplat(double x, double y, int count, double energy, bool isIce = false)
        {
            for (int i = 0; i < count; i++)
            {
                if (_particles.Count >= MaxParticles) break;
                double angle = isIce ? (Math.PI * 0.1 + Math.PI * 0.8 * _rng.NextDouble()) : (-Math.PI * _rng.NextDouble());
                if (!isIce && _rng.NextDouble() < 0.35) angle = _rng.NextDouble() * Math.PI * 2.0;
                double spd = energy * (0.35 + _rng.NextDouble() * 0.85);
                double maxLife = (isIce ? 0.55 : 0.38) + _rng.NextDouble() * 0.42;

                _particles.Add(new KickParticle
                {
                    X = x + (_rng.NextDouble() - 0.5) * 6.0,
                    Y = y + (_rng.NextDouble() - 0.5) * 6.0,
                    Vx = Math.Cos(angle) * spd,
                    Vy = Math.Sin(angle) * spd - (isIce ? -10.0 : 20.0),
                    Radius = (isIce ? 2.2 : (IsPetalOrLeaf ? 2.1 : 1.1)) + _rng.NextDouble() * 1.8,
                    Angle = _rng.NextDouble() * 360.0,
                    Spin = (_rng.NextDouble() - 0.5) * 280.0,
                    Life = maxLife,
                    MaxLife = maxLife,
                    Alpha = 0.68 + _rng.NextDouble() * 0.28,
                    ColorVariant = _rng.Next(3),
                    PullToCursor = false,
                    IsIceShard = isIce
                });
            }
        }

        private void SpawnWallDecal(double x, double y, double radius)
        {
            if (_decals.Count >= 14) _decals.RemoveAt(0);

            int blobCount = 5 + _rng.Next(3);
            var blobs = new DecalBlob[blobCount];
            blobs[0] = new DecalBlob { Ox = 0, Oy = 0, R = radius * (0.72 + _rng.NextDouble() * 0.25) };
            for (int i = 1; i < blobCount; i++)
            {
                double a = (Math.PI * 2.0 * i / (blobCount - 1)) + (_rng.NextDouble() - 0.5) * 0.6;
                double d = radius * (0.45 + _rng.NextDouble() * 0.55);
                blobs[i] = new DecalBlob
                {
                    Ox = Math.Cos(a) * d,
                    Oy = Math.Sin(a) * d,
                    R = radius * (0.28 + _rng.NextDouble() * 0.32)
                };
            }

            double life = 3.6 + _rng.NextDouble() * 1.4;
            _decals.Add(new SnowSplatDecal
            {
                X = x,
                Y = y,
                Life = life,
                MaxLife = life,
                SlideSpeed = 7.5 + _rng.NextDouble() * 6.0,
                Blobs = blobs
            });
        }

        private void DeformRidge(double x, double deltaH, double radiusPx)
        {
            if (IsSummer) return;
            double left = _config.ridgeSideMargin;
            double span = Math.Max(10.0, _width - _config.ridgeSideMargin * 2.0);
            double centerT = (x - left) / span;
            if (centerT < -0.05 || centerT > 1.05) return;

            double maxH = GetMaxRidgeHeight();
            double radiusSeg = (radiusPx / span) * RidgeSegments;
            int centerIdx = (int)(centerT * RidgeSegments);
            int range = Math.Max(2, (int)Math.Ceiling(radiusSeg));

            for (int i = Math.Max(1, centerIdx - range); i <= Math.Min(RidgeSegments - 1, centerIdx + range); i++)
            {
                double d = Math.Abs(i - centerIdx) / Math.Max(1.0, radiusSeg);
                if (d >= 1.0) continue;
                double falloff = 0.5 * (1.0 + Math.Cos(d * Math.PI));
                double next = _ridge[i] + deltaH * falloff;
                _ridge[i] = Math.Max(0.0, Math.Min(maxH, next));
            }
        }

        public void Step(double dt)
        {
            if (dt <= 0) return;
            if (dt > 0.05) dt = 0.05;
            _time += dt;

            double floorY = GetRidgeFloorY();
            double maxRidgeH = GetMaxRidgeHeight();

            // 1. Natural wind gusts
            UpdateGusts(dt);

            // 2. Time-based accumulation
            if (!IsSummer && _config.snowEnabled && !_isClearing)
            {
                if (_config.snowAccumulationPerMinute > 0.0)
                {
                    _accumulatedDepth = Math.Min(maxRidgeH, _accumulatedDepth + (_config.snowAccumulationPerMinute / 60.0) * dt);
                }

                if (string.Equals(_config.snowClearMode, "auto", StringComparison.OrdinalIgnoreCase) &&
                    _accumulatedDepth >= _height * _config.autoClearTriggerRatio)
                {
                    TriggerClearSnow();
                }
            }

            bool shouldShowShovel = !IsSummer && !_isClearing && _accumulatedDepth >= _config.shovelShowThreshold;
            double targetShovelAlpha = shouldShowShovel ? 1.0 : 0.0;
            _shovelAlpha += (targetShovelAlpha - _shovelAlpha) * Math.Min(1.0, dt * 6.5);
            if (_shovelAlpha < 0.01) _shovelAlpha = 0.0;

            // 2.5 Top icicle targets (winter easter egg)
            UpdateIcicles(dt);

            // 2.6 Update ridge ornaments (spring-damper wobble)
            for (int i = _ornaments.Count - 1; i >= 0; i--)
            {
                var o = _ornaments[i];
                o.PopScale = Math.Min(1.0, o.PopScale + dt * 4.5);
                double springAcc = -42.0 * o.TiltAngle - 6.5 * o.TiltVel;
                o.TiltVel += springAcc * dt;
                o.TiltAngle += o.TiltVel * dt;
                if (o.TiltAngle > 32.0) o.TiltAngle = 32.0;
                else if (o.TiltAngle < -32.0) o.TiltAngle = -32.0;
            }

            // 3. Clearing sweeper animation
            if (_isClearing)
            {
                UpdateClearingSweep(dt, floorY);
            }

            // 4. Ambient particles
            if (_config.snowEnabled)
            {
                double windBase = (_config.windStrength + _currentGust) * 22.0;
                double wakeDrag = Math.Exp((IsSummer ? -2.2 : -4.2) * dt);

                for (int i = 0; i < _flakes.Length; i++)
                {
                    var f = _flakes[i];
                    f.WakeVx *= wakeDrag;
                    f.WakeVy *= wakeDrag;

                    if (IsSummer)
                    {
                        double vx = Math.Cos(_time * f.SwayFreq * 0.7 + f.Phase) * f.SwayAmp;
                        double vy = Math.Sin(_time * f.SwayFreq * 0.55 + f.Phase * 1.3) * (f.SwayAmp * 0.75) + f.SpeedY * 0.25;
                        f.X += (vx + f.WakeVx) * dt;
                        f.Y += (vy + f.WakeVy) * dt;

                        if (f.X < -16) f.X = _width + 12;
                        else if (f.X > _width + 16) f.X = -12;
                        if (f.Y < -16) f.Y = _height + 12;
                        else if (f.Y > _height + 16) f.Y = -12;
                    }
                    else
                    {
                        double sway = Math.Sin(_time * f.SwayFreq + f.Phase) * f.SwayAmp;
                        f.X += (windBase * (0.6 + f.DepthLayer * 0.25) + sway + f.WakeVx) * dt;
                        f.Y += (f.SpeedY * _config.snowSpeedScale + f.WakeVy) * dt;
                        f.Angle += f.SpinSpeed * dt;

                        if (f.X < -14) f.X = _width + 10;
                        else if (f.X > _width + 14) f.X = -10;

                        double surfaceY = GetRidgeSurfaceYAt(f.X);
                        if (!_isClearing && f.Y >= surfaceY - 1.0)
                        {
                            DeformRidge(f.X, 0.045, 10.0);
                            f = CreateFlake(randomY: false);
                        }
                        else if (f.Y > _height + 14)
                        {
                            f = CreateFlake(randomY: false);
                        }
                    }

                    _flakes[i] = f;
                }
            }

            // 5. Relax bottom ridge
            if (!IsSummer && !_isClearing)
            {
                double relaxRate = Math.Min(1.0, dt * 0.34);
                double bumpScale = Math.Min(1.6, 0.35 + _accumulatedDepth * 0.035);
                for (int i = 1; i < RidgeSegments; i++)
                {
                    double targetH = Math.Max(0.0, Math.Min(maxRidgeH, (_accumulatedDepth + _ridgeBump[i] * bumpScale) * _edgeTaper[i]));
                    double neighborAvg = (_ridge[i - 1] + _ridge[i] * 2.0 + _ridge[i + 1]) * 0.25;
                    _ridge[i] = neighborAvg + (targetH - neighborAvg) * relaxRate;
                }
                _ridge[0] = 0.0;
                _ridge[RidgeSegments] = 0.0;
            }

            // 6. Dynamic particles
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                if (p.PullToCursor && _isGathering)
                {
                    double toX = _gatherX - p.X;
                    double toY = _gatherY - p.Y;
                    p.X += toX * Math.Min(1.0, dt * 11.5);
                    p.Y += toY * Math.Min(1.0, dt * 11.5);
                    if (toX * toX + toY * toY < _gatherRadius * _gatherRadius * 0.85)
                    {
                        _particles.RemoveAt(i);
                        continue;
                    }
                }
                else
                {
                    double drag = Math.Exp((p.IsIceShard ? -1.4 : -3.0) * dt);
                    p.Vx = p.Vx * drag + _currentGust * 14.0 * dt;
                    p.Vy = p.Vy * drag + (p.IsIceShard ? 520.0 : (IsPetalOrLeaf ? 175.0 : 260.0)) * dt;
                    p.X += p.Vx * dt;
                    p.Y += p.Vy * dt;
                    p.Angle += p.Spin * dt;

                    if (p.Y > floorY)
                    {
                        _particles.RemoveAt(i);
                        continue;
                    }
                }

                _particles[i] = p;
            }

            // 7. Melting wall decals
            for (int i = _decals.Count - 1; i >= 0; i--)
            {
                var d = _decals[i];
                d.Life -= dt;
                if (d.Life <= 0)
                {
                    _decals.RemoveAt(i);
                    continue;
                }
                double meltProgress = 1.0 - (d.Life / d.MaxLife);
                d.Y += d.SlideSpeed * (0.45 + meltProgress * 1.1) * dt;
            }

            // 8. Thrown snowballs
            for (int i = _snowballs.Count - 1; i >= 0; i--)
            {
                var b = _snowballs[i];
                double drag = Math.Exp(-0.45 * dt);
                b.Vx *= drag;
                b.Vy += _config.throwGravity * dt;
                b.X += b.Vx * dt;
                b.Y += b.Vy * dt;

                b.TrailTimer -= dt;
                if (b.TrailTimer <= 0 && _particles.Count < MaxParticles)
                {
                    b.TrailTimer = 0.028;
                    _particles.Add(new KickParticle
                    {
                        X = b.X + (_rng.NextDouble() - 0.5) * b.Radius * 0.7,
                        Y = b.Y + (_rng.NextDouble() - 0.5) * b.Radius * 0.7,
                        Vx = -b.Vx * 0.06 + (_rng.NextDouble() - 0.5) * 18.0,
                        Vy = -b.Vy * 0.06 + (_rng.NextDouble() - 0.5) * 18.0,
                        Radius = (IsPetalOrLeaf ? 1.8 : 1.0) + _rng.NextDouble() * 1.1,
                        Angle = _rng.NextDouble() * 360.0,
                        Spin = (_rng.NextDouble() - 0.5) * 180.0,
                        Life = 0.25,
                        MaxLife = 0.25,
                        Alpha = 0.5,
                        ColorVariant = _rng.Next(3),
                        PullToCursor = false,
                        IsIceShard = false
                    });
                }

                bool shattered = false;

                // Check hit against top icicle targets!
                for (int k = _icicles.Count - 1; k >= 0; k--)
                {
                    var ic = _icicles[k];
                    if (Math.Abs(b.X - ic.X) <= b.Radius + ic.HalfWidth + 4.0 &&
                        b.Y - b.Radius <= ic.Length + 4.0 && b.Y + b.Radius >= 0.0)
                    {
                        SpawnSplat(ic.X, ic.Length * 0.6, 12, 165.0, isIce: true);
                        SpawnSplat(b.X, b.Y, 9, 135.0, isIce: false);
                        _icicles.RemoveAt(k);
                        _icicleRespawnTimer = 16.0 + _rng.NextDouble() * 12.0;
                        shattered = true;
                        break;
                    }
                }

                // Check hit against ornaments
                if (!shattered)
                {
                    for (int k = _ornaments.Count - 1; k >= 0; k--)
                    {
                        var o = _ornaments[k];
                        double oy = GetRidgeSurfaceYAt(o.X) - 11.0;
                        double odx = b.X - o.X;
                        double ody = b.Y - oy;
                        if (odx * odx + ody * ody < (b.Radius + 10.0) * (b.Radius + 10.0) &&
                            Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy) > 220.0)
                        {
                            SpawnSplat(o.X, oy, 14, 150.0);
                            _ornaments.RemoveAt(k);
                            shattered = true;
                            break;
                        }
                    }
                }

                if (!shattered && b.X - b.Radius < 0)
                {
                    b.X = b.Radius;
                    if (Math.Abs(b.Vx) > 390.0 || b.Bounces >= 1)
                    {
                        SpawnSplat(b.X, b.Y, 13, Math.Min(215.0, Math.Abs(b.Vx) * 0.34));
                        SpawnWallDecal(3.0, b.Y, b.Radius);
                        shattered = true;
                    }
                    else
                    {
                        b.Vx = -b.Vx * 0.48;
                        b.Bounces++;
                        SpawnSplat(b.X, b.Y, 5, 85.0);
                    }
                }
                else if (!shattered && b.X + b.Radius > _width)
                {
                    b.X = _width - b.Radius;
                    if (Math.Abs(b.Vx) > 390.0 || b.Bounces >= 1)
                    {
                        SpawnSplat(b.X, b.Y, 13, Math.Min(215.0, Math.Abs(b.Vx) * 0.34));
                        SpawnWallDecal(_width - 3.0, b.Y, b.Radius);
                        shattered = true;
                    }
                    else
                    {
                        b.Vx = -b.Vx * 0.48;
                        b.Bounces++;
                        SpawnSplat(b.X, b.Y, 5, 85.0);
                    }
                }

                if (!shattered && b.Y - b.Radius < 0)
                {
                    b.Y = b.Radius;
                    if (Math.Abs(b.Vy) > 430.0)
                    {
                        SpawnSplat(b.X, b.Y, 13, Math.Min(195.0, Math.Abs(b.Vy) * 0.30));
                        SpawnWallDecal(b.X, 3.0, b.Radius);
                        shattered = true;
                    }
                    else
                    {
                        b.Vy = -b.Vy * 0.35;
                        SpawnSplat(b.X, b.Y, 4, 70.0);
                    }
                }

                double surfaceY = GetRidgeSurfaceYAt(b.X);
                if (!shattered && b.Y + b.Radius * 0.65 >= surfaceY)
                {
                    double impactSpeed = Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy);
                    if (_config.snowmanEasterEggEnabled && impactSpeed < 240.0 && b.Radius >= 6.5 && _rng.NextDouble() < 0.65)
                    {
                        TrySpawnOrnament(b.X);
                    }
                    else
                    {
                        int pieces = Math.Max(7, Math.Min(18, (int)(b.Radius * 0.95)));
                        SpawnSplat(b.X, surfaceY, pieces, Math.Max(75.0, Math.Min(230.0, impactSpeed * 0.28)));
                        DeformRidge(b.X, Math.Min(2.8, b.Radius * 0.16), b.Radius * 2.2);
                    }
                    shattered = true;
                }

                if (shattered) _snowballs.RemoveAt(i);
                else _snowballs[i] = b;
            }
        }

        private void UpdateIcicles(double dt)
        {
            if (!_config.icicleTargetEnabled || _activeTheme != "winter" || !_config.snowEnabled)
            {
                _icicles.Clear();
                return;
            }

            // Grow existing icicles gently
            for (int i = 0; i < _icicles.Count; i++)
            {
                var ic = _icicles[i];
                if (ic.Length < ic.TargetLength)
                {
                    ic.Length = Math.Min(ic.TargetLength, ic.Length + dt * 2.8);
                }
            }

            if (_accumulatedDepth < 14.0 || _icicles.Count >= 2) return;

            _icicleRespawnTimer -= dt;
            if (_icicleRespawnTimer <= 0.0)
            {
                _icicleRespawnTimer = 18.0 + _rng.NextDouble() * 14.0;
                double margin = Math.Min(90.0, _width * 0.12);
                double x = margin + _rng.NextDouble() * Math.Max(40.0, _width - margin * 2.0);
                // Keep icicles nicely spaced apart
                for (int i = 0; i < _icicles.Count; i++)
                {
                    if (Math.Abs(_icicles[i].X - x) < 70.0) return;
                }
                _icicles.Add(new TopIcicle
                {
                    X = x,
                    Length = 2.0,
                    TargetLength = 16.0 + _rng.NextDouble() * 12.0,
                    HalfWidth = 3.2 + _rng.NextDouble() * 1.6
                });
            }
        }

        private void UpdateGusts(double dt)
        {
            if (!_config.gustEnabled || !_config.snowEnabled || IsSummer)
            {
                _currentGust = 0.0;
                return;
            }

            if (_gustDuration > 0.0)
            {
                _gustElapsed += dt;
                if (_gustElapsed >= _gustDuration)
                {
                    _gustDuration = 0.0;
                    _currentGust = 0.0;
                    _nextGustTimer = 12.0 + _rng.NextDouble() * 11.0;
                }
                else
                {
                    double t = _gustElapsed / _gustDuration;
                    _currentGust = Math.Sin(t * Math.PI) * _gustPeak;

                    if (Math.Abs(_currentGust) > 0.75 && _accumulatedDepth >= 5.0)
                    {
                        _gustWispTimer -= dt;
                        if (_gustWispTimer <= 0 && _particles.Count < MaxParticles)
                        {
                            _gustWispTimer = 0.14 + _rng.NextDouble() * 0.12;
                            double wx = _config.ridgeSideMargin + _rng.NextDouble() * Math.Max(10.0, _width - _config.ridgeSideMargin * 2.0);
                            double wy = GetRidgeSurfaceYAt(wx);
                            double dir = _currentGust >= 0 ? 1.0 : -1.0;
                            _particles.Add(new KickParticle
                            {
                                X = wx,
                                Y = wy - 1.0,
                                Vx = dir * (48.0 + _rng.NextDouble() * 55.0),
                                Vy = -(14.0 + _rng.NextDouble() * 22.0),
                                Radius = (IsPetalOrLeaf ? 1.8 : 0.8) + _rng.NextDouble() * 1.1,
                                Angle = _rng.NextDouble() * 360.0,
                                Spin = (_rng.NextDouble() - 0.5) * 160.0,
                                Life = 0.65 + _rng.NextDouble() * 0.45,
                                MaxLife = 1.1,
                                Alpha = 0.48,
                                ColorVariant = _rng.Next(3),
                                PullToCursor = false,
                                IsIceShard = false
                            });
                        }
                    }
                }
            }
            else
            {
                _nextGustTimer -= dt;
                if (_nextGustTimer <= 0.0)
                {
                    _gustDuration = 3.2 + _rng.NextDouble() * 2.0;
                    _gustElapsed = 0.0;
                    double baseDir = _config.windStrength >= 0 ? 1.0 : -1.0;
                    _gustPeak = baseDir * (1.35 + _rng.NextDouble() * 1.15);
                }
            }
        }

        private void UpdateClearingSweep(double dt, double floorY)
        {
            double duration = 1.45;
            _clearProgress += dt / duration;
            if (_clearProgress >= 1.0)
            {
                _isClearing = false;
                _clearProgress = 0.0;
                _accumulatedDepth = 0.0;
                GenerateRandomRidgeProfile(resetCurrent: false);
                for (int i = 0; i <= RidgeSegments; i++) _ridge[i] = 0.0;
                _ornaments.Clear();
                return;
            }

            double eased = _clearProgress < 0.5
                ? 2.0 * _clearProgress * _clearProgress
                : 1.0 - Math.Pow(-2.0 * _clearProgress + 2.0, 2.0) / 2.0;

            double startX = _width + 26.0;
            double endX = -38.0;
            _clearX = startX + (endX - startX) * eased;

            // Sweep away ornaments in the path
            for (int i = _ornaments.Count - 1; i >= 0; i--)
            {
                if (_ornaments[i].X >= _clearX - 10.0)
                {
                    SpawnSplat(_ornaments[i].X, GetRidgeSurfaceYAt(_ornaments[i].X) - 8.0, 9, 120.0);
                    _ornaments.RemoveAt(i);
                }
            }

            double left = _config.ridgeSideMargin;
            double span = Math.Max(10.0, _width - _config.ridgeSideMargin * 2.0);
            double sweptHeight = 0.0;

            for (int i = 0; i <= RidgeSegments; i++)
            {
                double segX = left + span * i / RidgeSegments;
                if (segX >= _clearX - 10.0)
                {
                    if (_ridge[i] > sweptHeight) sweptHeight = _ridge[i];
                    _ridge[i] = 0.0;
                }
            }

            _clearParticleTimer -= dt;
            if (_clearParticleTimer <= 0 && sweptHeight > 1.5 && _clearX > 0 && _clearX < _width)
            {
                _clearParticleTimer = 0.018;
                int count = Math.Min(6, 2 + (int)(sweptHeight / 28.0));
                for (int k = 0; k < count; k++)
                {
                    if (_particles.Count >= MaxParticles) break;
                    double py = floorY - _rng.NextDouble() * Math.Min(sweptHeight, 90.0);
                    _particles.Add(new KickParticle
                    {
                        X = _clearX - 6.0 + (_rng.NextDouble() - 0.5) * 10.0,
                        Y = py,
                        Vx = -(95.0 + _rng.NextDouble() * 140.0),
                        Vy = -(55.0 + _rng.NextDouble() * 110.0),
                        Radius = (IsPetalOrLeaf ? 2.0 : 1.0) + _rng.NextDouble() * 1.8,
                        Angle = _rng.NextDouble() * 360.0,
                        Spin = (_rng.NextDouble() - 0.5) * 240.0,
                        Life = 0.45 + _rng.NextDouble() * 0.40,
                        MaxLife = 0.85,
                        Alpha = 0.68,
                        ColorVariant = _rng.Next(3),
                        PullToCursor = false,
                        IsIceShard = false
                    });
                }
            }
        }

        public void Render(DrawingContext dc)
        {
            if (_width <= 10 || _height <= 10) return;

            // 1. Ambient particles
            if (_config.snowEnabled)
            {
                for (int i = 0; i < _flakes.Length; i++)
                {
                    var f = _flakes[i];
                    double alpha = f.Alpha;
                    if (IsSummer)
                    {
                        double pulse = 0.35 + 0.65 * (0.5 + 0.5 * Math.Sin(_time * (1.8 + f.SwayFreq) + f.Phase));
                        alpha *= pulse;
                        int gIdx = ClampIdx((int)(alpha * 9.0));
                        dc.DrawEllipse(_fireflyGlowBrushes[gIdx], null, new Point(f.X, f.Y), f.Radius * 3.8, f.Radius * 3.8);
                        dc.DrawEllipse(_particleBrushes[f.ColorVariant, gIdx], null, new Point(f.X, f.Y), f.Radius * 0.85, f.Radius * 0.85);
                    }
                    else if (IsPetalOrLeaf)
                    {
                        int bIdx = ClampIdx((int)(alpha * 9.0));
                        DrawRotatedPetal(dc, _particleBrushes[f.ColorVariant, bIdx], f.X, f.Y, f.Radius, f.Angle);
                    }
                    else
                    {
                        int bIdx = ClampIdx((int)(alpha * 9.0));
                        dc.DrawEllipse(_particleBrushes[f.ColorVariant, bIdx], null, new Point(f.X, f.Y), f.Radius, f.Radius);
                    }
                }
            }

            // 1.5 Top translucent icicles
            for (int i = 0; i < _icicles.Count; i++)
            {
                RenderIcicle(dc, _icicles[i]);
            }

            // 2. Wall melting decals
            for (int i = 0; i < _decals.Count; i++)
            {
                var d = _decals[i];
                double fade = Math.Max(0.0, Math.Min(1.0, d.Life / d.MaxLife));
                double shrink = 0.62 + 0.38 * fade;
                int bIdx = ClampIdx((int)(fade * 9.0));
                var brush = _decalBrushes[bIdx];
                for (int j = 0; j < d.Blobs.Length; j++)
                {
                    var bl = d.Blobs[j];
                    dc.DrawEllipse(brush, null, new Point(d.X + bl.Ox * shrink, d.Y + bl.Oy * shrink), bl.R * shrink, bl.R * shrink);
                }
            }

            // 3. Bottom irregular seasonal pile & ornaments
            if (IsSummer)
            {
                RenderSummerMeadow(dc);
            }
            else
            {
                RenderRidge(dc);

                for (int i = 0; i < _ornaments.Count; i++)
                {
                    RenderOrnament(dc, _ornaments[i]);
                }

                if (_isClearing)
                    RenderActiveSweeper(dc);
                else if (_shovelAlpha > 0.02)
                    RenderShovelButton(dc);
            }

            // 4. Dynamic particles & ice shards
            for (int i = 0; i < _particles.Count; i++)
            {
                var p = _particles[i];
                double fade = Math.Max(0.0, Math.Min(1.0, p.Life / p.MaxLife));
                if (p.IsIceShard)
                {
                    dc.PushOpacity(fade);
                    dc.PushTransform(new RotateTransform(p.Angle, p.X, p.Y));
                    dc.DrawRectangle(_iceShardBrush, null, new Rect(p.X - p.Radius * 0.45, p.Y - p.Radius, p.Radius * 0.9, p.Radius * 2.0));
                    dc.Pop();
                    dc.Pop();
                }
                else
                {
                    int bIdx = ClampIdx((int)(p.Alpha * fade * 9.0));
                    if (IsPetalOrLeaf)
                        DrawRotatedPetal(dc, _particleBrushes[p.ColorVariant, bIdx], p.X, p.Y, p.Radius, p.Angle);
                    else
                        dc.DrawEllipse(_particleBrushes[p.ColorVariant, bIdx], null, new Point(p.X, p.Y), p.Radius, p.Radius);
                }
            }

            // 5. Active gathering/rolling ball
            if (_isGathering && _gatherRadius > 1.0)
            {
                double jitter = _gatherRadius < _config.snowballMaxRadius - 0.5 ? 0.45 : 0.15;
                double jx = Math.Sin(_time * 42.0) * jitter;
                double jy = Math.Cos(_time * 37.0) * jitter;
                dc.DrawEllipse(_snowballBrush, _snowballOutlinePen, new Point(_gatherX + jx, _gatherY + jy), _gatherRadius, _gatherRadius);
            }

            // 6. Thrown balls
            for (int i = 0; i < _snowballs.Count; i++)
            {
                var b = _snowballs[i];
                dc.DrawEllipse(_snowballBrush, _snowballOutlinePen, new Point(b.X, b.Y), b.Radius, b.Radius);
            }
        }

        private void RenderIcicle(DrawingContext dc, TopIcicle ic)
        {
            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                g.BeginFigure(new Point(ic.X - ic.HalfWidth, 0.0), true, true);
                g.LineTo(new Point(ic.X + ic.HalfWidth, 0.0), true, true);
                g.LineTo(new Point(ic.X + 0.4, ic.Length), true, true);
            }
            geo.Freeze();
            dc.DrawGeometry(_icicleFillBrush, null, geo);
            dc.DrawLine(_icicleHighlightPen, new Point(ic.X - ic.HalfWidth * 0.35, 1.0), new Point(ic.X, ic.Length * 0.82));
        }

        private void RenderOrnament(DrawingContext dc, RidgeOrnament o)
        {
            double baseY = GetRidgeSurfaceYAt(o.X) + 1.5;
            dc.PushTransform(new RotateTransform(o.TiltAngle, o.X, baseY));
            dc.PushTransform(new ScaleTransform(o.PopScale, o.PopScale, o.X, baseY));

            if (_activeTheme == "spring")
            {
                // Minimalist sakura lantern (20px)
                dc.DrawEllipse(_lanternBodyBrush, _snowballOutlinePen, new Point(o.X, baseY - 9.0), 7.5, 8.5);
                dc.DrawRoundedRectangle(_lanternCapBrush, null, new Rect(o.X - 4.0, baseY - 19.0, 8.0, 2.5), 1.0, 1.0);
                dc.DrawRoundedRectangle(_lanternCapBrush, null, new Rect(o.X - 3.5, baseY - 1.8, 7.0, 2.0), 1.0, 1.0);
            }
            else if (_activeTheme == "autumn")
            {
                // Minimalist tiny autumn pumpkin (18px)
                dc.DrawEllipse(_pumpkinBodyBrush, null, new Point(o.X - 3.2, baseY - 7.0), 5.5, 6.8);
                dc.DrawEllipse(_pumpkinBodyBrush, null, new Point(o.X + 3.2, baseY - 7.0), 5.5, 6.8);
                dc.DrawEllipse(_pumpkinBodyBrush, _snowballOutlinePen, new Point(o.X, baseY - 7.2), 5.2, 7.2);
                dc.DrawLine(_pumpkinStemPen, new Point(o.X, baseY - 14.0), new Point(o.X + 1.8, baseY - 17.5));
            }
            else
            {
                // Minimalist 22px snowman (winter)
                dc.DrawEllipse(_snowballBrush, _snowballOutlinePen, new Point(o.X, baseY - 6.5), 7.2, 6.8);
                dc.DrawEllipse(_snowballBrush, _snowballOutlinePen, new Point(o.X, baseY - 16.5), 5.0, 4.9);
                // Scarf
                dc.DrawLine(_snowmanScarfPen, new Point(o.X - 4.4, baseY - 12.2), new Point(o.X + 4.4, baseY - 12.2));
                dc.DrawLine(_snowmanScarfPen, new Point(o.X + 2.2, baseY - 12.0), new Point(o.X + 3.6, baseY - 8.6));
                // Eyes & carrot nose
                dc.DrawEllipse(_snowmanEyeBrush, null, new Point(o.X - 1.8, baseY - 17.6), 0.85, 0.85);
                dc.DrawEllipse(_snowmanEyeBrush, null, new Point(o.X + 1.8, baseY - 17.6), 0.85, 0.85);
                dc.DrawEllipse(_snowmanNoseBrush, null, new Point(o.X + 0.6, baseY - 15.8), 1.7, 0.85);
            }

            dc.Pop();
            dc.Pop();
        }

        private static int ClampIdx(int idx)
        {
            return idx < 0 ? 0 : (idx > 9 ? 9 : idx);
        }

        private static void DrawRotatedPetal(DrawingContext dc, Brush brush, double x, double y, double r, double angleDeg)
        {
            dc.PushTransform(new RotateTransform(angleDeg, x, y));
            dc.DrawEllipse(brush, null, new Point(x, y), r * 1.15, r * 0.62);
            dc.Pop();
        }

        private void RenderSummerMeadow(DrawingContext dc)
        {
            double left = _config.ridgeSideMargin;
            double span = Math.Max(10.0, _width - _config.ridgeSideMargin * 2.0);
            double floorY = GetRidgeFloorY();

            var fillGeo = new StreamGeometry();
            var topGeo = new StreamGeometry();

            using (var fg = fillGeo.Open())
            using (var tg = topGeo.Open())
            {
                double h0 = Math.Max(0.0, (6.5 + _ridgeBump[0]) * _edgeTaper[0]);
                var pPrev = new Point(left, floorY - h0);
                fg.BeginFigure(new Point(left, floorY), true, true);
                fg.LineTo(pPrev, false, false);
                tg.BeginFigure(pPrev, false, false);

                for (int i = 1; i <= RidgeSegments; i++)
                {
                    double x = left + span * i / RidgeSegments;
                    double h = Math.Max(0.0, (6.5 + _ridgeBump[i]) * _edgeTaper[i]);
                    var pCurr = new Point(x, floorY - h);
                    var mid = new Point((pPrev.X + pCurr.X) * 0.5, (pPrev.Y + pCurr.Y) * 0.5);
                    fg.QuadraticBezierTo(pPrev, mid, false, false);
                    tg.QuadraticBezierTo(pPrev, mid, true, true);
                    pPrev = pCurr;
                }

                fg.LineTo(pPrev, false, false);
                tg.LineTo(pPrev, true, true);
                fg.LineTo(new Point(left + span, floorY), false, false);
            }

            fillGeo.Freeze();
            topGeo.Freeze();
            dc.DrawGeometry(_ridgeFillBrush, null, fillGeo);
            dc.DrawGeometry(null, _ridgeHighlightPen, topGeo);

            // Subtle breathing dewdrop glow specks nestled in the irregular summer contour
            for (int k = 0; k < _ridgeAccents.Length; k++)
            {
                var a = _ridgeAccents[k];
                int idx = Math.Max(0, Math.Min(RidgeSegments, (int)(a.T * RidgeSegments)));
                double h = Math.Max(0.0, (6.5 + _ridgeBump[idx]) * _edgeTaper[idx]);
                if (h < 2.2) continue;
                double ax = left + span * a.T;
                double ay = floorY - h * (1.0 - a.DepthFrac * 0.5);
                double pulse = 0.3 + 0.7 * (0.5 + 0.5 * Math.Sin(_time * 1.6 + k * 0.9));
                int bIdx = ClampIdx((int)(a.Alpha * pulse * 9.0));
                dc.DrawEllipse(_particleBrushes[a.ColorVariant, bIdx], null, new Point(ax, ay), a.Radius * 0.75, a.Radius * 0.75);
            }
        }

        private void RenderRidge(DrawingContext dc)
        {
            double maxH = 0.0;
            for (int i = 0; i <= RidgeSegments; i++)
            {
                if (_ridge[i] > maxH) maxH = _ridge[i];
            }
            if (maxH < 0.35) return;

            double left = _config.ridgeSideMargin;
            double span = Math.Max(10.0, _width - _config.ridgeSideMargin * 2.0);
            double floorY = GetRidgeFloorY();

            var fillGeo = new StreamGeometry();
            var topGeo = new StreamGeometry();

            using (var fg = fillGeo.Open())
            using (var tg = topGeo.Open())
            {
                var pPrev = new Point(left, floorY - _ridge[0]);
                fg.BeginFigure(new Point(left, floorY), true, true);
                fg.LineTo(pPrev, false, false);
                tg.BeginFigure(pPrev, false, false);

                for (int i = 1; i <= RidgeSegments; i++)
                {
                    double x = left + span * i / RidgeSegments;
                    var pCurr = new Point(x, floorY - _ridge[i]);
                    var mid = new Point((pPrev.X + pCurr.X) * 0.5, (pPrev.Y + pCurr.Y) * 0.5);
                    fg.QuadraticBezierTo(pPrev, mid, false, false);
                    tg.QuadraticBezierTo(pPrev, mid, true, true);
                    pPrev = pCurr;
                }

                fg.LineTo(pPrev, false, false);
                tg.LineTo(pPrev, true, true);
                fg.LineTo(new Point(left + span, floorY), false, false);
            }

            fillGeo.Freeze();
            topGeo.Freeze();

            dc.DrawGeometry(_ridgeFillBrush, null, fillGeo);
            dc.DrawGeometry(null, _ridgeHighlightPen, topGeo);

            // Render resting seasonal texture accents inside the pile (petals/leaves/snow sparkles)
            for (int k = 0; k < _ridgeAccents.Length; k++)
            {
                var a = _ridgeAccents[k];
                int idx = Math.Max(0, Math.Min(RidgeSegments, (int)(a.T * RidgeSegments)));
                double localH = _ridge[idx];
                if (localH < 3.5) continue;

                double ax = left + span * a.T;
                double ay = floorY - localH * (1.0 - a.DepthFrac * 0.72);
                int bIdx = ClampIdx((int)(a.Alpha * 9.0));

                if (IsPetalOrLeaf)
                {
                    DrawRotatedPetal(dc, _particleBrushes[a.ColorVariant, bIdx], ax, ay, a.Radius, a.Angle);
                }
                else
                {
                    dc.DrawEllipse(_particleBrushes[a.ColorVariant, bIdx], null, new Point(ax, ay), a.Radius * 0.7, a.Radius * 0.7);
                }
            }
        }

        private void RenderShovelButton(DrawingContext dc)
        {
            Rect r = GetShovelButtonRect();
            dc.PushOpacity(_shovelAlpha);

            dc.DrawRoundedRectangle(
                _shovelHovered ? _shovelBgHoverBrush : _shovelBgBrush,
                _shovelHovered ? _shovelBorderHoverPen : _shovelBorderPen,
                r, 9.0, 9.0);

            double cx = r.Left + r.Width * 0.5;
            double cy = r.Top + r.Height * 0.5;

            dc.DrawLine(_shovelIconPen, new Point(cx + 6.5, cy - 7.0), new Point(cx - 1.0, cy + 0.5));
            dc.DrawLine(_shovelIconPen, new Point(cx + 4.5, cy - 9.0), new Point(cx + 8.5, cy - 5.0));

            var blade = new StreamGeometry();
            using (var g = blade.Open())
            {
                g.BeginFigure(new Point(cx - 4.0, cy - 2.5), true, true);
                g.LineTo(new Point(cx + 2.0, cy + 3.5), true, true);
                g.LineTo(new Point(cx - 3.5, cy + 8.5), true, true);
                g.LineTo(new Point(cx - 8.5, cy + 3.5), true, true);
            }
            blade.Freeze();
            dc.DrawGeometry(_shovelBladeBrush, null, blade);

            dc.Pop();
        }

        private void RenderActiveSweeper(DrawingContext dc)
        {
            double floorY = GetRidgeFloorY();
            double bladeHeight = Math.Max(28.0, Math.Min(110.0, _accumulatedDepth + 14.0));
            double topY = floorY - bladeHeight;

            var plowGeo = new StreamGeometry();
            using (var g = plowGeo.Open())
            {
                g.BeginFigure(new Point(_clearX + 8.0, topY), true, true);
                g.QuadraticBezierTo(new Point(_clearX - 10.0, topY + bladeHeight * 0.55), new Point(_clearX - 4.0, floorY), true, true);
                g.LineTo(new Point(_clearX + 6.0, floorY), true, true);
                g.QuadraticBezierTo(new Point(_clearX + 2.0, topY + bladeHeight * 0.52), new Point(_clearX + 14.0, topY + 2.0), true, true);
            }
            plowGeo.Freeze();

            dc.DrawGeometry(_shovelBladeBrush, _shovelBorderHoverPen, plowGeo);
        }
    }
}
