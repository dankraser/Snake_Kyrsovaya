using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Snake.Models;
using Snake.Rendering;
using Snake.Services;

namespace Snake
{
    public partial class MainWindow : Window
    {
        // Ограничения на размер поля в пикселях (чтобы окно помещалось на экран).
        private const double MaxFieldWidthPx = 760;
        private const double MaxFieldHeightPx = 560;
        private const double MaxCellSize = 32;
        private const double MinCellSize = 12;

        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly RecordManager records = new RecordManager();
        private FieldRenderer renderer = null!;

        private SnakeGame? game;
        private bool paused;

        public MainWindow()
        {
            InitializeComponent();

            renderer = new FieldRenderer(gameCanvas);
            timer.Tick += Timer_Tick;

            // Подписываемся после InitializeComponent, чтобы обработчики не сработали
            // раньше, чем создадутся все элементы окна.
            cmbMode.SelectionChanged += CmbMode_SelectionChanged;
            sldWidth.ValueChanged += FieldSize_Changed;
            sldHeight.ValueChanged += FieldSize_Changed;

            ApplyFieldSize();
            ShowRecord();
        }

        private GameMode SelectedMode =>
            cmbMode.SelectedIndex == 1 ? GameMode.Advanced : GameMode.Classic;

        private int FieldColumns => (int)sldWidth.Value;
        private int FieldRows => (int)sldHeight.Value;

        // ---------- размер поля ----------

        // Размер клетки подбирается так, чтобы поле влезало в окно.
        private static double CalcCellSize(int columns, int rows)
        {
            double size = Math.Floor(Math.Min(MaxFieldWidthPx / columns, MaxFieldHeightPx / rows));
            return Math.Max(MinCellSize, Math.Min(MaxCellSize, size));
        }

        private void FieldSize_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            ApplyFieldSize();
        }

        // Показывает выбранный размер: подписи, пустое поле нужных размеров.
        private void ApplyFieldSize()
        {
            txtWidthLabel.Text = "Ширина поля: " + FieldColumns;
            txtHeightLabel.Text = "Высота поля: " + FieldRows;

            renderer.Resize(FieldColumns, FieldRows, CalcCellSize(FieldColumns, FieldRows));

            if (IsLoaded)
                Dispatcher.BeginInvoke(new Action(CenterOnScreen), DispatcherPriority.Background);
        }

        // Окно подстраивается под поле — возвращаем его в центр экрана.
        private void CenterOnScreen()
        {
            Rect area = SystemParameters.WorkArea;
            Left = area.Left + (area.Width - ActualWidth) / 2;
            Top = area.Top + (area.Height - ActualHeight) / 2;
        }

        // ---------- рекорды ----------

        private void ShowRecord()
        {
            txtRecord.Text = "Рекорд: " + records.GetRecord(SelectedMode);
        }

        private void CmbMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ShowRecord();
        }

        // ---------- запуск игры ----------

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            StartGame();
        }

        private void StartGame()
        {
            timer.Stop();
            paused = false;

            game = new SnakeGame(FieldColumns, FieldRows, SelectedMode);
            game.Updated += Game_Updated;
            game.GameOver += Game_GameOver;

            ApplyFieldSize();

            SetSettingsEnabled(false);
            txtOverlay.Visibility = Visibility.Collapsed;
            ShowRecord();

            renderer.Draw(game);
            UpdateInfo();

            timer.Interval = TimeSpan.FromMilliseconds(game.TickIntervalMs);
            timer.Start();

            Focus();   // чтобы стрелки сразу работали
        }

        private void SetSettingsEnabled(bool enabled)
        {
            cmbMode.IsEnabled = enabled;
            sldWidth.IsEnabled = enabled;
            sldHeight.IsEnabled = enabled;
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            game?.Step();
        }

        // ---------- события игры ----------

        private void Game_Updated(object? sender, EventArgs e)
        {
            if (game == null) return;

            renderer.Draw(game);
            UpdateInfo();

            // Скорость растёт с длиной — подстраиваем таймер.
            timer.Interval = TimeSpan.FromMilliseconds(game.TickIntervalMs);
        }

        private void Game_GameOver(object? sender, EventArgs e)
        {
            timer.Stop();
            if (game == null) return;

            bool newRecord = records.TryUpdate(game.Mode, game.Score);
            ShowRecord();

            string title = game.IsWin ? "Победа!" : "Игра окончена";
            string text = title + "\nДлина: " + game.Score;
            if (newRecord) text += "\nНовый рекорд!";

            txtOverlay.Text = text;
            txtOverlay.Visibility = Visibility.Visible;

            SetSettingsEnabled(true);
        }

        private void UpdateInfo()
        {
            if (game == null) return;

            txtScore.Text = "Длина: " + game.Score;
            txtSpeed.Text = $"Скорость: {1000.0 / game.TickIntervalMs:0.0}";
        }

        // ---------- управление ----------

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (game == null || game.IsGameOver) return;

            if (e.Key == Key.Space)
            {
                TogglePause();
                e.Handled = true;
                return;
            }

            if (paused) return;

            Direction? direction = e.Key switch
            {
                Key.Up => Direction.Up,
                Key.Down => Direction.Down,
                Key.Left => Direction.Left,
                Key.Right => Direction.Right,
                _ => null
            };

            if (direction.HasValue)
            {
                game.ChangeDirection(direction.Value);
                e.Handled = true;
            }
        }

        private void TogglePause()
        {
            paused = !paused;
            if (paused)
            {
                timer.Stop();
                txtOverlay.Text = "Пауза";
                txtOverlay.Visibility = Visibility.Visible;
            }
            else
            {
                txtOverlay.Visibility = Visibility.Collapsed;
                timer.Start();
            }
        }
    }
}
