using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Snake.Models;

namespace Snake.Rendering
{
    // Отвечает только за внешний вид: рисует поле, змейку, яблоки и камни
    // векторной графикой. Логики игры здесь нет.
    public class FieldRenderer
    {
        // ---------- палитра ----------
        private static readonly Color HeadColor = Color.FromRgb(150, 245, 120);
        private static readonly Color TailColor = Color.FromRgb(16, 110, 96);
        private const int RampSize = 32;

        // Градиент тела змейки: от головы (светлее) к хвосту (темнее, бирюзовее).
        private static readonly Brush[] BodyRamp = CreateBodyRamp();

        private static readonly Brush HeadBrush = Freeze(new RadialGradientBrush(
            Color.FromRgb(200, 255, 170), Color.FromRgb(80, 205, 95))
        { GradientOrigin = new Point(0.35, 0.3) });

        private static readonly Brush ScaleDotBrush = Freeze(new SolidColorBrush(Color.FromArgb(55, 0, 40, 30)));
        private static readonly Brush TongueBrush = Freeze(new SolidColorBrush(Color.FromRgb(235, 55, 75)));

        // Три сорта яблок: красное, зелёное, золотое.
        private static readonly Brush[] AppleBrushes =
        {
            CreateAppleBrush(Color.FromRgb(255, 150, 140), Color.FromRgb(229, 57, 53), Color.FromRgb(130, 20, 25)),
            CreateAppleBrush(Color.FromRgb(235, 255, 160), Color.FromRgb(124, 179, 66), Color.FromRgb(40, 100, 30)),
            CreateAppleBrush(Color.FromRgb(255, 245, 160), Color.FromRgb(255, 179, 0), Color.FromRgb(200, 90, 10)),
        };

