using System;
using System.Collections.Generic;

namespace Snake.Models
{
    // Вся логика игры без привязки к интерфейсу: окно только рисует состояние
    // и вызывает Step() по таймеру.
    public class SnakeGame
    {
        public const int StartLength = 3;
        private const int BaseIntervalMs = 200;   // начальный интервал между ходами
        private const int StepMs = 6;             // на сколько быстрее с каждым сегментом
        private const int MinIntervalMs = 60;     // быстрее играть невозможно
        private const int ObstaclePercent = 6;    // доля клеток под препятствия

        private static readonly (int dx, int dy)[] Offsets = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        private readonly Random random = new Random();
        private readonly List<Cell> snake = new List<Cell>();          // snake[0] — голова
        private readonly HashSet<Cell> obstacles = new HashSet<Cell>();
        private readonly List<Direction> inputQueue = new List<Direction>();
        private Direction direction = Direction.Right;

        public int Columns { get; }
        public int Rows { get; }
        public GameMode Mode { get; }

        public IReadOnlyList<Cell> Snake => snake;
        public IReadOnlyCollection<Cell> Obstacles => obstacles;
        public Cell Food { get; private set; }

        public bool IsGameOver { get; private set; }
        public bool IsWin { get; private set; }

        // Счёт — длина змейки.
        public int Score => snake.Count;

        // Скорость растёт с длиной: интервал уменьшается, но не ниже минимума.
        public int TickIntervalMs =>
            Math.Max(MinIntervalMs, BaseIntervalMs - (Score - StartLength) * StepMs);

        // Событие после каждого хода (окно перерисовывает поле).
        public event EventHandler? Updated;
        // Событие окончания игры (проигрыш или победа — см. IsWin).
        public event EventHandler? GameOver;

        public SnakeGame(int columns, int rows, GameMode mode)
        {
            if (columns < 10 || rows < 10)
                throw new ArgumentException("Поле не может быть меньше 10x10.");

            Columns = columns;
            Rows = rows;
            Mode = mode;

            // Змейка стартует в центре, движется вправо.
            int cx = Columns / 2;
            int cy = Rows / 2;
            for (int i = 0; i < StartLength; i++)
                snake.Add(new Cell(cx - i, cy));

            if (Mode == GameMode.Advanced)
                GenerateObstacles();

            PlaceFood();
        }

        // Смена направления. Запоминаем до двух нажатий в очереди, чтобы быстрые
        // повороты не терялись, а разворот на 180° (в себя) игнорируем.
        public void ChangeDirection(Direction newDirection)
        {
            if (IsGameOver) return;

            Direction last = inputQueue.Count > 0 ? inputQueue[inputQueue.Count - 1] : direction;
            if (newDirection == last || newDirection == Opposite(last)) return;

            if (inputQueue.Count < 2)
                inputQueue.Add(newDirection);
        }

        // Один ход змейки.
        public void Step()
        {
            if (IsGameOver) return;

            if (inputQueue.Count > 0)
            {
                direction = inputQueue[0];
                inputQueue.RemoveAt(0);
            }

            Cell head = snake[0];
            Cell next = direction switch
            {
                Direction.Up => new Cell(head.X, head.Y - 1),
                Direction.Down => new Cell(head.X, head.Y + 1),
                Direction.Left => new Cell(head.X - 1, head.Y),
                _ => new Cell(head.X + 1, head.Y)
            };

            // Граница поля и препятствия.
            if (!InBounds(next) || obstacles.Contains(next))
            {
                Finish(false);
                return;
            }

            bool eats = next == Food;

            // Столкновение с собой. Если змейка не растёт, хвост на этом ходу
            // освободит клетку, поэтому последний сегмент не считается.
            int bodyLength = eats ? snake.Count : snake.Count - 1;
            for (int i = 0; i < bodyLength; i++)
            {
                if (snake[i] == next)
                {
                    Finish(false);
                    return;
                }
            }

            snake.Insert(0, next);
            if (!eats)
            {
                snake.RemoveAt(snake.Count - 1);
            }
            else if (!PlaceFood())
            {
                // Свободных клеток для еды нет — поле заполнено, победа.
                Updated?.Invoke(this, EventArgs.Empty);
                Finish(true);
                return;
            }

            Updated?.Invoke(this, EventArgs.Empty);
        }

        private void Finish(bool win)
        {
            IsGameOver = true;
            IsWin = win;
            GameOver?.Invoke(this, EventArgs.Empty);
        }

        private bool InBounds(Cell c) => c.X >= 0 && c.X < Columns && c.Y >= 0 && c.Y < Rows;

        private static Direction Opposite(Direction d) => d switch
        {
            Direction.Up => Direction.Down,
            Direction.Down => Direction.Up,
            Direction.Left => Direction.Right,
            _ => Direction.Left
        };

        // Еда ставится в случайную свободную клетку. false — свободных клеток нет.
        private bool PlaceFood()
        {
            var free = new List<Cell>();
            var occupied = new HashSet<Cell>(snake);
            for (int x = 0; x < Columns; x++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    var c = new Cell(x, y);
                    if (!occupied.Contains(c) && !obstacles.Contains(c))
                        free.Add(c);
                }
            }

            if (free.Count == 0) return false;

            Food = free[random.Next(free.Count)];
            return true;
        }

        // Случайные препятствия. Вокруг старта оставляем свободную зону, а затем
        // проверяем, что до всех свободных клеток можно добраться (иначе еда
        // могла бы оказаться в замкнутом «кармане»), и при неудаче пробуем снова.
        private void GenerateObstacles()
        {
            int target = Columns * Rows * ObstaclePercent / 100;
            int startX = Columns / 2;
            int startY = Rows / 2;

            for (int attempt = 0; attempt < 50; attempt++)
            {
                obstacles.Clear();
                while (obstacles.Count < target)
                {
                    var c = new Cell(random.Next(Columns), random.Next(Rows));
                    bool inSafeZone = Math.Abs(c.X - startX) <= 5 && Math.Abs(c.Y - startY) <= 2;
                    if (!inSafeZone)
                        obstacles.Add(c);
                }

                if (IsFieldConnected(snake[0]))
                    return;
            }

            obstacles.Clear();   // запасной вариант: не получилось — без препятствий
        }

        // Обход в ширину: достижимы ли все клетки без препятствий из стартовой.
        private bool IsFieldConnected(Cell start)
        {
            var visited = new HashSet<Cell> { start };
            var queue = new Queue<Cell>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                Cell current = queue.Dequeue();
                foreach (var (dx, dy) in Offsets)
                {
                    var next = new Cell(current.X + dx, current.Y + dy);
                    if (!InBounds(next) || obstacles.Contains(next) || visited.Contains(next))
                        continue;
                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }

            return visited.Count == Columns * Rows - obstacles.Count;
        }
    }
}
