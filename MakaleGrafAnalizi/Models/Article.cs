using System.Collections.Generic;

namespace MakaleGrafAnalizi.Models
{
    /// <summary>
    /// Tek bir bilimsel makaleyi (graf dugumunu) temsil eder.
    /// </summary>
    public class Article
    {
        public string Id;                 // Normalize id, orn. "W2756105776"
        public string FullId;             // Orijinal url, orn. "https://openalex.org/W2756105776"
        public string Title = "";
        public List<string> Authors = new List<string>();
        public int Year;
        public List<string> ReferencedWorks = new List<string>(); // Normalize edilmis referans id'leri

        // Graf olusturulduktan sonra hesaplanan turetilmis bilgiler:
        public int InDegree;   // Bu makaleye atif yapan makale sayisi (alinan referans = citation count)
        public int OutDegree;  // Bu makalenin (graf icinde) verdigi referans sayisi

        public string AuthorsText
        {
            get { return Authors.Count == 0 ? "-" : string.Join(", ", Authors); }
        }

        /// <summary> Dugum uzerinde gosterilecek kisa etiket. </summary>
        public string ShortLabel
        {
            get
            {
                if (string.IsNullOrEmpty(Id)) return "?";
                // "W2756105776" -> "2756105776" (bas harf W atilir)
                return Id.StartsWith("W") ? Id.Substring(1) : Id;
            }
        }
    }
}
