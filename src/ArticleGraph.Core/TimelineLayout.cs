namespace ArticleGraph.Core;

public readonly record struct Position(double X, double Y);

/// <param name="Year">0 for articles without a year.</param>
public readonly record struct YearColumn(int Year, double Left, double Width);

/// <summary>
/// Places articles on a timeline: the year sets the column, and forces pull linked articles
/// to similar heights while keeping them from covering each other.
/// </summary>
public sealed class TimelineLayout
{
    private const int Rounds = 220;

    private TimelineLayout(Position[] positions, List<YearColumn> columns)
    {
        Positions = positions;
        Columns = columns;
    }

    public IReadOnlyList<Position> Positions { get; }

    public IReadOnlyList<YearColumn> Columns { get; }

    /// <param name="radii">Size of each article on the map.</param>
    /// <param name="gap">Free space to keep between circles.</param>
    /// <param name="earlier">Known heights to start from (null where unknown), so the map stays familiar.</param>
    public static TimelineLayout Compute(IReadOnlyList<int> years, int[][] neighbours, IReadOnlyList<double> radii,
        double width, double height, double gap, IReadOnlyList<double?>? earlier = null)
    {
        int count = years.Count;
        var columns = Columnize(years, width);
        var columnOf = columns.ToDictionary(column => column.Year);
        var random = new Random(7);
        var x = new double[count];
        var y = new double[count];
        for (int i = 0; i < count; i++)
        {
            YearColumn column = columnOf[years[i]];
            x[i] = column.Left + column.Width * (0.15 + 0.7 * random.NextDouble());
            y[i] = earlier?[i] ?? StartingHeight(i, neighbours[i], earlier, height, random);
        }

        var push = new double[count];
        double reach = Math.Max(60, Math.Sqrt(width * height / Math.Max(1, count)) * 1.6);
        for (int round = 0; round < Rounds; round++)
        {
            double heat = 1 - (double)round / Rounds;
            Array.Clear(push);
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    double dx = Math.Abs(x[i] - x[j]);
                    if (dx > reach)
                    {
                        continue;
                    }
                    double dy = y[i] - y[j];
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    if (distance > reach)
                    {
                        continue;
                    }
                    double force = (1 - distance / reach) * reach * 0.12;
                    double direction = dy == 0 ? (i % 2 == 0 ? 1 : -1) : Math.Sign(dy);
                    push[i] += force * direction;
                    push[j] -= force * direction;
                }
                foreach (int other in neighbours[i])
                {
                    push[i] += (y[other] - y[i]) * 0.06 / Math.Sqrt(neighbours[i].Length);
                }
                push[i] += (height / 2 - y[i]) * 0.004;
            }
            for (int i = 0; i < count; i++)
            {
                double limit = height * 0.08 * heat + 1;
                y[i] = Math.Clamp(y[i] + Math.Clamp(push[i], -limit, limit), radii[i] + 8, height - radii[i] - 8);
            }
        }
        if (earlier is null)
        {
            Stretch(y, height);
        }
        Separate(x, y, radii, gap, columnOf, years, height);
        return new TimelineLayout([.. x.Zip(y, (a, b) => new Position(a, b))], columns);
    }

    /// <summary>A new article starts next to the neighbours that are already on the map.</summary>
    private static double StartingHeight(int article, int[] neighbours, IReadOnlyList<double?>? earlier, double height,
        Random random)
    {
        var known = neighbours.Select(other => earlier?[other]).OfType<double>().ToList();
        double middle = known.Count > 0 ? known.Average() : height / 2;
        double spread = known.Count > 0 ? 0.25 : 0.9;
        return Math.Clamp(middle + height * spread * (random.NextDouble() - 0.5), 0, height);
    }

    /// <summary>Busy years get wider columns, though not in full proportion.</summary>
    private static List<YearColumn> Columnize(IReadOnlyList<int> years, double width)
    {
        var groups = years.GroupBy(year => year).OrderBy(group => group.Key).ToList();
        double total = groups.Sum(group => Math.Sqrt(group.Count()));
        var columns = new List<YearColumn>();
        double left = 0;
        foreach (var group in groups)
        {
            double share = width * Math.Sqrt(group.Count()) / total;
            columns.Add(new YearColumn(group.Key, left, share));
            left += share;
        }
        return columns;
    }

    /// <summary>Uses the full height, since the forces tend to gather everything in the middle.</summary>
    private static void Stretch(double[] y, double height)
    {
        double low = y.Min();
        double high = y.Max();
        if (high - low < 1)
        {
            return;
        }
        double margin = height * 0.06;
        for (int i = 0; i < y.Length; i++)
        {
            y[i] = margin + (y[i] - low) / (high - low) * (height - 2 * margin);
        }
    }

    private static void Separate(double[] x, double[] y, IReadOnlyList<double> radii, double gap,
        Dictionary<int, YearColumn> columnOf, IReadOnlyList<int> years, double height)
    {
        for (int round = 0; round < 60; round++)
        {
            bool moved = false;
            for (int i = 0; i < x.Length; i++)
            {
                for (int j = i + 1; j < x.Length; j++)
                {
                    double wanted = radii[i] + radii[j] + gap;
                    double dx = x[i] - x[j];
                    double dy = y[i] - y[j];
                    if (Math.Abs(dx) >= wanted || Math.Abs(dy) >= wanted)
                    {
                        continue;
                    }
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    if (distance >= wanted)
                    {
                        continue;
                    }
                    if (distance < 0.01)
                    {
                        (dx, dy, distance) = (0, 1, 1);
                    }
                    double step = (wanted - Math.Min(distance, wanted)) / 2 + 0.05;
                    x[i] += dx / distance * step;
                    x[j] -= dx / distance * step;
                    y[i] += dy / distance * step;
                    y[j] -= dy / distance * step;
                    moved = true;
                }
            }
            for (int i = 0; i < x.Length; i++)
            {
                YearColumn column = columnOf[years[i]];
                x[i] = Math.Clamp(x[i], column.Left + 1, column.Left + column.Width - 1);
                y[i] = Math.Clamp(y[i], radii[i] + 8, Math.Max(radii[i] + 8, height - radii[i] - 8));
            }
            if (!moved)
            {
                return;
            }
        }
    }
}