        private static readonly Brush StemBrush = Freeze(new SolidColorBrush(Color.FromRgb(110, 70, 40)));
        private static readonly Brush LeafBrush = Freeze(new SolidColorBrush(Color.FromRgb(90, 175, 60)));
        private static readonly Brush ShineBrush = Freeze(new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)));

        private static readonly Brush StoneBrush = Freeze(new LinearGradientBrush(
            Color.FromRgb(170, 176, 190), Color.FromRgb(70, 76, 92), 45));
        private static readonly Brush StoneStrokeBrush = Freeze(new SolidColorBrush(Color.FromRgb(40, 44, 58)));

        // ---------- состояние ----------
        private readonly Canvas canvas;
        private int frame;   // счётчик кадров для анимации (язык, «пульс» яблока)

        public double CellSize { get; private set; } = 20;

        public FieldRenderer(Canvas canvas)
        {
            this.canvas = canvas;
        }

        // Задаёт размер поля и рисует пустой фон-«шахматку».
        public void Resize(int columns, int rows, double cellSize)
        {
            CellSize = cellSize;
            canvas.Width = columns * cellSize;
            canvas.Height = rows * cellSize;
            canvas.Background = CreateBackground(cellSize);
            canvas.Children.Clear();
        }

        public void Draw(SnakeGame game)
        {
            frame++;
            canvas.Children.Clear();

            foreach (Cell obstacle in game.Obstacles)
                DrawStone(obstacle);

            DrawApple(game.Food);
            DrawSnake(game);
        }

        // ---------- камни ----------

        private void DrawStone(Cell cell)
        {
            double cs = CellSize;
            Point c = Center(cell);
            double size = cs * 0.92;

            var stone = new Rectangle
            {
                Width = size,
                Height = size,
                RadiusX = cs * 0.28,
                RadiusY = cs * 0.28,
                Fill = StoneBrush,
                Stroke = StoneStrokeBrush,
                StrokeThickness = Math.Max(1, cs * 0.05)
            };
            Canvas.SetLeft(stone, c.X - size / 2);
            Canvas.SetTop(stone, c.Y - size / 2);
            canvas.Children.Add(stone);

            // блик
            AddEllipse(c.X - cs * 0.16, c.Y - cs * 0.22, cs * 0.28, cs * 0.14, ShineBrush);
        }

        // ---------- яблоко ----------

        private void DrawApple(Cell cell)
        {
            double cs = CellSize;
            Point c = Center(cell);

            // лёгкая «пульсация»
            double r = cs * 0.36 * (1 + 0.06 * Math.Sin(frame * 0.7));
            Brush body = AppleBrushes[Math.Abs(cell.X * 7 + cell.Y * 3) % AppleBrushes.Length];

            // стебелёк
            AddLine(c.X, c.Y - r * 0.7, c.X + r * 0.15, c.Y - r * 1.3,
                    StemBrush, Math.Max(1.5, cs * 0.07));

            // листик
            double leafW = r * 0.8, leafH = r * 0.42;
            var leaf = new Ellipse
            {
                Width = leafW,
                Height = leafH,
                Fill = LeafBrush,
                RenderTransform = new RotateTransform(-30, leafW / 2, leafH / 2)
            };
            Canvas.SetLeft(leaf, c.X + r * 0.1);
            Canvas.SetTop(leaf, c.Y - r * 1.35);
            canvas.Children.Add(leaf);

            // само яблоко (две «доли» сверху дают характерную форму)
            AddEllipse(c.X, c.Y + r * 0.08, r * 2, r * 1.85, body);
            AddEllipse(c.X - r * 0.45, c.Y - r * 0.55, r * 0.35, r * 0.22, ShineBrush);
        }

        // ---------- змейка ----------

        private void DrawSnake(SnakeGame game)
        {
            var snake = game.Snake;
            int n = snake.Count;
            double cs = CellSize;

            // Тело рисуем от хвоста к голове: каждый сегмент — толстая линия со
            // скруглёнными концами. Ближе к хвосту змейка тоньше и темнее.
            for (int i = n - 1; i >= 1; i--)
            {
                double t = (double)i / (n - 1);
                Brush brush = BodyRamp[(int)(t * (RampSize - 1))];
                double thickness = cs * (0.86 - 0.34 * t);

                Point a = Center(snake[i]);
                Point b = Center(snake[i - 1]);
                AddLine(a.X, a.Y, b.X, b.Y, brush, thickness);
            }

            // «Чешуя» — тёмные пятнышки через сегмент.
            for (int i = 2; i < n; i += 2)
            {
                double t = (double)i / (n - 1);
                double d = cs * (0.22 - 0.09 * t);
                Point c = Center(snake[i]);
                AddEllipse(c.X, c.Y, d, d, ScaleDotBrush);
            }

            DrawHead(snake[0], snake[1]);
        }

        private void DrawHead(Cell head, Cell neck)
        {
            double cs = CellSize;
            Point h = Center(head);

            // f — вектор «вперёд», p — перпендикуляр (для глаз).
            double fx = head.X - neck.X;
            double fy = head.Y - neck.Y;
            double px = -fy;
            double py = fx;

            // Язычок мелькает каждые два кадра. Рисуем до головы, чтобы корень был под ней.
            if (frame % 4 < 2)
            {
                double thick = Math.Max(1.2, cs * 0.06);
                double ex = h.X + fx * cs * 0.78;
                double ey = h.Y + fy * cs * 0.78;
                AddLine(h.X + fx * cs * 0.40, h.Y + fy * cs * 0.40, ex, ey, TongueBrush, thick);
                AddLine(ex, ey, ex + fx * cs * 0.12 + px * cs * 0.10, ey + fy * cs * 0.12 + py * cs * 0.10,
                        TongueBrush, thick);
                AddLine(ex, ey, ex + fx * cs * 0.12 - px * cs * 0.10, ey + fy * cs * 0.12 - py * cs * 0.10,
                        TongueBrush, thick);
            }

            // Голова — овал, вытянутый по направлению движения.
            bool horizontal = fx != 0;
            AddEllipse(h.X, h.Y, horizontal ? cs * 1.0 : cs * 0.88, horizontal ? cs * 0.88 : cs * 1.0, HeadBrush);

            // Глаза: белок + зрачок, смещённый вперёд.
            for (int side = -1; side <= 1; side += 2)
            {
                double ex = h.X + fx * cs * 0.10 + px * side * cs * 0.20;
                double ey = h.Y + fy * cs * 0.10 + py * side * cs * 0.20;
                AddEllipse(ex, ey, cs * 0.28, cs * 0.28, Brushes.White);
                AddEllipse(ex + fx * cs * 0.05, ey + fy * cs * 0.05, cs * 0.14, cs * 0.14, Brushes.Black);
            }
        }

        // ---------- вспомогательное ----------

        private Point Center(Cell cell)
        {
            return new Point((cell.X + 0.5) * CellSize, (cell.Y + 0.5) * CellSize);
        }

        private void AddEllipse(double cx, double cy, double w, double h, Brush fill)
        {
            var ellipse = new Ellipse { Width = w, Height = h, Fill = fill };
            Canvas.SetLeft(ellipse, cx - w / 2);
            Canvas.SetTop(ellipse, cy - h / 2);
            canvas.Children.Add(ellipse);
        }

        private void AddLine(double x1, double y1, double x2, double y2, Brush stroke, double thickness)
        {
            canvas.Children.Add(new Line
            {
                X1 = x1,
                Y1 = y1,
                X2 = x2,
                Y2 = y2,
                Stroke = stroke,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }

        // Фон: две клетки в шахматном порядке, размножается плиткой.
        private static Brush CreateBackground(double cellSize)
        {
            var dark = new SolidColorBrush(Color.FromRgb(26, 42, 35));
            var light = new SolidColorBrush(Color.FromRgb(32, 52, 43));

            var group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing(dark, null, new RectangleGeometry(new Rect(0, 0, 2, 2))));
            group.Children.Add(new GeometryDrawing(light, null, new RectangleGeometry(new Rect(0, 0, 1, 1))));
            group.Children.Add(new GeometryDrawing(light, null, new RectangleGeometry(new Rect(1, 1, 1, 1))));

            var brush = new DrawingBrush(group)
            {
                TileMode = TileMode.Tile,
                Stretch = Stretch.Fill,
                ViewboxUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, 2, 2),
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0, 0, 2 * cellSize, 2 * cellSize)
            };
            brush.Freeze();
            return brush;
        }

        private static Brush[] CreateBodyRamp()
        {
            var ramp = new Brush[RampSize];
            for (int i = 0; i < RampSize; i++)
            {
                double t = i / (double)(RampSize - 1);
                var color = Color.FromRgb(
                    (byte)(HeadColor.R + (TailColor.R - HeadColor.R) * t),
                    (byte)(HeadColor.G + (TailColor.G - HeadColor.G) * t),
                    (byte)(HeadColor.B + (TailColor.B - HeadColor.B) * t));
                ramp[i] = Freeze(new SolidColorBrush(color));
            }
            return ramp;
        }

        private static Brush CreateAppleBrush(Color light, Color mid, Color dark)
        {
            var brush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.35, 0.3),
                Center = new Point(0.5, 0.5),
                RadiusX = 0.75,
                RadiusY = 0.75
            };
            brush.GradientStops.Add(new GradientStop(light, 0.0));
            brush.GradientStops.Add(new GradientStop(mid, 0.5));
            brush.GradientStops.Add(new GradientStop(dark, 1.0));
            return Freeze(brush);
        }

        private static Brush Freeze(Brush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
