using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using MakaleGrafAnalizi.Core;
using MakaleGrafAnalizi.Models;
using MakaleGrafAnalizi.Visualization;

namespace MakaleGrafAnalizi
{
    public partial class MainWindow : Window
    {
        // ---- Durum ----
        private CitationGraph _graph;                                  // tum graf (bellekte)
        private HashSet<string> _displayed = new HashSet<string>();    // ekranda gosterilen dugumler
        private Dictionary<string, NodePosition> _pos = new Dictionary<string, NodePosition>();
        private string _selectedId;                                    // secili / son tiklanan makale
        private HashSet<string> _lastAdded = new HashSet<string>();    // son adimda eklenen dugumler
        private HashSet<string> _kcore = new HashSet<string>();        // aktif k-core kumesi
        private bool _kcoreActive;
        private Dictionary<string, double> _betweenness;
        private string _maxBetwId;

        // ---- Renkler ----
        private static readonly Brush ColSelected   = new SolidColorBrush(Color.FromRgb(0xE0, 0x7A, 0x7A));
        private static readonly Brush ColNew        = new SolidColorBrush(Color.FromRgb(0x8F, 0xCB, 0x8F));
        private static readonly Brush ColDefault    = new SolidColorBrush(Color.FromRgb(0xF3, 0xDE, 0x9B));
        private static readonly Brush ColKCore      = new SolidColorBrush(Color.FromRgb(0xB6, 0xA6, 0xD6));
        private static readonly Brush ColEdge       = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA)); // gri (notr)
        private static readonly Brush ColEdgeOut    = new SolidColorBrush(Color.FromRgb(0x22, 0x88, 0xDD)); // mavi: seciliden cikan (giden)
        private static readonly Brush ColEdgeIn     = new SolidColorBrush(Color.FromRgb(0x33, 0xBB, 0x66)); // yesil: seciliye gelen (referans)
        private static readonly Brush ColEdgeNew    = new SolidColorBrush(Color.FromRgb(0xD9, 0x53, 0x4F));
        private static readonly Brush ColEdgeKCore  = new SolidColorBrush(Color.FromRgb(0x3A, 0x6F, 0xD8));
        private static readonly Brush ColBetwMax    = new SolidColorBrush(Color.FromRgb(0xE8, 0x8A, 0x1A));

        private const double R = 20;   // dugum yaricapi

        public MainWindow()
        {
            InitializeComponent();
        }

        // ================================================================
        //  1) JSON YUKLEME + ISTATISTIKLER
        // ================================================================
        private void LoadJson_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "JSON dosyalari (*.json)|*.json|Tum dosyalar (*.*)|*.*" };
            if (dlg.ShowDialog() != true) return;

            try
            {
                _graph = CitationGraph.LoadFromFile(dlg.FileName);
                ResetView();
                ShowStats();
                MessageBox.Show(
                    "Graf olusturuldu.\nDugum: " + _graph.NodeCount +
                    "\nKenar: " + _graph.EdgeCount,
                    "Basarili", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("JSON okunamadi:\n" + ex.Message, "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowStats()
        {
            if (_graph == null) return;
            var s = GraphStatistics.Compute(_graph);
            StatArticles.Text   = "Toplam Makale Sayısı: " + s.TotalArticles;
            StatRefs.Text       = "Toplam Referans Sayısı: " + s.TotalReferences;
            StatGiven.Text      = "Toplam Verilen Referans: " + s.TotalGivenReferences;
            StatReceived.Text   = "Toplam Alınan Referans: " + s.TotalReceivedReferences;
            StatMostCited.Text  = "En Çok Referans Alan: " + (s.MostCitedId ?? "-") + " (" + s.MostCitedCount + ")";
            StatMostCiting.Text = "En Çok Referans Veren: " + (s.MostCitingId ?? "-") + " (" + s.MostCitingCount + ")";
        }

        // ================================================================
        //  2) h-index / h-core / h-median
        // ================================================================
        private void ComputeHIndex_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureGraph()) return;
            string id = _graph.ResolveId(ArticleIdBox.Text);
            if (id == null)
            {
                MessageBox.Show("Girilen ID grafta bulunamadı.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var res = HIndexCalculator.Compute(_graph, id);

            // Gosterilen grafi sifirla: secili makale + h-core
            _displayed = new HashSet<string> { id };
            foreach (var c in res.HCore) _displayed.Add(c);
            _lastAdded = new HashSet<string>(res.HCore);
            _selectedId = id;
            _kcoreActive = false;
            _betweenness = null;
            _maxBetwId = null;
            BetweennessList.Items.Clear();

            LayoutDisplayed(reuseExisting: false);
            Redraw();
            ShowMetrics(res);
            UpdateSelectedInfo(id);
        }

        private void ShowMetrics(HIndexResult res)
        {
            MetricHIndex.Text = "h-index: " + res.HIndex;
            MetricHMedian.Text = "h-median: " + res.HMedian;
        }

        // ================================================================
        //  Dugume tiklama -> kademeli genisletme
        // ================================================================
        private void Node_Click(string clickedId)
        {
            if (_graph == null || clickedId == null) return;

            var res = HIndexCalculator.Compute(_graph, clickedId);

            // yeni h-core dugumlerini mevcut grafa ekle
            var added = new HashSet<string>();
            foreach (var c in res.HCore)
            {
                if (!_displayed.Contains(c)) { _displayed.Add(c); added.Add(c); }
            }
            if (!_displayed.Contains(clickedId)) _displayed.Add(clickedId);

            _lastAdded = added;
            _selectedId = clickedId;
            _kcoreActive = false;   // genisletmede k-core vurgusu kalkar

            LayoutDisplayed(reuseExisting: true);  // eski konumlari koru
            Redraw();
            ShowMetrics(res);
            UpdateSelectedInfo(clickedId);
        }

        // ================================================================
        //  3) GRAF ANALIZ METRIKLERI
        // ================================================================
        private void ComputeBetweenness_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureDisplayed()) return;

            var nodes = _displayed.ToList();
            var adj = BuildUndirectedAdj(nodes);
            _betweenness = BetweennessCentrality.Compute(nodes, adj);

            // listeyi doldur
            BetweennessList.Items.Clear();
            _maxBetwId = null;
            double max = -1;
            foreach (var kv in _betweenness.OrderByDescending(x => x.Value))
            {
                BetweennessList.Items.Add(kv.Key + " : " + Math.Round(kv.Value, 3));
                if (kv.Value > max) { max = kv.Value; _maxBetwId = kv.Key; }
            }
            Redraw();
        }

        private void ComputeKCore_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureDisplayed()) return;
            int k;
            if (!int.TryParse(KValueBox.Text.Trim(), out k) || k < 0)
            {
                MessageBox.Show("Geçerli bir k değeri girin.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var nodes = _displayed.ToList();
            var adj = BuildUndirectedAdj(nodes);
            _kcore = KCoreDecomposition.Compute(nodes, adj, k);
            _kcoreActive = true;
            Redraw();

            MessageBox.Show("k=" + k + " için k-core düğüm sayısı: " + _kcore.Count,
                "k-core", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ================================================================
        //  TUM GRAFI CIZ / TEMIZLE
        // ================================================================
        private void DrawFullGraph_Click(object sender, RoutedEventArgs e)
        {
            if (!EnsureGraph()) return;
            if (_graph.NodeCount > 400)
            {
                var r = MessageBox.Show(
                    _graph.NodeCount + " düğüm çizilecek, bu işlem yavaş olabilir. Devam edilsin mi?",
                    "Uyarı", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (r != MessageBoxResult.Yes) return;
            }

            _displayed = new HashSet<string>(_graph.Articles.Keys);
            _selectedId = null;
            _lastAdded.Clear();
            _kcoreActive = false;
            _betweenness = null;
            _maxBetwId = null;
            BetweennessList.Items.Clear();

            double w = CanvasW(), h = CanvasH();
            _pos = GraphLayout.Circular(_displayed.ToList(), w, h);
            Redraw();
        }

        private void ClearView_Click(object sender, RoutedEventArgs e)
        {
            ResetView();
        }

        private void ResetView()
        {
            _displayed.Clear();
            _pos.Clear();
            _selectedId = null;
            _lastAdded.Clear();
            _kcore.Clear();
            _kcoreActive = false;
            _betweenness = null;
            _maxBetwId = null;
            BetweennessList.Items.Clear();
            MetricHIndex.Text = "h-index: -";
            MetricHMedian.Text = "h-median: -";
            SelId.Text = "ID: -"; SelAuthors.Text = "Yazarlar: -";
            SelTitle.Text = "Başlık: -"; SelYear.Text = "Yıl: -"; SelCitation.Text = "Atıf Sayısı: -";
            GraphCanvas.Children.Clear();
            UpdateViewInfo();
        }

        // ================================================================
        //  YERLESIM / KENAR YARDIMCILARI
        // ================================================================
        private void LayoutDisplayed(bool reuseExisting)
        {
            var nodes = _displayed.ToList();
            var edges = BuildDisplayedEdges()
                        .Select(t => Tuple.Create(t.Item1, t.Item2))
                        .ToList();
            var initial = reuseExisting ? _pos : null;
            _pos = GraphLayout.Compute(nodes, edges, CanvasW(), CanvasH(),
                                       iterations: nodes.Count <= 60 ? 350 : 150,
                                       initial: initial);
        }

        /// <summary> Gosterilen dugumler arasindaki YONLU kenarlar (tum graftan turetilir). </summary>
        private List<Tuple<string, string>> BuildDisplayedEdges()
        {
            var list = new List<Tuple<string, string>>();
            if (_graph == null) return list;
            foreach (var u in _displayed)
            {
                foreach (var v in _graph.References(u))
                    if (_displayed.Contains(v))
                        list.Add(Tuple.Create(u, v));
            }
            return list;
        }

        /// <summary> Gosterilen graf icin YONSUZ bitisiklik (analiz icin). </summary>
        private Dictionary<string, HashSet<string>> BuildUndirectedAdj(List<string> nodes)
        {
            var adj = nodes.ToDictionary(n => n, n => new HashSet<string>());
            foreach (var e in BuildDisplayedEdges())
            {
                adj[e.Item1].Add(e.Item2);
                adj[e.Item2].Add(e.Item1);
            }
            return adj;
        }

        // ================================================================
        //  CIZIM
        // ================================================================
        private void Redraw()
        {
            GraphCanvas.Children.Clear();
            if (_displayed.Count == 0) { UpdateViewInfo(); return; }

            // Eksik konumlari tamamla
            foreach (var n in _displayed)
                if (!_pos.ContainsKey(n))
                    _pos[n] = new NodePosition { X = CanvasW() / 2, Y = CanvasH() / 2 };

            bool detailed = _displayed.Count <= 150;
            double r = detailed ? R : 4;

            // 1) Kenarlar
            foreach (var e in BuildDisplayedEdges())
            {
                string u = e.Item1, v = e.Item2;
                Brush brush = ColEdge;
                double thick = detailed ? 1.6 : 0.4;
                if (_kcoreActive && _kcore.Contains(u) && _kcore.Contains(v))
                {
                    brush = ColEdgeKCore; thick = detailed ? 2.2 : 0.6;
                }
                else if (_lastAdded.Contains(u) || _lastAdded.Contains(v))
                {
                    brush = ColEdgeNew;
                }
                else if (_selectedId != null && u == _selectedId)
                {
                    brush = ColEdgeOut; thick = detailed ? 2.0 : 0.6; // seciliden cikan: mavi
                }
                else if (_selectedId != null && v == _selectedId)
                {
                    brush = ColEdgeIn; thick = detailed ? 2.0 : 0.6;  // seciliye gelen: yesil
                }
                DrawEdge(_pos[u].X, _pos[u].Y, _pos[v].X, _pos[v].Y, brush, thick, r, detailed);
            }

            // 2) Dugumler
            foreach (var id in _displayed)
            {
                var p = _pos[id];
                Brush fill = ColDefault;
                if (_kcoreActive && _kcore.Contains(id)) fill = ColKCore;
                else if (id == _selectedId) fill = ColSelected;
                else if (_lastAdded.Contains(id)) fill = ColNew;

                var ell = new Ellipse
                {
                    Width = r * 2, Height = r * 2,
                    Fill = fill,
                    Stroke = (id == _maxBetwId && _betweenness != null) ? ColBetwMax : Brushes.Black,
                    StrokeThickness = (id == _maxBetwId && _betweenness != null) ? 3 : 1,
                    Tag = id,
                    Cursor = Cursors.Hand
                };
                Canvas.SetLeft(ell, p.X - r);
                Canvas.SetTop(ell, p.Y - r);

                if (detailed)
                {
                    ell.ToolTip = BuildInfoCard(id);
                    ell.MouseLeftButtonDown += Node_MouseDown;
                }
                GraphCanvas.Children.Add(ell);

                // 3) Etiket
                if (detailed)
                {
                    var art = _graph.Articles[id];
                    var label = new TextBlock
                    {
                        Text = art.ShortLabel,
                        FontSize = 9,
                        Foreground = Brushes.Black,
                        IsHitTestVisible = false,
                        TextAlignment = TextAlignment.Center,
                        Width = r * 2
                    };
                    Canvas.SetLeft(label, p.X - r);
                    Canvas.SetTop(label, p.Y - 7);
                    GraphCanvas.Children.Add(label);
                }
            }

            UpdateViewInfo();
        }

        private void Node_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Ellipse el && el.Tag is string id)
            {
                Node_Click(id);
                e.Handled = true;
            }
        }

        private void DrawEdge(double x1, double y1, double x2, double y2,
                              Brush brush, double thickness, double r, bool arrow)
        {
            double dx = x2 - x1, dy = y2 - y1;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001) return;
            double ux = dx / len, uy = dy / len;

            // dugum sinirlarinda baslat/bitir
            double sx = x1 + ux * r, sy = y1 + uy * r;
            double ex = x2 - ux * r, ey = y2 - uy * r;

            var line = new Line
            {
                X1 = sx, Y1 = sy, X2 = ex, Y2 = ey,
                Stroke = brush, StrokeThickness = thickness,
                IsHitTestVisible = false
            };
            GraphCanvas.Children.Add(line);

            if (!arrow) return;

            // ok ucu
            double ah = 9, aw = 5;
            double bx = ex - ux * ah, by = ey - uy * ah;
            double px = -uy, py = ux; // dik vektor
            var poly = new Polygon
            {
                Fill = brush,
                IsHitTestVisible = false,
                Points = new PointCollection
                {
                    new Point(ex, ey),
                    new Point(bx + px * aw, by + py * aw),
                    new Point(bx - px * aw, by - py * aw)
                }
            };
            GraphCanvas.Children.Add(poly);
        }

        /// <summary> Hover bilgi karti: id, yazarlar, baslik, yil, atif sayisi. </summary>
        private UIElement BuildInfoCard(string id)
        {
            var a = _graph.Articles[id];
            var sp = new StackPanel { MaxWidth = 280 };
            sp.Children.Add(NewLine("id: " + a.Id, true));
            sp.Children.Add(NewLine("yazarlar: " + a.AuthorsText, false));
            sp.Children.Add(NewLine("başlık: " + (string.IsNullOrEmpty(a.Title) ? "-" : a.Title), false));
            sp.Children.Add(NewLine("yıl: " + (a.Year == 0 ? "-" : a.Year.ToString()), false));
            sp.Children.Add(NewLine("atıf sayısı: " + _graph.CitationCount(id), false));
            return sp;
        }

        private static TextBlock NewLine(string text, bool bold)
        {
            return new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
            };
        }

        // ================================================================
        //  PANEL GUNCELLEME
        // ================================================================
        private void UpdateSelectedInfo(string id)
        {
            if (_graph == null || !_graph.Articles.ContainsKey(id)) return;
            var a = _graph.Articles[id];
            SelId.Text = "ID: " + a.Id;
            SelAuthors.Text = "Yazarlar: " + a.AuthorsText;
            SelTitle.Text = "Başlık: " + (string.IsNullOrEmpty(a.Title) ? "-" : a.Title);
            SelYear.Text = "Yıl: " + (a.Year == 0 ? "-" : a.Year.ToString());
            SelCitation.Text = "Atıf Sayısı: " + _graph.CitationCount(id);
        }

        private void UpdateViewInfo()
        {
            ViewNodes.Text = "Düğüm: " + _displayed.Count;
            ViewEdges.Text = "Kenar: " + BuildDisplayedEdges().Count;
        }

        // ================================================================
        //  YARDIMCILAR
        // ================================================================
        private bool EnsureGraph()
        {
            if (_graph == null)
            {
                MessageBox.Show("Önce bir JSON dosyası yükleyin.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private bool EnsureDisplayed()
        {
            if (!EnsureGraph()) return false;
            if (_displayed.Count == 0)
            {
                MessageBox.Show("Önce bir makale ID'si ile h-index hesaplayıp graf oluşturun\n" +
                                "veya 'Tüm Grafı Çiz' deyin.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private double CanvasW()
        {
            double w = GraphCanvas.ActualWidth;
            return w > 50 ? w : 900;
        }

        private double CanvasH()
        {
            double h = GraphCanvas.ActualHeight;
            return h > 50 ? h : 740;
        }
    }
}
