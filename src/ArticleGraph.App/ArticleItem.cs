namespace ArticleGraph.App;

/// <summary>One row of a list.</summary>
/// <param name="Value">The number the list is about, already formatted.</param>
public sealed record ArticleItem(int Article, string Title, string Name, string Value);
