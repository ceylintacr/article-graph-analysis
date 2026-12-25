using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MakaleGrafAnalizi.Models;

namespace MakaleGrafAnalizi.Core
{
    /// <summary>
    /// Yonlu atif grafi.  Kenar yonu: ATIF VEREN  -->  ATIF ALINAN (referans verilen).
    /// Bitisiklik listeleri (adjacency list) ile tutulur.
    /// </summary>
    public class CitationGraph
    {
        public Dictionary<string, Article> Articles = new Dictionary<string, Article>();      // id -> makale
        public Dictionary<string, List<string>> OutEdges = new Dictionary<string, List<string>>(); // id -> verilen referanslar
        public Dictionary<string, List<string>> InEdges = new Dictionary<string, List<string>>();   // id -> atif yapanlar

        public int NodeCount { get { return Articles.Count; } }
        public int EdgeCount { get; private set; }          // graf icindeki yonlu kenar sayisi
        public int RawReferenceCount { get; private set; }  // tum referenced_works girdileri (grafta olsun olmasin)

        // ----------------------------------------------------------------
        //  JSON'dan yukleme
        // ----------------------------------------------------------------
        public static CitationGraph LoadFromFile(string path)
        {
            return LoadFromText(File.ReadAllText(path));
        }

        public static CitationGraph LoadFromText(string text)
        {
            var g = new CitationGraph();
            object root = JsonParser.Parse(text);

            List<object> items;
            if (root is List<object> arr)
            {
                items = arr;
            }
            else if (root is Dictionary<string, object> obj)
            {
                // Tek nesne mi yoksa bir alan icinde dizi mi? esnek davran.
                if (obj.ContainsKey("id"))
                {
                    items = new List<object> { obj };
                }
                else
                {
                    items = obj.Values.OfType<List<object>>().FirstOrDefault()
                            ?? new List<object> { obj };
                }
            }
            else
            {
                throw new Exception("Beklenmeyen JSON kok tipi.");
            }

            // 1) Once tum dugumleri olustur
            foreach (var it in items)
            {
                if (!(it is Dictionary<string, object> d)) continue;
                Article a = ParseArticle(d);
                if (a == null || string.IsNullOrEmpty(a.Id)) continue;
                if (!g.Articles.ContainsKey(a.Id))
                {
                    g.Articles[a.Id] = a;
                    g.OutEdges[a.Id] = new List<string>();
                    g.InEdges[a.Id] = new List<string>();
                }
            }

            // 2) Kenarlari olustur (sadece her iki ucu da grafta bulunan referanslar
            //    siyah kenar olur; grafta olmayan referanslar yalniz sayilir).
            foreach (var a in g.Articles.Values.ToList())
            {
                foreach (var refId in a.ReferencedWorks)
                {
                    g.RawReferenceCount++;
                    if (g.Articles.ContainsKey(refId) && refId != a.Id)
                    {
                        if (!g.OutEdges[a.Id].Contains(refId)) // cift kenari engelle
                        {
                            g.OutEdges[a.Id].Add(refId);
                            g.InEdges[refId].Add(a.Id);
                            g.EdgeCount++;
                        }
                    }
                }
            }

            // 3) Derece bilgilerini yaz
            foreach (var a in g.Articles.Values)
            {
                a.InDegree = g.InEdges[a.Id].Count;
                a.OutDegree = g.OutEdges[a.Id].Count;
            }

            return g;
        }

        private static Article ParseArticle(Dictionary<string, object> d)
        {
            var a = new Article();

            if (d.TryGetValue("id", out var idv) && idv is string ids)
            {
                a.FullId = ids;
                a.Id = NormalizeId(ids);
            }
            if (d.TryGetValue("title", out var tv) && tv is string ts) a.Title = ts;
            if (d.TryGetValue("year", out var yv) && yv is double yd) a.Year = (int)yd;

            if (d.TryGetValue("authors", out var av) && av is List<object> al)
                foreach (var au in al) if (au is string aus) a.Authors.Add(aus);

            if (d.TryGetValue("referenced_works", out var rv) && rv is List<object> rl)
                foreach (var r in rl) if (r is string rs) a.ReferencedWorks.Add(NormalizeId(rs));

            return a;
        }

        /// <summary> "https://openalex.org/W2756105776" -> "W2756105776" </summary>
        public static string NormalizeId(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            int idx = raw.LastIndexOf('/');
            return idx >= 0 ? raw.Substring(idx + 1) : raw;
        }

        // ----------------------------------------------------------------
        //  Yardimcilar
        // ----------------------------------------------------------------
        public IEnumerable<string> Citers(string id)
        {
            return InEdges.TryGetValue(id, out var l) ? l : Enumerable.Empty<string>();
        }

        public IEnumerable<string> References(string id)
        {
            return OutEdges.TryGetValue(id, out var l) ? l : Enumerable.Empty<string>();
        }

        /// <summary> Atif sayisi = bu makaleye atif yapan makale sayisi (in-degree). </summary>
        public int CitationCount(string id)
        {
            return InEdges.TryGetValue(id, out var l) ? l.Count : 0;
        }

        /// <summary>
        /// Kullanicinin girdigi id'yi cozer. Tam url, kisa id (W123) veya sadece
        /// rakam girilmis olabilir.
        /// </summary>
        public string ResolveId(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            input = input.Trim();
            string norm = NormalizeId(input);
            if (Articles.ContainsKey(norm)) return norm;
            if (Articles.ContainsKey("W" + norm)) return "W" + norm;
            // sonek eslesmesi (son care)
            var match = Articles.Keys.FirstOrDefault(k => k.EndsWith(norm));
            return match;
        }
    }
}
