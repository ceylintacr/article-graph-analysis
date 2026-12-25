namespace ArticleGraph.Core;

/// <summary>
/// Articles and who cites whom. Articles are known by their position in <see cref="Articles"/>,
/// which keeps the algorithms simple and fast.
/// </summary>
public sealed class CitationGraph
{
    private readonly int[][] _references;
    private readonly int[][] _citedBy;
    private readonly Dictionary<string, int> _positions;

    private CitationGraph(List<Article> articles, Dictionary<string, int> positions, List<List<string>> references)
    {
        Articles = articles;
        _positions = positions;
        _references = new int[articles.Count][];
        var citedBy = articles.Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < articles.Count; i++)
        {
            var inside = new List<int>();
            foreach (string id in references[i].Distinct())
            {
                if (!positions.TryGetValue(id, out int target))
                {
                    OutsideReferences++;
                }
                else if (target != i)
                {
                    inside.Add(target);
                    citedBy[target].Add(i);
                }
            }
            _references[i] = [.. inside];
            CitationCount += inside.Count;
        }
        _citedBy = [.. citedBy.Select(list => list.ToArray())];
    }

    public IReadOnlyList<Article> Articles { get; }

    /// <summary>Citations with both ends in the file.</summary>
    public int CitationCount { get; }

    /// <summary>References to articles that are not in the file.</summary>
    public int OutsideReferences { get; }

    public IReadOnlyList<int> References(int article) => _references[article];

    public IReadOnlyList<int> CitedBy(int article) => _citedBy[article];

    public bool IsConnected(int article) => _references[article].Length + _citedBy[article].Length > 0;

    public int Find(string id) => _positions.GetValueOrDefault(ShortId(id), -1);

    /// <summary>
    /// For each of the given articles, its neighbours among them, ignoring direction.
    /// Positions in the result follow the order of <paramref name="articles"/>.
    /// </summary>
    public int[][] Undirected(IReadOnlyList<int> articles)
    {
        var local = new Dictionary<int, int>();
        for (int i = 0; i < articles.Count; i++)
        {
            local[articles[i]] = i;
        }
        return [.. articles.Select(article => _references[article].Concat(_citedBy[article])
            .Where(local.ContainsKey).Select(other => local[other]).Distinct().ToArray())];
    }

    public static CitationGraph Parse(string json)
    {
        // Either a list of articles, or an object that holds one.
        object? root = JsonReader.Parse(json);
        var items = root as List<object?>
            ?? (root as Dictionary<string, object?>)?.Values.OfType<List<object?>>().FirstOrDefault()
            ?? [];

        var articles = new List<Article>();
        var positions = new Dictionary<string, int>();
        var references = new List<List<string>>();
        foreach (var item in items.OfType<Dictionary<string, object?>>())
        {
            string id = ShortId(Text(item, "id"));
            if (id.Length == 0 || !positions.TryAdd(id, articles.Count))
            {
                continue;
            }
            int year = item.GetValueOrDefault("year") is double number and > 0 and < 10000 ? (int)number : 0;
            articles.Add(new Article(id, Text(item, "title"), Texts(item, "authors"), year, Text(item, "venue")));
            references.Add([.. Texts(item, "referenced_works").Select(ShortId)]);
        }
        if (articles.Count == 0)
        {
            throw new FormatException("No articles with an \"id\"");
        }
        return new CitationGraph(articles, positions, references);
    }

    /// <summary>"https://openalex.org/W2756105776" becomes "W2756105776".</summary>
    private static string ShortId(string id) => id[(id.LastIndexOf('/') + 1)..].Trim();

    private static string Text(Dictionary<string, object?> item, string key) =>
        (item.GetValueOrDefault(key) as string)?.Trim() ?? "";

    private static List<string> Texts(Dictionary<string, object?> item, string key) =>
        [.. (item.GetValueOrDefault(key) as List<object?> ?? []).OfType<string>()];
}
