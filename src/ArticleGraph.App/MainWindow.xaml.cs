using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ArticleGraph.Core;
using Microsoft.Win32;

namespace ArticleGraph.App;

public partial class MainWindow : Window
{
    private enum Metric
    {
        Citations,
        Betweenness,
        Core,
    }

    private const double MapWidth = 1600;
    private const double RoomyMapWidth = 900;

    private CitationGraph? _graph;
    private string _fileName = "";
    private int _loads;

    // What is on the map. The arrays run parallel to _shown.
    private List<int> _shown = [];
    private int[] _coreNumbers = [];
    private double[] _betweenness = [];
    private TimelineLayout? _layout;
    private double _mapHeight;

    private int _selected = -1;
    private int _k = 2;
    private bool _exploring;
    private Metric _metric = Metric.Citations;
    private string? _message;
    private bool _fillingLists;

    /// <summary>With few articles on the map there is room for bigger circles and all the names.</summary>
    private bool Roomy => _exploring || _shown.Count <= 40;

    public MainWindow() => InitializeComponent();

    // Files

    public void OpenSample() => Open(Path.Combine(AppContext.BaseDirectory, "data", "computer-vision.json"));

    public async void Open(string path)
    {
        int load = ++_loads;
        string name = Path.GetFileName(path);
        ShowStatus(UiText.Get("reading", name), "Muted");
        try
        {
            CitationGraph graph = await Task.Run(() => CitationGraph.Parse(File.ReadAllText(path)));
            if (load != _loads)
            {
                return;
            }
            Search.Clear(); // While the old list is still there to be filtered.
            _graph = graph;
            _fileName = name;
            _selected = -1;
            ShowFile();
            ShowWholeNetwork();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
        {
            if (load == _loads)
            {
                ShowStatus(UiText.Get("failed", name, e.Message), "Problem");
            }
        }
    }

    private void ShowFile()
    {
        int alone = Enumerable.Range(0, _graph!.Articles.Count).Count(article => !_graph.IsConnected(article));
        ShowStatus(UiText.Get("file", _fileName, _graph.Articles.Count, _graph.CitationCount)
            + (alone > 0 ? UiText.Get("alone", alone) : ""), "Muted");
    }

    private void ShowStatus(string text, string color)
    {
        Status.Text = text;
        Status.Foreground = (Brush)FindResource(color);
    }

    // What is on the map

    private void ShowWholeNetwork()
    {
        _exploring = false;
        _message = null;
        _shown = [.. Enumerable.Range(0, _graph!.Articles.Count).Where(_graph.IsConnected)];
        if (_shown.Count == 0)
        {
            _shown = [.. Enumerable.Range(0, _graph.Articles.Count)];
        }
        PlaceArticles(keepHeights: false);
    }

    private void StartExploring(int article)
    {
        _exploring = true;
        _message = null;
        _selected = article;
        _shown = [article, .. HIndex.Of(_graph!, article).Core];
        PlaceArticles(keepHeights: false);
    }

    /// <summary>Selects the article and adds its h-core to the map.</summary>
    private void Expand(int article)
    {
        _selected = article;
        var added = HIndex.Of(_graph!, article).Core.Append(article).Except(_shown).ToList();
        _message = added.Count > 0
            ? UiText.Get("added", added.Count, _shown.Count + added.Count)
            : UiText.Get("nothingAdded", _shown.Count);
        if (added.Count == 0)
        {
            Refresh(fit: false);
            return;
        }
        _shown.AddRange(added);
        PlaceArticles(keepHeights: true);
    }

    private void PlaceArticles(bool keepHeights)
    {
        int[][] neighbours = _graph!.Undirected(_shown);
        _coreNumbers = KCore.CoreNumbers(neighbours);
        _betweenness = Betweenness.Compute(neighbours);
        _k = Math.Clamp(_k, 1, Math.Max(1, _coreNumbers.Max()));

        double width = Roomy ? RoomyMapWidth : MapWidth;
        double height = width * Map.Proportion;
        IReadOnlyList<double?>? heights = keepHeights && _layout is not null
            ? [.. _shown.Select((_, i) => i < _layout.Positions.Count ? _layout.Positions[i].Y * height / _mapHeight : (double?)null)]
            : null;
        _layout = TimelineLayout.Compute([.. _shown.Select(article => _graph.Articles[article].Year)],
            neighbours, [.. _shown.Select(CitationRadius)], width, height, Roomy ? 26 : 3, heights);
        _mapHeight = height;
        Refresh(fit: true);
    }

    private double CitationRadius(int article) =>
        (Roomy ? 6 : 4) + 1.7 * Math.Sqrt(_graph!.CitedBy(article).Count);

    // Showing it

    private void Refresh(bool fit)
    {
        if (_graph is null || _layout is null)
        {
            return;
        }
        double most = Math.Max(1e-9, _betweenness.Max());
        IEnumerable<int> places = Enumerable.Range(0, _shown.Count);
        HashSet<int> hCore = _selected < 0 ? [] : [.. HIndex.Of(_graph, _selected).Core];
        double[] strengths = [.. places.Select(i => _metric switch
        {
            Metric.Betweenness => Math.Sqrt(_betweenness[i] / most),
            Metric.Core => _coreNumbers[i] >= _k ? 1 : 0,
            _ => hCore.Contains(_shown[i]) ? 1 : 0.0,
        })];
        double[] radii = [.. places.Select(i => _metric == Metric.Betweenness
            ? (Roomy ? 6 : 4) + 13 * strengths[i]
            : CitationRadius(_shown[i]))];
        Map.Show(new MapContent(_graph, _shown, _layout.Columns, _layout.Positions, radii, strengths,
            Roomy ? RoomyMapWidth : MapWidth, _mapHeight, _selected), fit);

        (_exploring ? ExploreChoice : WholeChoice).IsChecked = true;
        ExploreChoice.IsEnabled = _exploring || _selected >= 0;
        KControls.Visibility = _metric == Metric.Core ? Visibility.Visible : Visibility.Collapsed;
        KText.Text = $"k = {_k}";
        LessK.IsEnabled = _k > 1;
        MoreK.IsEnabled = _k < _coreNumbers.Max();
        HighlightKey.Visibility = _metric == Metric.Betweenness ? Visibility.Collapsed : Visibility.Visible;
        HighlightName.Visibility = HighlightKey.Visibility;
        HighlightName.Text = UiText.Get(_metric == Metric.Core ? "legendKCore" : "legendCore");
        string explanation = _metric switch
        {
            Metric.Betweenness => UiText.Get("hintBetweenness"),
            Metric.Core => UiText.Get("hintCore", _coreNumbers.Count(core => core >= _k), _k),
            _ => UiText.Get("hintCitations"),
        };
        Hint.Text = _exploring ? $"{_message ?? UiText.Get("exploreHint")} {explanation}" : explanation;

        _fillingLists = true;
        FillArticles();
        FillDetails();
        _fillingLists = false;
    }

    private void FillArticles()
    {
        ListTitle.Text = UiText.Get("list" + _metric);
        SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        if (_graph is null)
        {
            return;
        }

        // Metrics belong to the articles on the map. Citations are known for all of them.
        var values = new Dictionary<int, double>();
        for (int i = 0; i < _shown.Count; i++)
        {
            values[_shown[i]] = _metric switch
            {
                Metric.Betweenness => _betweenness[i],
                Metric.Core => _coreNumbers[i],
                _ => 0,
            };
        }
        IEnumerable<int> articles = _metric == Metric.Citations && !_exploring
            ? Enumerable.Range(0, _graph.Articles.Count)
            : _shown;
        double Value(int article) => _metric == Metric.Citations ? _graph.CitedBy(article).Count : values[article];

        string[] words = Search.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Articles.ItemsSource = articles
            .Where(article => words.All(word => Matches(_graph.Articles[article], word)))
            .OrderByDescending(Value)
            .Select(article => ToItem(article, Value(article)))
            .ToList();
        NoMatch.Visibility = Articles.HasItems ? Visibility.Collapsed : Visibility.Visible;
        Articles.SelectedItem = Articles.Items.Cast<ArticleItem>().FirstOrDefault(item => item.Article == _selected);
    }

    private static bool Matches(Article article, string word) =>
        article.Title.Contains(word, StringComparison.CurrentCultureIgnoreCase)
        || article.Title.Contains(word, StringComparison.OrdinalIgnoreCase)
        || article.Id.Contains(word, StringComparison.OrdinalIgnoreCase)
        || article.Year.ToString() == word
        || article.Authors.Any(author => author.Contains(word, StringComparison.CurrentCultureIgnoreCase)
            || author.Contains(word, StringComparison.OrdinalIgnoreCase));

    private ArticleItem ToItem(int article, double value) => new(article, _graph!.Articles[article].Title,
        _graph.Articles[article].ShortName, value.ToString("#,0", UiText.Culture));

    private void FillDetails()
    {
        bool any = _selected >= 0;
        Details.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        NothingSelected.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        if (!any)
        {
            return;
        }
        Article article = _graph!.Articles[_selected];
        HIndex index = HIndex.Of(_graph, _selected);
        ArticleTitle.Text = article.Title;
        ArticleAuthors.Text = article.Authors.Count switch
        {
            0 => UiText.Get("noAuthors"),
            <= 5 => string.Join(", ", article.Authors),
            _ => UiText.Get("moreAuthors", string.Join(", ", article.Authors.Take(4)), article.Authors.Count - 4),
        };
        ArticleVenue.Text = string.Join(", ", new[] { article.Venue, article.Year == 0 ? "" : article.Year.ToString() }
            .Where(part => part.Length > 0));
        CitedFigure.Text = _graph.CitedBy(_selected).Count.ToString();
        ReferencesFigure.Text = _graph.References(_selected).Count.ToString();
        HFigure.Text = index.Value.ToString();
        MedianFigure.Text = index.Median.ToString("0.#", UiText.Culture);
        CoreHelp.Text = UiText.Get(index.Value switch { 0 => "coreEmpty", 1 => "coreOne", _ => "coreHelp" }, index.Value);
        Core.ItemsSource = index.Core.Select(other => ToItem(other, _graph.CitedBy(other).Count)).ToList();
        StartHere.Visibility = _exploring && _shown[0] == _selected ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Choose(int article)
    {
        if (_exploring)
        {
            Expand(article);
        }
        else
        {
            _selected = article;
            Refresh(fit: false);
        }
        if (Articles.SelectedItem is not null)
        {
            Articles.ScrollIntoView(Articles.SelectedItem);
        }
    }

    // Events

    private void OnOpen(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = UiText.Get("jsonFiles") + "|*.json" };
        if (dialog.ShowDialog(this) == true)
        {
            Open(dialog.FileName);
        }
    }

    private void OnSample(object sender, RoutedEventArgs e) => OpenSample();

    private void OnLanguage(object sender, RoutedEventArgs e)
    {
        UiText.Switch();
        _message = null;
        if (_graph is not null)
        {
            ShowFile();
            Refresh(fit: false);
        }
    }

    private void OnSearch(object sender, TextChangedEventArgs e)
    {
        _fillingLists = true;
        FillArticles();
        _fillingLists = false;
    }

    private void OnListChoice(object sender, SelectionChangedEventArgs e)
    {
        if (!_fillingLists && e.AddedItems.Count > 0 && e.AddedItems[0] is ArticleItem item)
        {
            Choose(item.Article);
        }
    }

    private void OnMapClick(int article) => Choose(article);

    private void OnScope(object sender, RoutedEventArgs e)
    {
        if (_graph is null || _exploring == (ExploreChoice.IsChecked == true))
        {
            return;
        }
        if (_exploring)
        {
            ShowWholeNetwork();
        }
        else
        {
            StartExploring(_selected);
        }
    }

    private void OnStartHere(object sender, RoutedEventArgs e) => StartExploring(_selected);

    private void OnMetric(object sender, RoutedEventArgs e)
    {
        _metric = BetweennessChoice.IsChecked == true ? Metric.Betweenness
            : CoreChoice.IsChecked == true ? Metric.Core
            : Metric.Citations;
        _message = null;
        Refresh(fit: false);
    }

    private void OnLessK(object sender, RoutedEventArgs e) => ChangeK(-1);

    private void OnMoreK(object sender, RoutedEventArgs e) => ChangeK(1);

    private void ChangeK(int by)
    {
        _k += by;
        Refresh(fit: false);
    }

    private void OnFit(object sender, RoutedEventArgs e) => Map.Fit();
}
