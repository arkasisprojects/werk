namespace Werk.UI.Maui.Samples.Infrastructure;

public readonly partial record struct ScreenRect(int X, int Y, int Width, int Height)
{
    public int CenterX => X + (Width / 2);
    public int CenterY => Y + (Height / 2);
}
