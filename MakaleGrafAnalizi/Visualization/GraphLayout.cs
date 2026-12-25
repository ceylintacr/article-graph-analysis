using System;
using System.Collections.Generic;

namespace MakaleGrafAnalizi.Visualization
{
    public class NodePosition
    {
        public double X;
        public double Y;
    }

    /// <summary>
    /// Graf yerlesim (layout) algoritmalari. Sifirdan yazilmistir.
    ///  - Compute: Fruchterman-Reingold kuvvet-yonlu yerlesim (kucuk/etkilesimli graf icin)
    ///  - Circular: dairesel yerlesim (cok dugumlu tum graf gorunumu icin, hizli)
    /// </summary>
    public static class GraphLayout
    {
        public static Dictionary<string, NodePosition> Compute(
            List<string> nodes,
            List<Tuple<string, string>> edges,
            double width, double height,
            int iterations = 300,
            Dictionary<string, NodePosition> initial = null)
        {
            var pos = new Dictionary<string, NodePosition>();
            var rnd = new Random(42);

            foreach (var n in nodes)
            {
                if (initial != null && initial.TryGetValue(n, out var p))
                    pos[n] = new NodePosition { X = p.X, Y = p.Y };
                else
                    pos[n] = new NodePosition
                    {
                        X = width * (0.25 + 0.5 * rnd.NextDouble()),
                        Y = height * (0.25 + 0.5 * rnd.NextDouble())
                    };
            }
            if (nodes.Count <= 1) return pos;

            double area = width * height;
            double k = Math.Sqrt(area / nodes.Count); // ideal kenar uzunlugu
            double t = width / 10.0;                  // baslangic "sicakligi"

            var disp = new Dictionary<string, NodePosition>();

            for (int iter = 0; iter < iterations; iter++)
            {
                foreach (var n in nodes) disp[n] = new NodePosition();

                // 1) Itme kuvveti (tum dugum ciftleri)
                for (int i = 0; i < nodes.Count; i++)
                {
                    for (int j = i + 1; j < nodes.Count; j++)
                    {
                        var a = nodes[i]; var b = nodes[j];
                        double dx = pos[a].X - pos[b].X;
                        double dy = pos[a].Y - pos[b].Y;
                        double d = Math.Sqrt(dx * dx + dy * dy) + 0.01;
                        double force = (k * k) / d;
                        double ux = dx / d, uy = dy / d;
                        disp[a].X += ux * force; disp[a].Y += uy * force;
                        disp[b].X -= ux * force; disp[b].Y -= uy * force;
                    }
                }

                // 2) Cekme kuvveti (kenarlar)
                foreach (var e in edges)
                {
                    string u = e.Item1, v = e.Item2;
                    if (!pos.ContainsKey(u) || !pos.ContainsKey(v) || u == v) continue;
                    double dx = pos[u].X - pos[v].X;
                    double dy = pos[u].Y - pos[v].Y;
                    double d = Math.Sqrt(dx * dx + dy * dy) + 0.01;
                    double force = (d * d) / k;
                    double ux = dx / d, uy = dy / d;
                    disp[u].X -= ux * force; disp[u].Y -= uy * force;
                    disp[v].X += ux * force; disp[v].Y += uy * force;
                }

                // 3) Konum guncelle (sicaklik ile sinirla)
                foreach (var n in nodes)
                {
                    double dx = disp[n].X, dy = disp[n].Y;
                    double d = Math.Sqrt(dx * dx + dy * dy) + 0.01;
                    pos[n].X += (dx / d) * Math.Min(d, t);
                    pos[n].Y += (dy / d) * Math.Min(d, t);
                    pos[n].X = Math.Min(width - 40, Math.Max(40, pos[n].X));
                    pos[n].Y = Math.Min(height - 40, Math.Max(40, pos[n].Y));
                }

                t *= 0.97; // sogut
            }

            return pos;
        }

        /// <summary> Cok sayida dugum icin hizli dairesel yerlesim. </summary>
        public static Dictionary<string, NodePosition> Circular(
            List<string> nodes, double width, double height)
        {
            var pos = new Dictionary<string, NodePosition>();
            double cx = width / 2.0, cy = height / 2.0;
            double r = Math.Min(width, height) / 2.0 - 40;
            int n = nodes.Count;
            for (int i = 0; i < n; i++)
            {
                double ang = 2.0 * Math.PI * i / Math.Max(1, n);
                pos[nodes[i]] = new NodePosition
                {
                    X = cx + r * Math.Cos(ang),
                    Y = cy + r * Math.Sin(ang)
                };
            }
            return pos;
        }
    }
}
