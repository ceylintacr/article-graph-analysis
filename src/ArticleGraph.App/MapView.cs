using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ArticleGraph.Core;

namespace ArticleGraph.App;

/// <summary>What the map shows. The lists run in parallel: one entry per article on the map.</summary>
/// <param name="Strengths">0 to 1: how strongly each circle is coloured.</param>
public sealed record MapContent(
    CitationGraph Graph,
    IReadOnlyList<int> Articles,
    IReadOnlyList<YearColumn> Columns,
    IReadOnlyList<Position> Positions,
    IReadOnlyList<double> Radii,
    IReadOnlyList<double> Strengths,
    double Width,
    double Height,
    int Selected);

/// <summary>Draws the timeline. Drag to move, use the wheel to zoom, click a circle to choose it.</summary>
public sealed class MapView : FrameworkElement
{
    private const double AxisHeight = 24;
    private const double MaxZoom = 12;
    private static readonly TimeSpan MoveTime = TimeSpan.FromMilliseconds(420);

    private readonly Brush _ink = Themed("Ink");
    private readonly Brush _muted = Themed("Muted");
    private readonly Brush _paper = Themed("Paper");
    private readonly Brush _selected = Themed("Selected");
    private readonly Pen _axis = Frozen(new Pen(Themed("Hairline"), 1));
    private readonly Pen _halo = Frozen(new Pen(Themed("Paper"), 3.5) { LineJoin = PenLineJoin.Round });
    private readonly Pen _outline = Frozen(new Pen(Themed("Paper"), 1.2));
    private readonly Pen _hoverOutline = Frozen(new Pen(Themed("Ink"), 1.6));
    private readonly Brush _selectedLine = Tint("Selected", 0.75);
    private readonly Brush[] _shades;
    private readonly Typeface _font = new("Segoe UI");

    private readonly Stopwatch _clock = new();
    private MapContent? _content;
    private Dictionary<int, int> _places = [];
    private Position[] _from = [];
    private Position[] _now = [];
    private double _zoom = 1;
    private Vector _shift;
    private int _hovered = -1;
    private Point? _dragStart;
    private Vector _shiftAtDragStart;
    private bool _dragged;

    public MapView()
    {
        var plain = ((SolidColorBrush)Themed("Plain")).Color;
        var strong = ((SolidColorBrush)Themed("Highlight")).Color;
        _shades = [.. Enumerable.Range(0, 21).Select(i => Frozen(new SolidColorBrush(Mix(plain, strong, i / 20f))))];
        Cursor = Cursors.Hand;
    }

    public event Action<int>? ArticleClicked;

    /// <summary>Height over width of the drawing area, so the map can be laid out to fill it.</summary>
    public double Proportion => ActualWidth < 1 ? 0.7 : Math.Max(0.2, (ActualHeight - AxisHeight) / ActualWidth);

    /// <param name="fit">Go back to showing the whole map.</param>
    public void Show(MapContent content, bool fit)
    {
        var old = _places;
        var before = _now;
        _content = content;
        _places = content.Articles.Select((article, place) => (article, place)).ToDictionary(p => p.article, p => p.place);

        // Articles that stay glide to their new place. New ones appear where they belong.
        _from = [.. content.Articles.Select((article, place) =>
            old.TryGetValue(article, out int was) ? before[was] : content.Positions[place])];
        bool still = _from.SequenceEqual(content.Positions) || !SystemParameters.ClientAreaAnimation;
        _now = still ? [.. content.Positions] : [.. _from];
        CompositionTarget.Rendering -= OnFrame;
        if (!still)
        {
            _clock.Restart();
            CompositionTarget.Rendering += OnFrame;
        }
        _hovered = -1;
        if (fit)
        {
            Fit();
        }
        InvalidateVisual();
    }

    public void Fit()
    {
        _zoom = 1;
        _shift = default;
        InvalidateVisual();
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        double time = Math.Min(1, _clock.Elapsed / MoveTime);
        double eased = 1 - Math.Pow(1 - time, 3);
        for (int i = 0; i < _now.Length; i++)
        {
            Position to = _content!.Positions[i];
            _now[i] = new Position(_from[i].X + (to.X - _from[i].X) * eased, _from[i].Y + (to.Y - _from[i].Y) * eased);
        }
        if (time >= 1)
        {
            CompositionTarget.Rendering -= OnFrame;
        }
        InvalidateVisual();
    }

    // Between map and screen

    private double Scale => _content is null ? 1
        : Math.Min(ActualWidth / _content.Width, Math.Max(1, ActualHeight - AxisHeight) / _content.Height) * _zoom;

    private Vector Offset => _content is null ? default
        : new Vector((ActualWidth - _content.Width * Scale) / 2, (ActualHeight - AxisHeight - _content.Height * Scale) / 2) + _shift;

    private Point OnScreen(Position position) => new(position.X * Scale + Offset.X, position.Y * Scale + Offset.Y);

