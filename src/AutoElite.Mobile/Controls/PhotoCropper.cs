using AutoElite.Mobile.Session;

namespace AutoElite.Mobile.Controls;

/// <summary>
/// A picture behind a round frame, which the user drags and zooms until the frame shows what the photo should: with a
/// finger and two fingers on a phone, with the mouse and its wheel on a computer, and with a slider everywhere. Outside
/// the frame the picture is dimmed.
/// </summary>
public sealed class PhotoCropper : ContentView
{
    /// <summary>Identifies the <see cref="Picture"/> property.</summary>
    public static readonly BindableProperty PictureProperty = BindableProperty.Create(
        nameof(Picture), typeof(PhotoPicture), typeof(PhotoCropper), propertyChanged: (bindable, _, _) => ((PhotoCropper)bindable).Show());

    /// <summary>Identifies the <see cref="ZoomLevel"/> property.</summary>
    public static readonly BindableProperty ZoomLevelProperty = BindableProperty.Create(
        nameof(ZoomLevel),
        typeof(double),
        typeof(PhotoCropper),
        0d,
        BindingMode.TwoWay,
        coerceValue: (_, value) => Math.Clamp((double)value, 0, 1),
        propertyChanged: (bindable, _, value) => ((PhotoCropper)bindable).ZoomToLevel((double)value));

    /// <summary>Identifies the <see cref="CanZoom"/> property.</summary>
    public static readonly BindableProperty CanZoomProperty = BindableProperty.Create(
        nameof(CanZoom), typeof(bool), typeof(PhotoCropper), false, BindingMode.OneWayToSource);

    /// <summary>Identifies the <see cref="Square"/> property.</summary>
    public static readonly BindableProperty SquareProperty = BindableProperty.Create(
        nameof(Square), typeof(Rect), typeof(PhotoCropper), Rect.Zero, BindingMode.OneWayToSource);

    // The frame keeps this much of the picture around it in view, and grows no larger than the most.
    private const double Inset = 24;
    private const double LargestSide = 480;

#if WINDOWS
    // A step of the mouse wheel zooms by an eighth of the way between the least and the most zoom.
    private const double WheelStep = 0.125;
#endif

    private readonly AbsoluteLayout _stage = new() { IsClippedToBounds = true };
    private readonly Image _image = new() { Aspect = Aspect.Fill, InputTransparent = true };
    private readonly GraphicsView _mask = new() { InputTransparent = true };
    private readonly FrameMask _drawing = new();
#if WINDOWS
    private readonly List<Microsoft.UI.Xaml.UIElement> _wheelViews = [];
#endif
    private CropFrame? _frame;
    private double _panX;
    private double _panY;
    private Point? _pointer;
    private bool _zooming;

    /// <summary>Initializes a new instance of the <see cref="PhotoCropper"/> class.</summary>
    public PhotoCropper()
    {
        _mask.Drawable = _drawing;
        AbsoluteLayout.SetLayoutBounds(_mask, new Rect(0, 0, 1, 1));
        AbsoluteLayout.SetLayoutFlags(_mask, Microsoft.Maui.Layouts.AbsoluteLayoutFlags.All);
        _stage.Children.Add(_image);
        _stage.Children.Add(_mask);
        _stage.SizeChanged += (_, _) => Fit();
        Content = _stage;

        // A drag with the mouse on a computer; a drag and a pinch with fingers on a phone.
        if (DeviceInfo.Platform == DevicePlatform.WinUI)
        {
            var pointer = new PointerGestureRecognizer();
            pointer.PointerPressed += (_, args) => _pointer = args.GetPosition(_stage);
            pointer.PointerMoved += (_, args) => Drag(args.GetPosition(_stage));
            pointer.PointerReleased += (_, _) => _pointer = null;
            pointer.PointerExited += (_, _) => _pointer = null;
            _stage.GestureRecognizers.Add(pointer);
        }
        else
        {
            var pan = new PanGestureRecognizer();
            pan.PanUpdated += (_, args) => Pan(args);
            var pinch = new PinchGestureRecognizer();
            pinch.PinchUpdated += (_, args) => Pinch(args);
            _stage.GestureRecognizers.Add(pan);
            _stage.GestureRecognizers.Add(pinch);
        }
    }

