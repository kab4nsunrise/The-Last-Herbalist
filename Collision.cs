namespace TheLastHerbalist;

// Прямоугольник с float-координатами для проверки столкновений
public readonly struct Box
{
    public readonly float L, T, R, B; // левая, верхняя, правая, нижняя границы

    public Box(float left, float top, float right, float bottom)
    {
        L = left; T = top; R = right; B = bottom;
    }

    public bool Overlaps(Box o) => L < o.R && R > o.L && T < o.B && B > o.T;
}
