namespace ArticleGraph.Core;

/// <summary>
/// The h-index of one article: the largest h for which h of the articles citing it
/// have at least h citations themselves. Those h articles are its core.
/// </summary>
/// <param name="Median">Median citation count inside the core.</param>
public sealed record HIndex(int Value, double Median, IReadOnlyList<int> Core)
{
    public static HIndex Of(CitationGraph graph, int article)
    {
        int[] ranked = [.. graph.CitedBy(article).OrderByDescending(citing => graph.CitedBy(citing).Count)];
        int h = 0;
        while (h < ranked.Length && graph.CitedBy(ranked[h]).Count > h)
        {
            h++;
        }
        int[] core = ranked[..h];
        return new HIndex(h, MedianOf([.. core.Select(citing => graph.CitedBy(citing).Count)]), core);
    }

    /// <param name="descending">Counts from high to low.</param>
    private static double MedianOf(int[] descending)
    {
        int n = descending.Length;
        return n == 0 ? 0 : (descending[(n - 1) / 2] + descending[n / 2]) / 2.0;
    }
}
