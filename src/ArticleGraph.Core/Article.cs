namespace ArticleGraph.Core;

/// <param name="Id">Short OpenAlex id, such as W2756105776.</param>
/// <param name="Year">0 when the file does not say.</param>
public sealed record Article(string Id, string Title, IReadOnlyList<string> Authors, int Year, string Venue)
{
    private const int LongestTitle = 22;

    /// <summary>"Zadeh 1988": enough to tell articles apart on the map. Without an author, the title stands in.</summary>
    public string ShortName
    {
        get
        {
            string name = Authors.Count > 0 ? Authors[0].Trim().Split(' ')[^1]
                : Title.Length == 0 ? Id
                : Title.Length <= LongestTitle ? Title
                : Title[..LongestTitle].TrimEnd() + "…";
            return Year == 0 ? name : $"{name} {Year}";
        }
    }
}
