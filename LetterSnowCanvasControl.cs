using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Finland_Client
{
    public class LetterSnowCanvasControl : Canvas
    {
        private readonly List<LetterSnowflake> _snowflakes = new();
        private readonly Random _random = new();

        private bool _running;
        private bool _initialized;

        // Roughly 5 cm on a normal 96 DPI WPF display.
        // 1 cm ≈ 37.8 device-independent pixels.
        private const double FallDistance = 190.0;

        private const int MaximumSnowflakes = 35;

        private sealed class LetterSnowflake
        {
            public Ellipse Visual = null!;

            public double X;
            public double Y;

            public double Speed;
            public double Drift;

            public double Size;

            public double Phase;
            public double PhaseSpeed;

            public double StartY;
        }

        public LetterSnowCanvasControl()
        {
            IsHitTestVisible = false;
            ClipToBounds = true;

            Loaded += LetterSnowCanvasControl_Loaded;
            Unloaded += LetterSnowCanvasControl_Unloaded;
        }

        private void LetterSnowCanvasControl_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            _initialized = true;

            if (_running)
            {
                CreateSnow();
            }
        }

        private void LetterSnowCanvasControl_Unloaded(
            object sender,
            RoutedEventArgs e)
        {
            _initialized = false;
        }

        // =========================================================
        // START
        // =========================================================

        public void StartSnow()
        {
            _running = true;

            Visibility = Visibility.Visible;

            if (!_initialized)
                return;

            if (_snowflakes.Count == 0)
            {
                CreateSnow();
            }
        }

        // =========================================================
        // STOP
        // =========================================================

        public void StopSnow()
        {
            _running = false;

            Visibility = Visibility.Collapsed;

            Children.Clear();
            _snowflakes.Clear();
        }

        // =========================================================
        // CREATE
        // =========================================================

        private void CreateSnow()
        {
            Children.Clear();
            _snowflakes.Clear();

            if (ActualWidth <= 0 ||
                ActualHeight <= 0)
            {
                return;
            }

            // Positions correspond to the snow caps
            // already placed on the FINLAND text.
            double[] spawnPositions =
            {
                100,
                145,
                193,
                285,
                343,
                395,
                450
            };

            for (int i = 0; i < MaximumSnowflakes; i++)
            {
                double spawnX =
                    spawnPositions[
                        _random.Next(
                            spawnPositions.Length)];

                // Slight variation so they don't all
                // start at exactly the same position.
                spawnX +=
                    _random.NextDouble() * 12.0 - 6.0;

                CreateSnowflake(spawnX);
            }
        }

        private void CreateSnowflake(
            double spawnX)
        {
            double size =
                _random.NextDouble() * 3.0 + 2.0;

            Ellipse visual =
                new Ellipse
                {
                    Width = size,
                    Height = size,

                    Fill =
                        new SolidColorBrush(
                            Color.FromArgb(
                                235,
                                250,
                                253,
                                255)),

                    IsHitTestVisible = false
                };

            LetterSnowflake snowflake =
                new LetterSnowflake
                {
                    Visual = visual,

                    Size = size,

                    X = spawnX,

                    // Start around the top of the letters.
                    Y =
                        _random.NextDouble() *
                        35.0 + 55.0,

                    StartY = 55.0,

                    Speed =
                        _random.NextDouble() *
                        30.0 + 25.0,

                    Drift =
                        _random.NextDouble() *
                        8.0 + 3.0,

                    Phase =
                        _random.NextDouble() *
                        Math.PI * 2,

                    PhaseSpeed =
                        _random.NextDouble() *
                        2.0 + 1.0
                };

            _snowflakes.Add(snowflake);

            Children.Add(visual);

            Canvas.SetLeft(
                visual,
                snowflake.X);

            Canvas.SetTop(
                visual,
                snowflake.Y);
        }

        // =========================================================
        // UPDATE
        // =========================================================

        public void UpdateSnow(
            double deltaTime)
        {
            if (!_running ||
                !_initialized ||
                ActualWidth <= 0 ||
                ActualHeight <= 0)
            {
                return;
            }

            deltaTime =
                Math.Clamp(
                    deltaTime,
                    0.001,
                    0.035);

            for (int i = _snowflakes.Count - 1;
                 i >= 0;
                 i--)
            {
                LetterSnowflake snowflake =
                    _snowflakes[i];

                // Fall.
                snowflake.Y +=
                    snowflake.Speed *
                    deltaTime;

                // Side-to-side movement.
                snowflake.Phase +=
                    snowflake.PhaseSpeed *
                    deltaTime;

                snowflake.X +=
                    Math.Sin(
                        snowflake.Phase) *
                    snowflake.Drift *
                    deltaTime;

                // Distance fallen from the letters.
                double distance =
                    snowflake.Y -
                    snowflake.StartY;

                // Fade near the bottom.
                double fadeStart =
                    FallDistance * 0.65;

                if (distance > fadeStart)
                {
                    double fade =
                        1.0 -
                        ((distance - fadeStart) /
                         (FallDistance - fadeStart));

                    fade =
                        Math.Clamp(
                            fade,
                            0.0,
                            1.0);

                    snowflake.Visual.Opacity =
                        fade;
                }

                // Remove after approximately 5 cm.
                if (distance >= FallDistance)
                {
                    Children.Remove(
                        snowflake.Visual);

                    _snowflakes.RemoveAt(i);

                    // Spawn a new snowflake
                    // from another letter.
                    double[] spawnPositions =
                    {
                        100,
                        145,
                        193,
                        285,
                        343,
                        395,
                        450
                    };

                    double spawnX =
                        spawnPositions[
                            _random.Next(
                                spawnPositions.Length)];

                    spawnX +=
                        _random.NextDouble() *
                        12.0 - 6.0;

                    CreateSnowflake(spawnX);

                    continue;
                }

                Canvas.SetLeft(
                    snowflake.Visual,
                    snowflake.X);

                Canvas.SetTop(
                    snowflake.Visual,
                    snowflake.Y);
            }
        }

        // =========================================================
        // DIRECT ENABLE/DISABLE
        // =========================================================

        public void SetSnowEnabled(
            bool enabled)
        {
            if (enabled)
                StartSnow();
            else
                StopSnow();
        }
    }
}