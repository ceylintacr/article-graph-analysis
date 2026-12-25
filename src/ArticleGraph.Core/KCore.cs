namespace ArticleGraph.Core;

/// <summary>
/// The core number of an article is the largest k for which it stays in the k-core: what is left
/// after repeatedly removing articles that have fewer than k neighbours.
/// </summary>
public static class KCore
{
    public static int[] CoreNumbers(int[][] neighbours)
    {
        var degree = Array.ConvertAll(neighbours, list => list.Length);
        var core = new int[neighbours.Length];
        var removed = new bool[neighbours.Length];
        var waiting = new PriorityQueue<int, int>();
        for (int i = 0; i < degree.Length; i++)
        {
            waiting.Enqueue(i, degree[i]);
        }

        int k = 0;
        while (waiting.TryDequeue(out int article, out int queuedDegree))
        {
            if (removed[article] || queuedDegree != degree[article])
            {
                continue; // It was queued again with a lower degree.
            }
            k = Math.Max(k, degree[article]);
            core[article] = k;
            removed[article] = true;
            foreach (int other in neighbours[article])
            {
                if (!removed[other])
                {
                    waiting.Enqueue(other, --degree[other]);
                }
            }
        }
        return core;
    }
}
