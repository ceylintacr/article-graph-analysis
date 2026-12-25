using System.Collections.Generic;
using System.Linq;

namespace MakaleGrafAnalizi.Core
{
    public class HIndexResult
    {
        public string ArticleId;
        public int HIndex;
        public double HMedian;
        public List<string> HCore = new List<string>();  // h-core makale id'leri (atif yapanlardan)
    }

    /// <summary>
    /// h-index / h-core / h-median hesaplar.
    ///
    /// A makalesinin h-indeksi: A'ya ATIF YAPAN makaleler icinde, en az h tanesinin
    /// her birinin kendisine yapilan atif sayisinin >= h oldugu en buyuk h degeridir.
    /// h-core : bu sarti saglayan, en cok atif alan h adet makalenin kumesi.
    /// h-median : h-core makalelerinin atif sayilarinin ortancasi.
    /// </summary>
    public static class HIndexCalculator
    {
        public static HIndexResult Compute(CitationGraph g, string articleId)
        {
            var res = new HIndexResult { ArticleId = articleId };
            if (articleId == null || !g.Articles.ContainsKey(articleId)) return res;

            // A'ya atif yapan makaleler ve onlarin kendi atif sayilari (buyukten kucuge)
            var citers = g.Citers(articleId)
                          .Select(cid => new { Id = cid, Cites = g.CitationCount(cid) })
                          .OrderByDescending(x => x.Cites)
                          .ToList();

            // h-index: siralanmis listede citers[i].Cites >= (i+1) sartini saglayan en buyuk i+1
            int h = 0;
            for (int i = 0; i < citers.Count; i++)
            {
                if (citers[i].Cites >= i + 1) h = i + 1;
                else break;
            }
            res.HIndex = h;
            res.HCore = citers.Take(h).Select(x => x.Id).ToList();

            // h-median
            var coreCites = citers.Take(h).Select(x => x.Cites).OrderBy(x => x).ToList();
            res.HMedian = Median(coreCites);
            return res;
        }

        private static double Median(List<int> values)
        {
            if (values.Count == 0) return 0;
            int n = values.Count;
            if (n % 2 == 1) return values[n / 2];
            return (values[n / 2 - 1] + values[n / 2]) / 2.0;
        }
    }
}
