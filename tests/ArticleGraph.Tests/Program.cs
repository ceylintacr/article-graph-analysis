using ArticleGraph.Core;

// Runs every test and exits with 1 if one fails. No test library is needed.
int failures = 0;

Test("json: values, nesting and escapes", () =>
{
    var root = (Dictionary<string, object?>)JsonReader.Parse(
        """ { "text": "a\"\\\/\n\u00e7", "list": [1, -2.5e1, true, false, null], "empty": {}, "none": [] } """)!;
    Equal("a\"\\/\nç", root["text"]);
    Check(((List<object?>)root["list"]!).SequenceEqual([1.0, -25.0, true, false, null]), "list");
    Equal(0, ((Dictionary<string, object?>)root["empty"]!).Count);
    Equal(0, ((List<object?>)root["none"]!).Count);
});

Test("json: damaged text is refused, with the line", () =>
{
    foreach (string text in (string[])["", "[1,", "[1 2]", "{\"a\"}", "\"abc", "\"\\u12\"", "\"\\x\"", "nul", "[] []", "-",
        new string('[', 5000)])
    {
        Throws<FormatException>(() => JsonReader.Parse(text));
    }
    Check(Throws<FormatException>(() => JsonReader.Parse("[\n1,\n?]")).Message.StartsWith("Line 3"), "line number");
});

Test("graph: links, repeats, self citations and references outside the file", () =>
{
    CitationGraph graph = CitationGraph.Parse("""
        [{"id":"https://openalex.org/W1","title":"One","year":2001,"authors":["Ada Lovelace"],
          "referenced_works":["https://openalex.org/W2","W2","W1","W9"]},
         {"id":"W2"}, {"id":"W2","title":"again"}, {"title":"no id"}]
        """);
    Equal(2, graph.Articles.Count);
    Equal(1, graph.CitationCount);
    Equal(1, graph.OutsideReferences);
    Equal(1, graph.References(0).Single());
    Equal(0, graph.CitedBy(1).Single());
    Equal(1, graph.Find("https://openalex.org/W2"));
    Equal(-1, graph.Find("W3"));
    Equal("Lovelace 2001", graph.Articles[0].ShortName);
    Equal("W2", graph.Articles[1].ShortName);
});

Test("graph: a list inside an object works, a file without articles does not", () =>
{
    Equal(1, CitationGraph.Parse("""{"count":1,"results":[{"id":"W1"}]}""").Articles.Count);
    Throws<FormatException>(() => CitationGraph.Parse("[]"));
    Throws<FormatException>(() => CitationGraph.Parse("3"));
});

Test("h-index: worked out by hand", () =>
{
    // T is cited by A, B, C and D, which are cited 3, 2, 2 and 0 times.
    CitationGraph graph = Graph("A>T B>T C>T D>T X>A Y>A Z>A X>B Y>B X>C Y>C");
    HIndex index = HIndex.Of(graph, graph.Find("T"));
    Equal(2, index.Value);
    Equal(2.5, index.Median);
    Equal("A B", string.Join(' ', index.Core.Select(i => graph.Articles[i].Id)));
    Equal(0, HIndex.Of(graph, graph.Find("X")).Value);
});

Test("betweenness: line, star and square", () =>
{
    Check(Betweenness.Compute([[1], [0, 2], [1, 3], [2]]).SequenceEqual([0, 2, 2, 0]), "line");
    Check(Betweenness.Compute([[1, 2, 3, 4], [0], [0], [0], [0]]).SequenceEqual([6, 0, 0, 0, 0]), "star");
    Check(Betweenness.Compute([[1, 3], [0, 2], [1, 3], [2, 0]]).SequenceEqual([0.5, 0.5, 0.5, 0.5]), "square");
});

Test("betweenness: same as counting every shortest path", () =>
{
    int[][] neighbours = RandomNeighbours(14, 0.22, 5);
    double[] slow = CountPaths(neighbours);
    double[] fast = Betweenness.Compute(neighbours);
    for (int i = 0; i < slow.Length; i++)
    {
        Check(Math.Abs(slow[i] - fast[i]) < 1e-9, $"article {i}: {slow[i]} and {fast[i]}");
    }
});

Test("k-core: same as removing weak articles one by one", () =>
{
    for (int seed = 0; seed < 20; seed++)
    {
        int[][] neighbours = RandomNeighbours(30, 0.15, seed);
        int[] core = KCore.CoreNumbers(neighbours);
        for (int k = 0; k <= core.Max() + 1; k++)
        {
            var left = Enumerable.Range(0, neighbours.Length).ToHashSet();
            while (left.RemoveWhere(i => neighbours[i].Count(left.Contains) < k) > 0)
            {
            }
            Check(left.SetEquals(Enumerable.Range(0, core.Length).Where(i => core[i] >= k)), $"seed {seed}, k {k}");
        }
    }
});

