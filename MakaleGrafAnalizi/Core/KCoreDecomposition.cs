using System.Collections.Generic;
using System.Linq;

namespace MakaleGrafAnalizi.Core
{
    /// <summary>
    /// k-core decomposition (sifirdan yazilmistir).
    /// Derecesi k'dan kucuk olan dugumler iteratif olarak grafdan cikarilir;
    /// geriye her dugumunun derecesi en az k olan maksimum alt graf kalir.
    /// </summary>
    public static class KCoreDecomposition
    {
        public static HashSet<string> Compute(
            List<string> nodes,
            Dictionary<string, HashSet<string>> adj,
            int k)
        {
            var remaining = new HashSet<string>(nodes);

            bool removedAny = true;
            while (removedAny)
            {
                removedAny = false;
                // kalan dugumler icinde derecesi k'dan kucuk olan var mi?
                foreach (var n in remaining.ToList())
                {
                    int degree = adj[n].Count(x => remaining.Contains(x));
                    if (degree < k)
                    {
                        remaining.Remove(n);
                        removedAny = true;
                    }
                }
            }
            return remaining;
        }
    }
}
