using INetz.Games.Mobile.Games.Sha.Models;
using INetz.Games.Sha.Board;

namespace INetz.Games.Mobile.Games.Sha.Controls;

public sealed class ShaBoardView : GraphicsView
{
    public static readonly BindableProperty BoardStateProperty = BindableProperty.Create(
        nameof(BoardState),
        typeof(ShaBoardState),
        typeof(ShaBoardView),
        defaultValue: null,
        propertyChanged: OnBoardStateChanged);

    public static readonly BindableProperty ShowCoordinatesProperty = BindableProperty.Create(
        nameof(ShowCoordinates),
        typeof(bool),
        typeof(ShaBoardView),
        defaultValue: false,
        propertyChanged: OnShowCoordinatesChanged);

    private readonly ShaBoardDrawable _boardDrawable = new();
    private double _lastWidth = -1;
    private double _lastHeight = -1;

    public ShaBoardView()
    {
        Drawable = _boardDrawable;
        BackgroundColor = ShaBoardTheme.Default.CanvasBackground;
    }

    public ShaBoardState? BoardState
    {
        get => (ShaBoardState?)GetValue(BoardStateProperty);
        set => SetValue(BoardStateProperty, value);
    }

    public bool ShowCoordinates
    {
        get => (bool)GetValue(ShowCoordinatesProperty);
        set => SetValue(ShowCoordinatesProperty, value);
    }

    public ShaBoardTheme Theme
    {
        get => _boardDrawable.Theme;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _boardDrawable.Theme = value;
            BackgroundColor = value.CanvasBackground;
            Invalidate();
        }
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width != _lastWidth || height != _lastHeight)
        {
            _lastWidth = width;
            _lastHeight = height;
            Invalidate();
        }
    }

    private static void OnBoardStateChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        var boardView = (ShaBoardView)bindable;
        boardView._boardDrawable.BoardState = (ShaBoardState?)newValue;
        boardView.Invalidate();
    }

    private static void OnShowCoordinatesChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        var boardView = (ShaBoardView)bindable;
        boardView._boardDrawable.ShowCoordinates = (bool)newValue!;
        boardView.Invalidate();
    }
}
