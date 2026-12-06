using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace MinimalPlayer
{
    public class MainForm : Form
    {
        // ---------- Paleta ----------
        static readonly Color Bg = Color.FromArgb(18, 18, 28);
        static readonly Color Panel = Color.FromArgb(27, 27, 42);
        static readonly Color Muted = Color.FromArgb(150, 150, 178);

        static readonly Color[][] Accents = new[]
        {
            new[] { Color.FromArgb(124, 77, 255), Color.FromArgb(255, 64, 129) },
            new[] { Color.FromArgb(0, 200, 255),  Color.FromArgb(124, 77, 255) },
            new[] { Color.FromArgb(255, 153, 0),  Color.FromArgb(255, 64, 129) },
            new[] { Color.FromArgb(0, 230, 160),  Color.FromArgb(0, 150, 255) },
            new[] { Color.FromArgb(255, 214, 0),  Color.FromArgb(255, 100, 60) }
        };

        // Extensiones soportadas (todo lo que Windows / Media Foundation pueda decodificar)
        static readonly HashSet<string> Exts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp3", ".wav", ".wma", ".aac", ".m4a", ".mp4", ".flac", ".ogg", ".oga", ".opus",
            ".aiff", ".aif", ".aifc", ".ac3", ".amr", ".3gp", ".adts", ".mka", ".wv", ".mp2"
        };

        // ---------- Audio ----------
        readonly List<string> files = new List<string>();
        int index = -1;
        WaveOutEvent output;
        AudioFileReader reader;
        volatile float peak;
        bool shuffle, repeat;
        readonly Random rnd = new Random();

        // ---------- UI ----------
        DBPanel cover;
        Label lblApp, lblTitle, lblSub, lblCur, lblTotal, lblVol;
        Viz viz;
        SliderBar seek, vol;
        RoundButton btnPlay, btnPrev, btnNext, btnShuffle, btnRepeat;
        ListBox list;
        Button btnAdd, btnFolder, btnClear;
        Timer timer;
        Color accA = Accents[0][0], accB = Accents[0][1];

        public MainForm()
        {
            Text = "Minimal Player";
            ClientSize = new Size(400, 700);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            KeyPreview = true;
            AllowDrop = true;

            BuildUI();
            ApplyAccent(0);

            DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) => AddPaths((string[])e.Data.GetData(DataFormats.FileDrop));
            KeyDown += OnKey;
            FormClosing += (s, e) => CloseAudio();

            timer = new Timer { Interval = 33 };
            timer.Tick += OnTick;
            timer.Start();
        }

        Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle st, Color c, ContentAlignment al)
        {
            var l = new Label
            {
                Text = text, Left = x, Top = y, Width = w, Height = h,
                Font = new Font("Segoe UI", size, st), ForeColor = c, BackColor = Color.Transparent,
                TextAlign = al, AutoEllipsis = true
            };
            Controls.Add(l);
            return l;
        }

        Button MakeFlat(string text, int x, int y, int w)
        {
            var b = new Button
            {
                Text = text, Left = x, Top = y, Width = w, Height = 32,
                FlatStyle = FlatStyle.Flat, BackColor = Panel, ForeColor = Color.White,
                Cursor = Cursors.Hand, TabStop = false
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(44, 44, 68);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(60, 60, 90);
            Controls.Add(b);
            return b;
        }

        void BuildUI()
        {
            lblApp = MakeLabel("MINIMAL  PLAYER", 0, 12, 400, 22, 9f, FontStyle.Bold, Muted, ContentAlignment.MiddleCenter);

            // Portada circular que "late" con la musica
            cover = new DBPanel { Left = 100, Top = 44, Width = 200, Height = 200, BackColor = Color.Transparent };
            cover.Paint += PaintCover;
            Controls.Add(cover);

            lblTitle = MakeLabel("Arrastra musica aqui", 20, 252, 360, 30, 15f, FontStyle.Bold, Color.White, ContentAlignment.MiddleCenter);
            lblSub = MakeLabel("o usa  + Archivos  /  + Carpeta", 20, 282, 360, 20, 9f, FontStyle.Regular, Muted, ContentAlignment.MiddleCenter);

            viz = new Viz { Left = 30, Top = 312, Width = 340, Height = 44 };
            Controls.Add(viz);

            seek = new SliderBar { Left = 20, Top = 364, Width = 360 };
            seek.Committed += (s, e) =>
            {
                if (reader != null)
                    reader.CurrentTime = TimeSpan.FromSeconds(reader.TotalTime.TotalSeconds * seek.Value);
            };
            Controls.Add(seek);

            lblCur = MakeLabel("0:00", 20, 386, 80, 18, 8.5f, FontStyle.Regular, Muted, ContentAlignment.MiddleLeft);
            lblTotal = MakeLabel("0:00", 300, 386, 80, 18, 8.5f, FontStyle.Regular, Muted, ContentAlignment.MiddleRight);

            btnShuffle = new RoundButton(BtnKind.Shuffle) { Left = 24, Top = 420, Width = 44, Height = 44 };
            btnPrev = new RoundButton(BtnKind.Prev) { Left = 92, Top = 416, Width = 52, Height = 52 };
            btnPlay = new RoundButton(BtnKind.Play) { Left = 160, Top = 406, Width = 80, Height = 72, Filled = true };
            btnNext = new RoundButton(BtnKind.Next) { Left = 256, Top = 416, Width = 52, Height = 52 };
            btnRepeat = new RoundButton(BtnKind.Repeat) { Left = 332, Top = 420, Width = 44, Height = 44 };
            foreach (var b in new[] { btnShuffle, btnPrev, btnPlay, btnNext, btnRepeat }) Controls.Add(b);

            btnPlay.Click += (s, e) => TogglePlay();
            btnNext.Click += (s, e) => NextTrack(false);
            btnPrev.Click += (s, e) => PrevTrack();
            btnShuffle.Click += (s, e) => { shuffle = !shuffle; btnShuffle.Active = shuffle; btnShuffle.Invalidate(); };
            btnRepeat.Click += (s, e) => { repeat = !repeat; btnRepeat.Active = repeat; btnRepeat.Invalidate(); };

            lblVol = MakeLabel("VOL", 24, 494, 36, 20, 8f, FontStyle.Bold, Muted, ContentAlignment.MiddleLeft);
            vol = new SliderBar { Left = 60, Top = 493, Width = 316, Value = 0.7 };
            vol.Changing += (s, e) => { if (reader != null) reader.Volume = (float)vol.Value; };
            Controls.Add(vol);

            list = new ListBox
            {
                Left = 20, Top = 528, Width = 360, Height = 118,
                BorderStyle = BorderStyle.None, BackColor = Panel, ForeColor = Color.White,
                DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 26, IntegralHeight = false, TabStop = false
            };
            list.DrawItem += DrawListItem;
            list.MouseDoubleClick += (s, e) =>
            {
                int i = list.IndexFromPoint(e.Location);
                if (i >= 0) LoadAndPlay(i);
            };
            list.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete && list.SelectedIndex >= 0) { RemoveAt(list.SelectedIndex); e.Handled = true; }
            };
            Controls.Add(list);

            btnAdd = MakeFlat("+ Archivos", 20, 656, 112);
            btnFolder = MakeFlat("+ Carpeta", 144, 656, 112);
            btnClear = MakeFlat("Limpiar", 268, 656, 112);
            btnAdd.Click += (s, e) => PickFiles();
            btnFolder.Click += (s, e) => PickFolder();
            btnClear.Click += (s, e) => ClearAll();
        }

        // ---------- Dibujo ----------
        void PaintCover(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            float p = peak;
            float grow = p * 10f;
            // halo
            using (var b = new SolidBrush(Color.FromArgb((int)(30 + p * 70), accA)))
                g.FillEllipse(b, 6 - grow, 6 - grow, 188 + grow * 2, 188 + grow * 2);
            // disco
            var r = new RectangleF(20, 20, 160, 160);
            using (var b = new LinearGradientBrush(r, accA, accB, 45f))
                g.FillEllipse(b, r);
            // anillo interior
            using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 2f))
                g.DrawEllipse(pen, 50, 50, 100, 100);
            using (var b = new SolidBrush(Bg))
                g.FillEllipse(b, 88, 88, 24, 24);
            using (var f = new Font("Segoe UI Symbol", 30f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString("\u266A", f, b, new RectangleF(100 - 15, 38, 30, 30), sf);
        }

        void DrawListItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool cur = e.Index == index;
            bool sel = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(sel ? Color.FromArgb(42, 42, 64) : Panel))
                e.Graphics.FillRectangle(b, e.Bounds);
            if (cur)
                using (var b = new SolidBrush(accA))
                    e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y + 4, 3, e.Bounds.Height - 8);

            string name = Path.GetFileNameWithoutExtension(files[e.Index]);
            var rect = new Rectangle(e.Bounds.X + 12, e.Bounds.Y, e.Bounds.Width - 18, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, name, Font, rect, cur ? accA : Color.FromArgb(205, 205, 220),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void ApplyAccent(int i)
        {
            var a = Accents[Math.Abs(i) % Accents.Length];
            accA = a[0]; accB = a[1];
            seek.A = vol.A = viz.A = btnPlay.A = btnShuffle.A = btnRepeat.A = accA;
            seek.B = vol.B = viz.B = btnPlay.B = accB;
            seek.Invalidate(); vol.Invalidate(); viz.Invalidate(); btnPlay.Invalidate();
            btnShuffle.Invalidate(); btnRepeat.Invalidate(); cover.Invalidate(); list.Invalidate();
        }

        // ---------- Temporizador (progreso + visualizador) ----------
        void OnTick(object sender, EventArgs e)
        {
            if (reader != null)
            {
                try
                {
                    var pos = reader.CurrentTime;
                    var tot = reader.TotalTime;
                    if (!seek.Dragging && tot.TotalSeconds > 0) seek.Value = pos.TotalSeconds / tot.TotalSeconds;
                    lblCur.Text = Fmt(seek.Dragging ? TimeSpan.FromSeconds(tot.TotalSeconds * seek.Value) : pos);
                    lblTotal.Text = Fmt(tot);
                }
                catch { }
            }

            bool playing = output != null && output.PlaybackState == PlaybackState.Playing;
            var bars = viz.Bars;
            for (int i = 0; i < bars.Length - 1; i++) bars[i] = bars[i + 1];
            float v = playing ? Math.Min(1f, peak * 1.5f) : 0f;
            bars[bars.Length - 1] = bars[bars.Length - 2] * 0.45f + v * 0.55f;
            peak *= 0.80f;
            viz.Invalidate();
            cover.Invalidate();
        }

        static string Fmt(TimeSpan t)
        {
            return ((int)t.TotalMinutes) + ":" + t.Seconds.ToString("00");
        }

        // ---------- Reproduccion ----------
        void LoadAndPlay(int i)
        {
            if (i < 0 || i >= files.Count) return;
            CloseAudio();
            index = i;
            ApplyAccent(i);
            string path = files[i];
            try
            {
                // AudioFileReader decodifica wav/mp3/aiff y, para el resto
                // (aac, m4a, wma, flac, ogg, opus...), usa Media Foundation de Windows.
                reader = new AudioFileReader(path);
                reader.Volume = (float)vol.Value;

                var meter = new MeteringSampleProvider(reader, Math.Max(1, reader.WaveFormat.SampleRate / 25));
                meter.StreamVolume += (s, a) =>
                {
                    float m = 0;
                    foreach (var x in a.MaxSampleValues) if (x > m) m = x;
                    peak = m;
                };

                output = new WaveOutEvent();
                output.PlaybackStopped += OnStopped;
                output.Init(meter);
                output.Play();

                lblTitle.Text = Path.GetFileNameWithoutExtension(path);
                lblSub.Text = "Pista " + (i + 1) + " de " + files.Count + "  \u00B7  " +
                              Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
                btnPlay.Kind = BtnKind.Pause;
            }
            catch (Exception)
            {
                CloseAudio();
                lblTitle.Text = Path.GetFileNameWithoutExtension(path);
                lblSub.Text = "No se pudo reproducir este formato en tu Windows";
                btnPlay.Kind = BtnKind.Play;
            }
            list.SelectedIndex = index;
            list.Invalidate();
        }

        void OnStopped(object sender, StoppedEventArgs e)
        {
            // Solo llega al terminar la pista (o por error): pasar a la siguiente
            NextTrack(true);
        }

        void CloseAudio()
        {
            if (output != null)
            {
                output.PlaybackStopped -= OnStopped;
                try { output.Stop(); } catch { }
                output.Dispose();
                output = null;
            }
            if (reader != null) { reader.Dispose(); reader = null; }
            peak = 0;
        }

        void TogglePlay()
        {
            if (output == null)
            {
                if (files.Count > 0) LoadAndPlay(index < 0 ? 0 : index);
                return;
            }
            if (output.PlaybackState == PlaybackState.Playing)
            {
                output.Pause();
                btnPlay.Kind = BtnKind.Play;
            }
            else
            {
                output.Play();
                btnPlay.Kind = BtnKind.Pause;
            }
        }

        void NextTrack(bool auto)
        {
            if (files.Count == 0) return;
            int n;
            if (shuffle && files.Count > 1)
            {
                do { n = rnd.Next(files.Count); } while (n == index);
            }
            else n = index + 1;

            if (n >= files.Count)
            {
                if (repeat || !auto) n = 0;
                else
                {
                    CloseAudio();
                    btnPlay.Kind = BtnKind.Play;
                    seek.Value = 0; lblCur.Text = "0:00";
                    return;
                }
            }
            LoadAndPlay(n);
        }

        void PrevTrack()
        {
            if (files.Count == 0) return;
            if (reader != null && reader.CurrentTime.TotalSeconds > 3)
            {
                reader.CurrentTime = TimeSpan.Zero;
                return;
            }
            int n = index - 1;
            if (n < 0) n = files.Count - 1;
            LoadAndPlay(n);
        }

        // ---------- Lista ----------
        void PickFiles()
        {
            using (var d = new OpenFileDialog())
            {
                d.Multiselect = true;
                d.Title = "Elige tu musica";
                d.Filter = "Audio|*.mp3;*.wav;*.wma;*.aac;*.m4a;*.mp4;*.flac;*.ogg;*.oga;*.opus;*.aiff;*.aif;*.aifc;*.ac3;*.amr;*.3gp;*.adts;*.mka;*.wv;*.mp2|Todos los archivos|*.*";
                if (d.ShowDialog(this) == DialogResult.OK) AddPaths(d.FileNames);
            }
        }

        void PickFolder()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Elige una carpeta con musica";
                if (d.ShowDialog(this) == DialogResult.OK) AddPaths(new[] { d.SelectedPath });
            }
        }

        void AddPaths(IEnumerable<string> paths)
        {
            bool wasEmpty = files.Count == 0;
            var found = new List<string>();
            foreach (var p in paths)
            {
                try
                {
                    if (Directory.Exists(p))
                        found.AddRange(Directory.EnumerateFiles(p, "*.*", SearchOption.AllDirectories)
                                                .Where(f => Exts.Contains(Path.GetExtension(f))).OrderBy(f => f));
                    else if (File.Exists(p) && Exts.Contains(Path.GetExtension(p)))
                        found.Add(p);
                }
                catch { /* carpeta sin permisos */ }
            }
            foreach (var f in found)
            {
                files.Add(f);
                list.Items.Add(Path.GetFileNameWithoutExtension(f));
            }
            if (wasEmpty && files.Count > 0) LoadAndPlay(0);
        }

        void RemoveAt(int i)
        {
            if (i == index) { CloseAudio(); index = -1; btnPlay.Kind = BtnKind.Play; lblTitle.Text = "Arrastra musica aqui"; lblSub.Text = ""; }
            else if (i < index) index--;
            files.RemoveAt(i);
            list.Items.RemoveAt(i);
            list.Invalidate();
        }

        void ClearAll()
        {
            CloseAudio();
            files.Clear(); list.Items.Clear(); index = -1;
            btnPlay.Kind = BtnKind.Play;
            lblTitle.Text = "Arrastra musica aqui";
            lblSub.Text = "o usa  + Archivos  /  + Carpeta";
            seek.Value = 0; lblCur.Text = lblTotal.Text = "0:00";
        }

        // ---------- Teclado ----------
        void OnKey(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Space: TogglePlay(); e.Handled = true; break;
                case Keys.Right:
                    if (reader != null) reader.CurrentTime = Min(reader.CurrentTime + TimeSpan.FromSeconds(5), reader.TotalTime);
                    e.Handled = true; break;
                case Keys.Left:
                    if (reader != null) reader.CurrentTime = Max(reader.CurrentTime - TimeSpan.FromSeconds(5), TimeSpan.Zero);
                    e.Handled = true; break;
                case Keys.Up: vol.Value = vol.Value + 0.05; if (reader != null) reader.Volume = (float)vol.Value; e.Handled = true; break;
                case Keys.Down: vol.Value = vol.Value - 0.05; if (reader != null) reader.Volume = (float)vol.Value; e.Handled = true; break;
                case Keys.N: NextTrack(false); break;
                case Keys.P: PrevTrack(); break;
            }
        }

        static TimeSpan Min(TimeSpan a, TimeSpan b) { return a < b ? a : b; }
        static TimeSpan Max(TimeSpan a, TimeSpan b) { return a > b ? a : b; }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // MainForm
            // 
            this.ClientSize = new System.Drawing.Size(284, 261);
            this.Name = "MainForm";
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.ResumeLayout(false);

        }

        private void MainForm_Load(object sender, EventArgs e)
        {

        }
    }
}