Test("layout: years from left to right, inside the map, no circles on top of each other", () =>
{
    int[] years = [2010, 2001, 2001, 2001, 0, 2005, 2005];
    int[][] neighbours = [[1, 2], [0], [0], [], [], [6], [5]];
    double[] radii = [.. years.Select(_ => 8.0)];
    TimelineLayout layout = TimelineLayout.Compute(years, neighbours, radii, 800, 500, 5);
    Equal("0 2001 2005 2010", string.Join(' ', layout.Columns.Select(column => column.Year)));
    for (int i = 0; i < years.Length; i++)
    {
        Position a = layout.Positions[i];
        YearColumn column = layout.Columns.Single(c => c.Year == years[i]);
        Check(a.X >= column.Left && a.X <= column.Left + column.Width && a.Y >= 8 && a.Y <= 492, $"article {i} left the map");
        foreach (Position b in layout.Positions.Skip(i + 1))
        {
            Check(Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)) >= 16, "overlap");
        }
    }
    TimelineLayout again = TimelineLayout.Compute(years, neighbours, radii, 800, 500, 5);
    Check(layout.Positions.SequenceEqual(again.Positions), "same input, different map");
    Equal(1, TimelineLayout.Compute([2000], [[]], [8], 800, 500, 5).Positions.Count);
});

Test("sample files", () =>
{
    CitationGraph graph = CitationGraph.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "computer-vision.json")));
    Equal(1000, graph.Articles.Count);
    Equal(1580, graph.CitationCount);
    Equal(6, Enumerable.Range(0, 1000).Max(i => HIndex.Of(graph, i).Value));
    CitationGraph small = CitationGraph.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "data", "small.json")));
    Equal(12, small.Articles.Count);
});

Console.WriteLine(failures == 0 ? "All tests passed" : $"{failures} failed");
return failures == 0 ? 0 : 1;

// Helpers

void Test(string name, Action run)
{
    try
    {
        run();
        Console.WriteLine($"ok    {name}");
    }
    catch (Exception e)
    {
        failures++;
        Console.WriteLine($"FAIL  {name}: {e.Message}");
    }
}

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void Equal<T>(T expected, object? actual) => Check(Equals(expected, actual), $"expected {expected} but got {actual}");

static T Throws<T>(Action run)
    where T : Exception
{
    try
    {
        run();
    }
    catch (T e)
    {
        return e;
    }
    throw new InvalidOperationException($"expected {typeof(T).Name}");
}

// "A>T" means that A cites T.
static CitationGraph Graph(string links)
{
    var pairs = links.Split(' ').Select(link => link.Split('>')).ToList();
    var items = pairs.SelectMany(pair => pair).Distinct().Select(id =>
        $$"""{"id":"{{id}}","referenced_works":[{{string.Join(',', pairs.Where(p => p[0] == id).Select(p => $"\"{p[1]}\""))}}]}""");
    return CitationGraph.Parse($"[{string.Join(',', items)}]");
}

static int[][] RandomNeighbours(int count, double chance, int seed)
{
    var random = new Random(seed);
    var links = Enumerable.Range(0, count).Select(_ => new List<int>()).ToArray();
    for (int i = 0; i < count; i++)
    {
        for (int j = i + 1; j < count; j++)
        {
            if (random.NextDouble() < chance)
            {
                links[i].Add(j);
                links[j].Add(i);
            }
        }
    }
    return [.. links.Select(list => list.ToArray())];
}

// Follows the definition: lists every shortest path between each pair.
static double[] CountPaths(int[][] neighbours)
{
    var result = new double[neighbours.Length];
    for (int from = 0; from < neighbours.Length; from++)
    {
        for (int to = from + 1; to < neighbours.Length; to++)
        {
            List<int[]> paths = [[from]];
            while (paths.Count > 0 && !paths.Any(path => path[^1] == to) && paths[0].Length <= neighbours.Length)
            {
                paths = [.. paths.SelectMany(path => neighbours[path[^1]].Where(next => !path.Contains(next))
                    .Select(next => (int[])[.. path, next]))];
            }
            var arrived = paths.Where(path => path[^1] == to).ToList();
            foreach (int middle in arrived.SelectMany(path => path[1..^1]))
            {
                result[middle] += 1.0 / arrived.Count;
            }
        }
    }
    return result;
}