    /// <summary>Circles grow more slowly than the map, so zooming in opens up space between them.</summary>
    private double RadiusOnScreen(int place) => _content!.Radii[place] * Scale / Math.Sqrt(_zoom);

    private int PlaceAt(Point point)
    {
        int nearest = -1;
        double best = double.MaxValue;
        for (int i = 0; i < _now.Length; i++)
        {
            double distance = (OnScreen(_now[i]) - point).Length - Math.Max(RadiusOnScreen(i), 7);
            if (distance <= 0 && distance < best)
            {
                (nearest, best) = (i, distance);
            }
        }
        return nearest;
    }

    // Drawing

    protected override void OnRender(DrawingContext drawing)
    {
        drawing.DrawRectangle(_paper, null, new Rect(RenderSize));
        if (_content is null || ActualWidth < 1)
        {
            return;
        }
        drawing.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        DrawYears(drawing);
        drawing.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, Math.Max(0, ActualHeight - AxisHeight))));
        DrawLines(drawing);
        DrawCircles(drawing);
        DrawNames(drawing);
        drawing.Pop();
        drawing.Pop();
    }

    private void DrawYears(DrawingContext drawing)
    {
        double bottom = ActualHeight - AxisHeight;
        drawing.DrawLine(_axis, new Point(0, bottom), new Point(ActualWidth, bottom));
        double free = 0;
        foreach (YearColumn column in _content!.Columns)
        {
            double middle = (column.Left + column.Width / 2) * Scale + Offset.X;
            var text = Label(column.Year == 0 ? UiText.Get("noYear") : column.Year.ToString(CultureInfo.InvariantCulture), 11, _muted);
            double left = middle - text.Width / 2;
            if (left < free || left + text.Width > ActualWidth)
            {
                continue;
            }
            drawing.DrawLine(_axis, new Point(middle, 0), new Point(middle, bottom + 4));
            drawing.DrawText(text, new Point(left, bottom + 5));
            free = left + text.Width + 14;
        }
    }

    private void DrawLines(DrawingContext drawing)
    {
        int focus = FocusPlace();
        double faint = _content!.Articles.Count > 120 ? (focus >= 0 ? 0.09 : 0.14) : 0.6;
        var quiet = new StreamGeometry();
        var loud = new StreamGeometry();
        using (StreamGeometryContext quietPath = quiet.Open(), loudPath = loud.Open())
        {
            for (int i = 0; i < _now.Length; i++)
            {
                foreach (int reference in _content.Graph.References(_content.Articles[i]))
                {
                    if (_places.TryGetValue(reference, out int other))
                    {
                        bool chosen = i == focus || other == focus;
                        AddLine(chosen ? loudPath : quietPath, i, other, chosen || _now.Length <= 120);
                    }
                }
            }
        }
        Brush quietBrush = Tint("Muted", faint);
        drawing.DrawGeometry(quietBrush, new Pen(quietBrush, 0.8), Frozen(quiet));
        drawing.DrawGeometry(_selectedLine, new Pen(_selectedLine, 1.4), Frozen(loud));
    }

    private void AddLine(StreamGeometryContext path, int from, int to, bool arrow)
    {
        Point start = OnScreen(_now[from]);
        Point end = OnScreen(_now[to]);
        Vector along = end - start;
        if (along.Length < 1)
        {
            return;
        }
        var bend = start + along / 2 + new Vector(-along.Y, along.X) * 0.08;
        Vector arrival = end - bend;
        arrival.Normalize();
        Point tip = end - arrival * (RadiusOnScreen(to) + 1);
        path.BeginFigure(start, false, false);
        path.QuadraticBezierTo(bend, tip, true, true);
        if (arrow)
        {
            var side = new Vector(-arrival.Y, arrival.X) * 3;
            Point back = tip - arrival * 7;
            path.BeginFigure(tip, true, true);
            path.LineTo(back + side, false, false);
            path.LineTo(back - side, false, false);
        }
    }

    private void DrawCircles(DrawingContext drawing)
    {
        // Strong ones last, so they stay visible in a crowd.
        foreach (int i in Enumerable.Range(0, _now.Length).OrderBy(i => IsSelected(i) ? 2 : _content!.Strengths[i]))
        {
            Point center = OnScreen(_now[i]);
            double radius = RadiusOnScreen(i);
            if (center.X < -radius || center.X > ActualWidth + radius)
            {
                continue;
            }
            Brush fill = IsSelected(i) ? _selected : _shades[(int)Math.Round(_content!.Strengths[i] * 20)];
            drawing.DrawEllipse(fill, i == _hovered ? _hoverOutline : _outline, center, radius, radius);
        }
    }

    /// <summary>Names the hovered and selected articles, then the most important ones there is room for.</summary>
    private void DrawNames(DrawingContext drawing)
    {
        var taken = new List<Rect>();
        int limit = _now.Length <= 40 ? _now.Length : (int)(10 * _zoom);
        var order = Enumerable.Range(0, _now.Length)
            .OrderByDescending(i => i == _hovered ? 3 : IsSelected(i) ? 2 : _content!.Strengths[i])
            .ThenByDescending(i => _content!.Radii[i])
            .Take(limit + 2);
        foreach (int i in order)
        {
            Point center = OnScreen(_now[i]);
            if (center.X < 0 || center.X > ActualWidth || center.Y < 0 || center.Y > ActualHeight - AxisHeight)
            {
                continue;
            }
            var text = Label(_content!.Graph.Articles[_content.Articles[i]].ShortName, 11.5, _ink);
            double radius = RadiusOnScreen(i);
            double left = Math.Clamp(center.X - text.Width / 2, 4, Math.Max(4, ActualWidth - text.Width - 4));
            double below = center.Y + radius + 1;
            double top = below + text.Height > ActualHeight - AxisHeight ? center.Y - radius - text.Height - 1 : below;
            var box = new Rect(left, top, text.Width, text.Height);
            if (i != _hovered && taken.Any(other => other.IntersectsWith(box)))
            {
                continue;
            }
            taken.Add(box);
            drawing.DrawGeometry(null, _halo, text.BuildGeometry(box.TopLeft));
            drawing.DrawText(text, box.TopLeft);
        }
    }

    private bool IsSelected(int place) => _content!.Articles[place] == _content.Selected;

    private int FocusPlace() => _hovered >= 0 ? _hovered : _places.GetValueOrDefault(_content!.Selected, -1);

    private FormattedText Label(string text, double size, Brush brush) => new(text, UiText.Culture,
        FlowDirection.LeftToRight, _font, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    // Input

    protected override void OnMouseWheel(MouseWheelEventArgs e) => ZoomBy(Math.Pow(1.0015, e.Delta), e.GetPosition(this));

    private void ZoomBy(double factor, Point around)
    {
        Vector offset = Offset;
        double scale = Scale;
        _zoom = Math.Clamp(_zoom * factor, 1, MaxZoom);
        if (_zoom == 1)
        {
            _shift = default;
        }
        else
        {
            // The point under the mouse stays under the mouse.
            var onMap = ((Vector)around - offset) / scale;
            _shift += (Vector)around - (onMap * Scale + Offset);
        }
        InvalidateVisual();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        Focus();
        _dragStart = e.GetPosition(this);
        _shiftAtDragStart = _shift;
        _dragged = false;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point mouse = e.GetPosition(this);
        if (_dragStart is { } start)
        {
            Vector moved = mouse - start;
            _dragged |= moved.Length > 4;
            if (_dragged)
            {
                _shift = _shiftAtDragStart + moved;
                InvalidateVisual();
            }
            return;
        }
        HoverAt(mouse);
    }

    /// <summary>Marks the circle at this point and shows its title.</summary>
    public void HoverAt(Point mouse)
    {
        int place = _content is null ? -1 : PlaceAt(mouse);
        if (place != _hovered)
        {
            _hovered = place;
            ToolTip = place < 0 ? null : _content!.Graph.Articles[_content.Articles[place]].Title;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        bool click = _dragStart is not null && !_dragged;
        _dragStart = null;
        ReleaseMouseCapture();
        int place = click && _content is not null ? PlaceAt(e.GetPosition(this)) : -1;
        if (place >= 0)
        {
            ArticleClicked?.Invoke(_content!.Articles[place]);
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e) => _dragStart = null;

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        _hovered = -1;
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        const double step = 60;
        var middle = new Point(ActualWidth / 2, ActualHeight / 2);
        switch (e.Key)
        {
            case Key.Add or Key.OemPlus: ZoomBy(1.3, middle); break;
            case Key.Subtract or Key.OemMinus: ZoomBy(1 / 1.3, middle); break;
            case Key.D0 or Key.NumPad0: Fit(); break;
            case Key.Left: Move(step, 0); break;
            case Key.Right: Move(-step, 0); break;
            case Key.Up: Move(0, step); break;
            case Key.Down: Move(0, -step); break;
            default: return;
        }
        e.Handled = true;
    }

    private void Move(double x, double y)
    {
        _shift += new Vector(x, y);
        InvalidateVisual();
    }

    // Brushes

    private static Brush Themed(string key) => (Brush)Application.Current.FindResource(key);

    private static Brush Tint(string key, double opacity) =>
        Frozen(new SolidColorBrush(((SolidColorBrush)Themed(key)).Color) { Opacity = opacity });

    private static Color Mix(Color a, Color b, float share) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * share), (byte)(a.G + (b.G - a.G) * share), (byte)(a.B + (b.B - a.B) * share));

    private static T Frozen<T>(T item)
        where T : Freezable
    {
        item.Freeze();
        return item;
    }
}
