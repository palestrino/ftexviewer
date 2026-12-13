using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FtexViewer
{
    public enum ViewerBackground { Checker, Black, White }

    /// <summary>
    /// Área de visualização com rolagem, zoom (roda do mouse), pan por arrastar
    /// e fundo xadrez para ver transparência. Desenha a imagem com vizinho mais
    /// próximo ao ampliar (pixel perfeito) e bicúbico ao reduzir.
    /// </summary>
    public sealed class ImageViewer : Panel
    {
        private Bitmap _image;
        private float _zoom = 1f;
        private bool _fit = true;
        private ViewerBackground _background = ViewerBackground.Checker;
        private Point _dragStart;
        private Point _scrollStart;
        private bool _dragging;

        private static readonly float[] ZoomLevels =
            { 0.1f, 0.2f, 0.25f, 0.33f, 0.5f, 0.67f, 0.75f, 1f, 1.5f, 2f, 3f, 4f, 6f, 8f, 12f, 16f };

        public Bitmap Image
        {
            get { return _image; }
        }

        public float Zoom
        {
            get { return _zoom; }
        }

        public bool Fit
        {
            get { return _fit; }
        }

        public ViewerBackground Background
        {
            get { return _background; }
            set { _background = value; Invalidate(); }
        }

        public event EventHandler ZoomChanged;

        public ImageViewer()
        {
            AutoScroll = true;
            BackColor = Color.FromArgb(32, 32, 36);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
        }

        public void SetImage(Bitmap bitmap)
        {
            _image = bitmap;
            if (_fit) ComputeFitZoom();
            UpdateScrollSize();
            Invalidate();
        }

        public void SetFit(bool fit)
        {
            _fit = fit;
            if (_image == null) return;
            if (fit) ComputeFitZoom();
            UpdateScrollSize();
            Invalidate();
            OnZoomChanged();
        }

        public void SetZoom(float zoom)
        {
            _fit = false;
            _zoom = Math.Max(0.05f, Math.Min(32f, zoom));
            UpdateScrollSize();
            Invalidate();
            OnZoomChanged();
        }

        public void ZoomStep(bool zoomIn)
        {
            if (_image == null) return;
            float target = _zoom;
            if (zoomIn)
            {
                foreach (float z in ZoomLevels)
                    if (z > _zoom * 1.01f) { target = z; break; }
                if (target == _zoom) target = _zoom * 1.25f;
            }
            else
            {
                for (int i = ZoomLevels.Length - 1; i >= 0; i--)
                    if (ZoomLevels[i] < _zoom * 0.99f) { target = ZoomLevels[i]; break; }
                if (target == _zoom) target = _zoom / 1.25f;
            }
            ZoomAroundCenter(target);
        }

        public void ZoomAroundCenter(float newZoom)
        {
            if (_image == null) return;
            // Mantém o centro da vista no mesmo ponto da imagem.
            Point center = new Point(ClientSize.Width / 2, ClientSize.Height / 2);
            PointF imgPoint = ClientToImage(center);
            SetZoom(newZoom);
            ScrollToImagePoint(imgPoint, center);
        }

        private PointF ClientToImage(Point client)
        {
            Size disp = DisplaySize;
            int ox = Math.Max(0, (ClientSize.Width - disp.Width) / 2);
            int oy = Math.Max(0, (ClientSize.Height - disp.Height) / 2);
            float x = (client.X - AutoScrollPosition.X - ox) / _zoom;
            float y = (client.Y - AutoScrollPosition.Y - oy) / _zoom;
            return new PointF(x, y);
        }

        private void ScrollToImagePoint(PointF imgPoint, Point client)
        {
            Size disp = DisplaySize;
            int ox = Math.Max(0, (ClientSize.Width - disp.Width) / 2);
            int oy = Math.Max(0, (ClientSize.Height - disp.Height) / 2);
            int sx = (int)(imgPoint.X * _zoom + ox - client.X);
            int sy = (int)(imgPoint.Y * _zoom + oy - client.Y);
            AutoScrollPosition = new Point(Math.Max(0, sx), Math.Max(0, sy));
        }

        private Size DisplaySize
        {
            get
            {
                if (_image == null) return Size.Empty;
                return new Size(
                    Math.Max(1, (int)Math.Round(_image.Width * _zoom)),
                    Math.Max(1, (int)Math.Round(_image.Height * _zoom)));
            }
        }

        private void ComputeFitZoom()
        {
            if (_image == null || ClientSize.Width < 10 || ClientSize.Height < 10) return;
            float zx = (float)(ClientSize.Width - 4) / _image.Width;
            float zy = (float)(ClientSize.Height - 4) / _image.Height;
            _zoom = Math.Max(0.05f, Math.Min(zx, zy));
        }

        private void UpdateScrollSize()
        {
            AutoScrollMinSize = DisplaySize;
        }

        private void OnZoomChanged()
        {
            if (ZoomChanged != null) ZoomChanged(this, EventArgs.Empty);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_fit && _image != null)
            {
                ComputeFitZoom();
                UpdateScrollSize();
                Invalidate();
                OnZoomChanged();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (_image != null)
            {
                ZoomAroundCenter(_zoom * (e.Delta > 0 ? 1.25f : 0.8f));
                ((HandledMouseEventArgs)e).Handled = true;
            }
            base.OnMouseWheel(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Middle)
            {
                _dragging = true;
                _dragStart = e.Location;
                _scrollStart = new Point(-AutoScrollPosition.X, -AutoScrollPosition.Y);
                Cursor = Cursors.SizeAll;
                Focus();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                int sx = _scrollStart.X - (e.X - _dragStart.X);
                int sy = _scrollStart.Y - (e.Y - _dragStart.Y);
                AutoScrollPosition = new Point(Math.Max(0, sx), Math.Max(0, sy));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Cursor = Cursors.Default;
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (_image != null) SetFit(!_fit);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            if (_image == null)
            {
                using (var brush = new SolidBrush(Color.FromArgb(64, 64, 70)))
                using (var font = new Font("Segoe UI", 11f))
                {
                    string text = "Arraste um arquivo .ftex, .ftc, .ftu ou .dds para cá,\r\n" +
                                  "ou use Arquivo > Abrir...";
                    SizeF size = g.MeasureString(text, font);
                    g.DrawString(text, font, brush,
                        (ClientSize.Width - size.Width) / 2,
                        (ClientSize.Height - size.Height) / 2);
                }
                return;
            }

            Size disp = DisplaySize;
            int ox = Math.Max(0, (ClientSize.Width - disp.Width) / 2) + AutoScrollPosition.X;
            int oy = Math.Max(0, (ClientSize.Height - disp.Height) / 2) + AutoScrollPosition.Y;
            var rect = new Rectangle(ox, oy, disp.Width, disp.Height);

            switch (_background)
            {
                case ViewerBackground.Checker:
                    DrawChecker(g, rect);
                    break;
                case ViewerBackground.Black:
                    g.FillRectangle(Brushes.Black, rect);
                    break;
                default:
                    g.FillRectangle(Brushes.White, rect);
                    break;
            }

            g.InterpolationMode = _zoom >= 1f
                ? InterpolationMode.NearestNeighbor
                : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(_image, rect);
            g.DrawRectangle(Pens.DimGray, rect);
        }

        private static void DrawChecker(Graphics g, Rectangle rect)
        {
            const int tile = 16;
            using (var light = new SolidBrush(Color.FromArgb(200, 200, 200)))
            using (var dark = new SolidBrush(Color.FromArgb(140, 140, 140)))
            {
                g.FillRectangle(dark, rect);
                for (int y = rect.Top; y < rect.Bottom; y += tile)
                    for (int x = rect.Left; x < rect.Right; x += tile)
                    {
                        bool even = ((x - rect.Left) / tile + (y - rect.Top) / tile) % 2 == 0;
                        int w = Math.Min(tile, rect.Right - x);
                        int h = Math.Min(tile, rect.Bottom - y);
                        g.FillRectangle(even ? light : dark, x, y, w, h);
                    }
            }
        }
    }
}
