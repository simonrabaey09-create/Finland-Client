using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Finland_Client
{
    public class SnowCanvasControl : Canvas
    {
        private readonly List<Snowflake> _snowflakes = new();
        private readonly Random _random = new();

        private bool _snowEnabled;
        private bool _initialized;

        private DispatcherTimer? _letterSnowTimer;

        private const int MinimumSnowflakes = 70;
        private const int MaximumSnowflakes = 150;

        // =========================================================
        // LETTER SNOW
        // =========================================================

        public bool LetterSnowMode { get; set; }

        private sealed class Snowflake
        {
            public Canvas Visual = null!;

            public double X;
            public double Y;

            public double Speed;
            public double Drift;

            public double Size;

            public double Sway;
            public double SwaySpeed;
            public double Phase;

            public double Rotation;
            public double RotationSpeed;

            public double Opacity;

            public bool LetterSnow;
        }

        public SnowCanvasControl()
        {
            IsHitTestVisible = false;
            ClipToBounds = true;

            Loaded += SnowCanvasControl_Loaded;
            Unloaded += SnowCanvasControl_Unloaded;
        }

        // =========================================================
        // LOADED
        // =========================================================

        private void SnowCanvasControl_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            _initialized = true;

            if (LetterSnowMode)
            {
                StartLetterSnowAnimation();
            }
            else if (_snowEnabled)
            {
                CreateSnow();
            }
        }

        private void SnowCanvasControl_Unloaded(
            object sender,
            RoutedEventArgs e)
        {
            _initialized = false;

            StopLetterSnowAnimation();
        }

        // =========================================================
        // CREATE BACKGROUND SNOW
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

            double area =
                ActualWidth * ActualHeight;

            int amount =
                (int)(area / 8500);

            amount = Math.Clamp(
                amount,
                MinimumSnowflakes,
                MaximumSnowflakes);

            for (int i = 0; i < amount; i++)
            {
                CreateSnowflake(true);
            }
        }

        private void CreateSnowflake(
            bool randomPosition)
        {
            double size =
                _random.NextDouble() * 4.5 + 2.5;

            Canvas visual =
                CreateSnowflakeVisual(size);

            Snowflake snowflake =
                new Snowflake
                {
                    Visual = visual,

                    Size = size,

                    X =
                        _random.NextDouble() *
                        Math.Max(ActualWidth, 1),

                    Y =
                        randomPosition
                            ? _random.NextDouble() *
                              Math.Max(ActualHeight, 1)
                            : -20,

                    Speed =
                        _random.NextDouble() *
                        25.0 + 15.0,

                    Drift =
                        _random.NextDouble() *
                        10.0 + 2.0,

                    Sway =
                        _random.NextDouble() *
                        5.0 + 1.5,

                    SwaySpeed =
                        _random.NextDouble() *
                        1.3 + 0.35,

                    Phase =
                        _random.NextDouble() *
                        Math.PI * 2,

                    Rotation =
                        _random.NextDouble() *
                        360.0,

                    RotationSpeed =
                        _random.NextDouble() *
                        30.0 - 15.0,

                    Opacity =
                        _random.NextDouble() *
                        0.45 + 0.45,

                    LetterSnow = false
                };

            visual.Opacity =
                snowflake.Opacity;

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
        // SNOWFLAKE VISUAL
        // =========================================================

        private Canvas CreateSnowflakeVisual(
            double size)
        {
            Canvas canvas =
                new Canvas
                {
                    Width = size,
                    Height = size,

                    IsHitTestVisible = false
                };

            double center =
                size / 2.0;

            double radius =
                size / 2.0 - 0.25;

            SolidColorBrush brush =
                new SolidColorBrush(
                    Color.FromArgb(
                        235,
                        245,
                        251,
                        255));

            if (size < 3.3)
            {
                Ellipse dot =
                    new Ellipse
                    {
                        Width = size * 0.8,
                        Height = size * 0.8,
                        Fill = brush
                    };

                Canvas.SetLeft(
                    dot,
                    center - dot.Width / 2);

                Canvas.SetTop(
                    dot,
                    center - dot.Height / 2);

                canvas.Children.Add(dot);

                return canvas;
            }

            for (int i = 0; i < 6; i++)
            {
                double angle =
                    i * Math.PI / 3.0;

                double endX =
                    center +
                    Math.Cos(angle) *
                    radius;

                double endY =
                    center +
                    Math.Sin(angle) *
                    radius;

                Line mainArm =
                    new Line
                    {
                        X1 = center,
                        Y1 = center,

                        X2 = endX,
                        Y2 = endY,

                        Stroke = brush,
                        StrokeThickness = 0.55,

                        StrokeStartLineCap =
                            PenLineCap.Round,

                        StrokeEndLineCap =
                            PenLineCap.Round
                    };

                canvas.Children.Add(mainArm);

                double branchDistance =
                    radius * 0.48;

                double branchLength =
                    radius * 0.28;

                double branchX =
                    center +
                    Math.Cos(angle) *
                    branchDistance;

                double branchY =
                    center +
                    Math.Sin(angle) *
                    branchDistance;

                double branchAngle1 =
                    angle + Math.PI * 0.72;

                double branchAngle2 =
                    angle - Math.PI * 0.72;

                Line branch1 =
                    new Line
                    {
                        X1 = branchX,
                        Y1 = branchY,

                        X2 =
                            branchX +
                            Math.Cos(branchAngle1) *
                            branchLength,

                        Y2 =
                            branchY +
                            Math.Sin(branchAngle1) *
                            branchLength,

                        Stroke = brush,
                        StrokeThickness = 0.45,

                        StrokeStartLineCap =
                            PenLineCap.Round,

                        StrokeEndLineCap =
                            PenLineCap.Round
                    };

                Line branch2 =
                    new Line
                    {
                        X1 = branchX,
                        Y1 = branchY,

                        X2 =
                            branchX +
                            Math.Cos(branchAngle2) *
                            branchLength,

                        Y2 =
                            branchY +
                            Math.Sin(branchAngle2) *
                            branchLength,

                        Stroke = brush,
                        StrokeThickness = 0.45,

                        StrokeStartLineCap =
                            PenLineCap.Round,

                        StrokeEndLineCap =
                            PenLineCap.Round
                    };

                canvas.Children.Add(branch1);
                canvas.Children.Add(branch2);
            }

            Ellipse centerDot =
                new Ellipse
                {
                    Width =
                        Math.Max(
                            0.8,
                            size * 0.18),

                    Height =
                        Math.Max(
                            0.8,
                            size * 0.18),

                    Fill =
                        new SolidColorBrush(
                            Color.FromArgb(
                                255,
                                255,
                                255,
                                255))
                };

            Canvas.SetLeft(
                centerDot,
                center -
                centerDot.Width / 2);

            Canvas.SetTop(
                centerDot,
                center -
                centerDot.Height / 2);

            canvas.Children.Add(centerDot);

            return canvas;
        }

        // =========================================================
        // NORMAL BACKGROUND SNOW UPDATE
        // =========================================================

        public void UpdateSnow(
            double deltaTime)
        {
            if (LetterSnowMode)
                return;

            if (!_snowEnabled ||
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

            foreach (Snowflake snowflake
                     in _snowflakes)
            {
                snowflake.Y +=
                    snowflake.Speed *
                    deltaTime;

                snowflake.Phase +=
                    snowflake.SwaySpeed *
                    deltaTime;

                snowflake.X +=
                    Math.Sin(
                        snowflake.Phase) *
                    snowflake.Sway *
                    deltaTime;

                snowflake.Rotation +=
                    snowflake.RotationSpeed *
                    deltaTime;

                snowflake.X +=
                    snowflake.Drift *
                    0.08 *
                    deltaTime;

                if (snowflake.X <
                    -snowflake.Size - 10)
                {
                    snowflake.X =
                        ActualWidth + 10;
                }
                else if (snowflake.X >
                         ActualWidth + 10)
                {
                    snowflake.X =
                        -snowflake.Size;
                }

                if (snowflake.Y >
                    ActualHeight + 15)
                {
                    snowflake.Y =
                        -snowflake.Size;

                    snowflake.X =
                        _random.NextDouble() *
                        ActualWidth;

                    snowflake.Speed =
                        _random.NextDouble() *
                        25.0 + 15.0;

                    snowflake.Drift =
                        _random.NextDouble() *
                        10.0 + 2.0;

                    snowflake.Phase =
                        _random.NextDouble() *
                        Math.PI * 2;

                    snowflake.Rotation =
                        _random.NextDouble() *
                        360.0;
                }

                Canvas.SetLeft(
                    snowflake.Visual,
                    snowflake.X);

                Canvas.SetTop(
                    snowflake.Visual,
                    snowflake.Y);

                snowflake.Visual.RenderTransform =
                    new RotateTransform(
                        snowflake.Rotation,
                        snowflake.Size / 2,
                        snowflake.Size / 2);
            }
        }

        // =========================================================
        // LETTER SNOW
        // =========================================================

        private void StartLetterSnowAnimation()
        {
            if (_letterSnowTimer != null)
                return;

            _letterSnowTimer =
                new DispatcherTimer(
                    DispatcherPriority.Render)
                {
                    Interval =
                        TimeSpan.FromMilliseconds(16)
                };

            _letterSnowTimer.Tick +=
                LetterSnowTimer_Tick;

            _letterSnowTimer.Start();

            CreateInitialLetterSnow();
        }

        private void StopLetterSnowAnimation()
        {
            if (_letterSnowTimer == null)
                return;

            _letterSnowTimer.Stop();

            _letterSnowTimer.Tick -=
                LetterSnowTimer_Tick;

            _letterSnowTimer = null;
        }

        private void CreateInitialLetterSnow()
        {
            Children.Clear();
            _snowflakes.Clear();

            if (ActualWidth <= 0 ||
                ActualHeight <= 0)
            {
                return;
            }

            // A few flakes are already sitting
            // around the top of the FINLAND letters.
            for (int i = 0; i < 16; i++)
            {
                CreateLetterSnowflake(
                    randomStart: true);
            }
        }

        private void CreateLetterSnowflake(
            bool randomStart)
        {
            double size =
                _random.NextDouble() *
                2.8 + 1.6;

            Canvas visual =
                CreateSnowflakeVisual(size);

            // FINLAND title is approximately centered.
            // These zones correspond to the upper
            // portions of the letters.
            double[] emitterZones =
            {
                40, 75, 112, 150, 190,
                230, 270, 310, 350, 390,
                425, 460
            };

            double emitterX =
                emitterZones[
                    _random.Next(
                        emitterZones.Length)];

            Snowflake snowflake =
                new Snowflake
                {
                    Visual = visual,

                    Size = size,

                    X =
                        emitterX +
                        (_random.NextDouble() * 10 - 5),

                    Y =
                        randomStart
                            ? _random.NextDouble() * 20 + 40
                            : 45,

                    Speed =
                        _random.NextDouble() *
                        35.0 + 25.0,

                    Drift =
                        _random.NextDouble() *
                        16.0 - 8.0,

                    Sway =
                        _random.NextDouble() *
                        8.0 + 2.0,

                    SwaySpeed =
                        _random.NextDouble() *
                        1.8 + 0.7,

                    Phase =
                        _random.NextDouble() *
                        Math.PI * 2,

                    Rotation =
                        _random.NextDouble() *
                        360,

                    RotationSpeed =
                        _random.NextDouble() *
                        45 - 22.5,

                    Opacity =
                        _random.NextDouble() *
                        0.4 + 0.55,

                    LetterSnow = true
                };

            visual.Opacity =
                snowflake.Opacity;

            _snowflakes.Add(snowflake);
            Children.Add(visual);

            Canvas.SetLeft(
                visual,
                snowflake.X);

            Canvas.SetTop(
                visual,
                snowflake.Y);
        }

        private void LetterSnowTimer_Tick(
            object? sender,
            EventArgs e)
        {
            if (!_initialized ||
                !LetterSnowMode ||
                ActualWidth <= 0 ||
                ActualHeight <= 0)
            {
                return;
            }

            const double deltaTime =
                0.016;

            for (int i =
                 _snowflakes.Count - 1;
                 i >= 0;
                 i--)
            {
                Snowflake snowflake =
                    _snowflakes[i];

                snowflake.Y +=
                    snowflake.Speed *
                    deltaTime;

                snowflake.Phase +=
                    snowflake.SwaySpeed *
                    deltaTime;

                snowflake.X +=
                    Math.Sin(
                        snowflake.Phase) *
                    snowflake.Sway *
                    deltaTime;

                snowflake.X +=
                    snowflake.Drift *
                    deltaTime;

                snowflake.Rotation +=
                    snowflake.RotationSpeed *
                    deltaTime;

                // Slowly fade as the flake falls.
                if (snowflake.Y > 100)
                {
                    double fade =
                        1.0 -
                        ((snowflake.Y - 100) /
                         65.0);

                    snowflake.Visual.Opacity =
                        Math.Max(
                            0,
                            snowflake.Opacity *
                            fade);
                }

                Canvas.SetLeft(
                    snowflake.Visual,
                    snowflake.X);

                Canvas.SetTop(
                    snowflake.Visual,
                    snowflake.Y);

                snowflake.Visual.RenderTransform =
                    new RotateTransform(
                        snowflake.Rotation,
                        snowflake.Size / 2,
                        snowflake.Size / 2);

                // Remove once they have fallen
                // below the title.
                if (snowflake.Y >
                    ActualHeight + 20)
                {
                    Children.Remove(
                        snowflake.Visual);

                    _snowflakes.RemoveAt(i);
                }
            }

            // Continuously create new flakes.
            if (_random.NextDouble() < 0.20)
            {
                CreateLetterSnowflake(false);
            }
        }

        // =========================================================
        // START
        // =========================================================

        public void StartSnow()
        {
            _snowEnabled = true;

            Visibility =
                Visibility.Visible;

            if (!_initialized)
                return;

            if (LetterSnowMode)
            {
                StartLetterSnowAnimation();
                return;
            }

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
            _snowEnabled = false;

            if (LetterSnowMode)
            {
                StopLetterSnowAnimation();
            }

            Visibility =
                Visibility.Collapsed;
        }

        // =========================================================
        // RESIZE
        // =========================================================

        public void UpdateSize()
        {
            if (!_initialized ||
                !_snowEnabled ||
                ActualWidth <= 0 ||
                ActualHeight <= 0)
            {
                return;
            }

            foreach (Snowflake snowflake
                     in _snowflakes)
            {
                if (snowflake.X >
                    ActualWidth + 20)
                {
                    snowflake.X =
                        _random.NextDouble() *
                        ActualWidth;
                }

                if (snowflake.Y >
                    ActualHeight + 20)
                {
                    snowflake.Y =
                        _random.NextDouble() *
                        ActualHeight;
                }
            }
        }

        // =========================================================
        // ENABLE / DISABLE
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