using System.Collections.Generic;
using System.Linq;

namespace MakaleGrafAnalizi.Core
{
    /// <summary>
    /// Betweenness Centrality - Brandes algoritmasi ile (sifirdan yazilmistir).
    /// Yonsuz ve agirliksiz graf icin BFS tabanli calisir.
    /// Bir dugumun, diger tum dugum ikilileri arasindaki en kisa yollardan
    /// kac tanesinin uzerinde bulundugunu hesaplar.
    /// </summary>
    public static class BetweennessCentrality
    {
        public static Dictionary<string, double> Compute(
            List<string> nodes,
            Dictionary<string, HashSet<string>> adj)
        {
            var cb = nodes.ToDictionary(n => n, n => 0.0);

            foreach (var s in nodes)
            {
                var stack = new Stack<string>();
                var pred = nodes.ToDictionary(n => n, n => new List<string>());
                var sigma = nodes.ToDictionary(n => n, n => 0.0); // en kisa yol sayisi
                var dist = nodes.ToDictionary(n => n, n => -1);
                sigma[s] = 1;
                dist[s] = 0;

                var queue = new Queue<string>();
                queue.Enqueue(s);
                while (queue.Count > 0)
                {
                    string v = queue.Dequeue();
                    stack.Push(v);
                    foreach (var w in adj[v])
                    {
                        // ilk kez kesfedildi
                        if (dist[w] < 0)
                        {
                            dist[w] = dist[v] + 1;
                            queue.Enqueue(w);
                        }
                        // w'ye giden en kisa yol v uzerinden geciyor mu?
                        if (dist[w] == dist[v] + 1)
                        {
                            sigma[w] += sigma[v];
                            pred[w].Add(v);
                        }
                    }
                }

                // geriye dogru toplama (dependency accumulation)
                var delta = nodes.ToDictionary(n => n, n => 0.0);
                while (stack.Count > 0)
                {
                    string w = stack.Pop();
                    foreach (var v in pred[w])
                        delta[v] += (sigma[v] / sigma[w]) * (1.0 + delta[w]);
                    if (w != s) cb[w] += delta[w];
                }
            }

            // Yonsuz grafta her ikili iki kez sayildigi icin 2'ye bolunur.
            foreach (var k in nodes) cb[k] /= 2.0;
            return cb;
        }
    }
}
