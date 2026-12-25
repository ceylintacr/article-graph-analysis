namespace ArticleGraph.Core;

/// <summary>
/// How many shortest paths between two other articles pass through each article,
/// found with Brandes' algorithm. A high value means the article links parts of the network.
/// </summary>
public static class Betweenness
{
    public static double[] Compute(int[][] neighbours)
    {
        int count = neighbours.Length;
        var result = new double[count];
        var paths = new double[count];
        var distance = new int[count];
        var share = new double[count];
        var visited = new int[count];

        for (int source = 0; source < count; source++)
        {
            Array.Clear(paths);
            Array.Fill(distance, -1);
            Array.Clear(share);
            paths[source] = 1;
            distance[source] = 0;
            visited[0] = source;
            int found = 1;

            // Breadth first: "visited" is the queue, and in the end the order of discovery.
            for (int next = 0; next < found; next++)
            {
                int article = visited[next];
                foreach (int other in neighbours[article])
                {
                    if (distance[other] < 0)
                    {
                        distance[other] = distance[article] + 1;
                        visited[found++] = other;
                    }
                    if (distance[other] == distance[article] + 1)
                    {
                        paths[other] += paths[article];
                    }
                }
            }

            // Back from the farthest, handing each article's share to those one step closer.
            for (int i = found - 1; i > 0; i--)
            {
                int article = visited[i];
                foreach (int other in neighbours[article])
                {
                    if (distance[other] == distance[article] - 1)
                    {
                        share[other] += paths[other] / paths[article] * (1 + share[article]);
                    }
                }
                result[article] += share[article];
            }
        }

        // Every pair was counted from both ends.
        return Array.ConvertAll(result, value => value / 2);
    }
}