    /// <summary>Gets or sets the picture to cut the photo from, or <see langword="null"/> while it is read.</summary>
    public PhotoPicture? Picture
    {
        get => (PhotoPicture?)GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    /// <summary>Gets or sets how far the picture is zoomed: 0 when it just covers the frame, 1 at the most zoom.</summary>
    public double ZoomLevel
    {
        get => (double)GetValue(ZoomLevelProperty);
        set => SetValue(ZoomLevelProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the picture is large enough to zoom; set by the cropper.</summary>
    public bool CanZoom
    {
        get => (bool)GetValue(CanZoomProperty);
        set => SetValue(CanZoomProperty, value);
    }

    /// <summary>Gets or sets the square of the picture, in its pixels, that the frame shows; set by the cropper.</summary>
    public Rect Square
    {
        get => (Rect)GetValue(SquareProperty);
        set => SetValue(SquareProperty, value);
    }

    /// <inheritdoc />
    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
#if WINDOWS
        if (Handler?.PlatformView is Microsoft.UI.Xaml.UIElement view && !_wheelViews.Contains(view))
        {
            _wheelViews.Add(view);
            view.PointerWheelChanged += (_, args) =>
            {
                var delta = args.GetCurrentPoint(view).Properties.MouseWheelDelta;
                ZoomLevel += Math.Sign(delta) * WheelStep;
                args.Handled = true;
            };
        }
#endif
    }

    private void Show()
    {
        _frame = Picture is { } picture ? new CropFrame(picture.Width, picture.Height) : null;
        _image.Source = Picture is { } shown ? ImageSource.FromStream(() => new MemoryStream(shown.Preview)) : null;
        CanZoom = _frame is { MaximumZoom: > 1 };
        _zooming = true;
        ZoomLevel = 0;
        _zooming = false;
        Fit();
    }

    // The frame is as large as the room allows, up to the most; the picture keeps what the frame shows.
    private void Fit()
    {
        var side = Math.Min(LargestSide, Math.Min(_stage.Width, _stage.Height) - (2 * Inset));
        if (side <= 0)
            return;

        _frame?.Resize(side);
        _drawing.Side = _frame is null ? 0 : side;
        Place(resized: true);
        _mask.Invalidate();
    }

    private void ZoomToLevel(double level)
    {
        if (_zooming || _frame is null)
            return;

        _frame.ZoomTo(1 + (level * (_frame.MaximumZoom - 1)));
        Place(resized: true);
    }

    private void Drag(Point? position)
    {
        if (_pointer is not { } from || position is not { } to)
            return;

        _pointer = to;
        Move(to.X - from.X, to.Y - from.Y);
    }

    private void Pan(PanUpdatedEventArgs args)
    {
        switch (args.StatusType)
        {
            case GestureStatus.Started:
                (_panX, _panY) = (0, 0);
                break;
            case GestureStatus.Running:
                Move(args.TotalX - _panX, args.TotalY - _panY);
                (_panX, _panY) = (args.TotalX, args.TotalY);
                break;
        }
    }

    // A pinch changes the zoom by its own scale, which the slider then shows.
    private void Pinch(PinchGestureUpdatedEventArgs args)
    {
        if (args.Status != GestureStatus.Running || _frame is not { MaximumZoom: > 1 } frame)
            return;

        ZoomLevel = ((frame.Zoom * args.Scale) - 1) / (frame.MaximumZoom - 1);
    }

    private void Move(double x, double y)
    {
        if (_frame is null)
            return;

        _frame.Move(x, y);
        Place(resized: false);
    }

    // The picture stands in the middle of the stage at its size, moved by its offset; a move only shifts it.
    private void Place(bool resized)
    {
        if (_frame is not { Side: > 0 } frame)
            return;

        if (resized)
        {
            AbsoluteLayout.SetLayoutBounds(
                _image, new Rect((_stage.Width - frame.Width) / 2, (_stage.Height - frame.Height) / 2, frame.Width, frame.Height));
        }

        _image.TranslationX = frame.OffsetX;
        _image.TranslationY = frame.OffsetY;
        Square = new Rect(frame.Left, frame.Top, frame.SquareSide, frame.SquareSide);
    }

    // The dim around the round frame and its thin outline, over the picture.
    private sealed class FrameMask : IDrawable
    {
        private static readonly Color _dim = Color.FromRgba(0, 0, 0, 0.6);

        public double Side { get; set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (Side <= 0)
                return;

            var radius = (float)Side / 2;
            var center = dirtyRect.Center;
            using var path = new PathF();
            path.AppendRectangle(dirtyRect);
            path.AppendCircle(center.X, center.Y, radius);
            canvas.FillColor = _dim;
            canvas.FillPath(path, WindingMode.EvenOdd);
            canvas.StrokeColor = Colors.White.WithAlpha(0.8f);
            canvas.StrokeSize = 1.5f;
            canvas.DrawCircle(center.X, center.Y, radius);
        }
    }
}
