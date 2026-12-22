using INetz.Games.Mobile.Games.Sha.Models;
using INetz.Games.Sha.Board;
using Microsoft.Maui.Graphics;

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

    public static readonly BindableProperty SelectedPositionProperty = BindableProperty.Create(
        nameof(SelectedPosition),
        typeof(ShaPosition?),
        typeof(ShaBoardView),
        defaultValue: null,
        propertyChanged: OnSelectedPositionChanged);

    public static readonly BindableProperty LegalDestinationPositionsProperty = BindableProperty.Create(
        nameof(LegalDestinationPositions),
        typeof(IReadOnlyList<ShaPosition>),
        typeof(ShaBoardView),
        defaultValue: Array.Empty<ShaPosition>(),
        propertyChanged: OnLegalDestinationPositionsChanged);

    private const float TapMovementThreshold = 10f;
    private readonly ShaBoardDrawable _boardDrawable = new();
    private double _lastWidth = -1;
    private double _lastHeight = -1;
    private PointF _interactionStart;
    private bool _interactionActive;
    private bool _interactionExceededTapThreshold;

    public ShaBoardView()
    {
        Drawable = _boardDrawable;
        BackgroundColor = ShaBoardTheme.Default.CanvasBackground;
        StartInteraction += OnStartInteraction;
        DragInteraction += OnDragInteraction;
        EndInteraction += OnEndInteraction;
    }

    public event EventHandler<ShaBoardPositionSelectedEventArgs>? PositionSelected;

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

    public ShaPosition? SelectedPosition
    {
        get => (ShaPosition?)GetValue(SelectedPositionProperty);
        set => SetValue(SelectedPositionProperty, value);
    }

    public IReadOnlyList<ShaPosition> LegalDestinationPositions
    {
        get => (IReadOnlyList<ShaPosition>?)GetValue(LegalDestinationPositionsProperty)
            ?? Array.Empty<ShaPosition>();
        set => SetValue(LegalDestinationPositionsProperty, value);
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
            _interactionActive = false;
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

    private static void OnSelectedPositionChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        var boardView = (ShaBoardView)bindable;
        boardView._boardDrawable.SelectedPosition = (ShaPosition?)newValue;
        boardView.Invalidate();
    }

    private static void OnLegalDestinationPositionsChanged(
        BindableObject bindable,
        object? oldValue,
        object? newValue)
    {
        var boardView = (ShaBoardView)bindable;
        boardView._boardDrawable.LegalDestinationPositions =
            (IReadOnlyList<ShaPosition>?)newValue ?? Array.Empty<ShaPosition>();
        boardView.Invalidate();
    }

    private void OnStartInteraction(object? sender, TouchEventArgs e)
    {
        var touches = e.Touches.ToArray();
        _interactionActive = touches.Length == 1;
        _interactionExceededTapThreshold = false;
        if (_interactionActive)
        {
            _interactionStart = touches[0];
        }
    }

    private void OnDragInteraction(object? sender, TouchEventArgs e)
    {
        if (!_interactionActive)
        {
            return;
        }

        var touches = e.Touches.ToArray();
        if (touches.Length != 1)
        {
            _interactionExceededTapThreshold = true;
            return;
        }

        var point = touches[0];
        var deltaX = point.X - _interactionStart.X;
        var deltaY = point.Y - _interactionStart.Y;
        if (deltaX * deltaX + deltaY * deltaY > TapMovementThreshold * TapMovementThreshold)
        {
            _interactionExceededTapThreshold = true;
        }
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        var touches = e.Touches.ToArray();
        var isTap = _interactionActive
            && !_interactionExceededTapThreshold
            && touches.Length == 1;
        _interactionActive = false;
        if (!isTap
            || !ShaBoardGeometry.TryCreateBoard(
                new RectF(0, 0, (float)Width, (float)Height),
                out var geometry))
        {
            return;
        }

        if (!geometry.TryGetPosition(touches[0], out var position)
            || !ShaBoardDefinition.IsPlayable(position))
        {
            return;
        }

        PositionSelected?.Invoke(this, new ShaBoardPositionSelectedEventArgs(position));
    }
}
