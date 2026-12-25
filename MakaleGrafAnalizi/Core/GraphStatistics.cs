namespace MakaleGrafAnalizi.Core
{
    /// <summary>
    /// Graf uzerinden hesaplanan ve arayuzde gosterilen istatistikler.
    /// </summary>
    public class GraphStatistics
    {
        public int TotalArticles;            // Toplam makale (dugum) sayisi
        public int TotalReferences;          // Toplam referans girdisi (tum referenced_works)
        public int TotalGivenReferences;     // Toplam verilen referans (graf ici kenar)
        public int TotalReceivedReferences;  // Toplam alinan referans (graf ici kenar)

        public string MostCitedId;           // En cok referans alan makale
        public int MostCitedCount;
        public string MostCitingId;          // En cok referans veren makale
        public int MostCitingCount;

        public static GraphStatistics Compute(CitationGraph g)
        {
            var s = new GraphStatistics();
            s.TotalArticles = g.NodeCount;
            s.TotalReferences = g.RawReferenceCount;       // tum referenced_works girdileri
            s.TotalGivenReferences = g.EdgeCount;          // graf ici yonlu kenar
            s.TotalReceivedReferences = g.EdgeCount;       // (kapali graf icin verilen = alinan)

            foreach (var a in g.Articles.Values)
            {
                if (a.InDegree > s.MostCitedCount) { s.MostCitedCount = a.InDegree; s.MostCitedId = a.Id; }
                if (a.OutDegree > s.MostCitingCount) { s.MostCitingCount = a.OutDegree; s.MostCitingId = a.Id; }
            }
            return s;
        }
    }
}
