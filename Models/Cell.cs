namespace Snake.Models
{
    // Клетка игрового поля. record struct даёт сравнение по значению (==, Equals,
    // GetHashCode), поэтому клетки можно хранить в HashSet и сравнивать напрямую.
    public readonly record struct Cell(int X, int Y);
}
