using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace OreNoYomeKoreanPatcher
{
    // 배포 페이지(https://rnrmfdlapdlf.github.io/xbox360-orenoyome-kr/)와 같은 느낌의 색과 글꼴.
    // 분홍 바탕 + 흰 상단 막대와 레이스 + 금색 액자 카드 + 금색 게임 버튼 + 갈색·와인색 글씨.
    // 페이지는 게임 UI 텍스처를 쓰지만, 패처는 게임 데이터를 넣지 않으므로 같은 모양을 코드로 그린다.
    internal static class UiTheme
    {
        // 페이지 :root 변수
        public static readonly Color Brown = Color.FromArgb(0x6b, 0x35, 0x27);      // --brown
        public static readonly Color BrownSoft = Color.FromArgb(0x8a, 0x5a, 0x48);  // --brown-soft
        public static readonly Color Wine = Color.FromArgb(0x8e, 0x2b, 0x33);       // --wine
        public static readonly Color Gold = Color.FromArgb(0xe9, 0xa9, 0x3c);       // --gold
        public static readonly Color Cream = Color.FromArgb(0xff, 0xfa, 0xf3);      // --cream

        public static readonly Color PageBackground = Color.FromArgb(0xff, 0xe6, 0xee);   // body 배경
        public static readonly Color TopBarBackground = Color.White;
        public static readonly Color CardBackground = Cream;
        public static readonly Color Text = Brown;
        public static readonly Color SubText = BrownSoft;
        public static readonly Color Heading = Wine;
        public static readonly Color Brand = Wine;
        public static readonly Color Accent = Color.FromArgb(0xff, 0x7f, 0xa8);           // 포커스 테두리 분홍
        public static readonly Color Ready = Color.FromArgb(78, 138, 42);
        public static readonly Color Missing = Color.FromArgb(224, 70, 95);

        // 금색 버튼(btn-gold)·액자(frame-gold)에서 뽑은 색
        public static readonly Color GoldOutline = Color.FromArgb(182, 89, 14);
        public static readonly Color GoldTop = Color.FromArgb(252, 222, 150);
        public static readonly Color GoldMiddle = Color.FromArgb(243, 197, 101);
        public static readonly Color GoldBottom = Color.FromArgb(241, 183, 64);
        public static readonly Color GoldHighlight = Color.FromArgb(255, 238, 196);
        public static readonly Color CapTop = Color.FromArgb(214, 140, 66);
        public static readonly Color CapBottom = Color.FromArgb(160, 78, 24);
        public static readonly Color Ornament = Color.FromArgb(95, 37, 16);
        public static readonly Color FrameDark = Color.FromArgb(150, 88, 30);
        public static readonly Color FrameLight = Color.FromArgb(255, 231, 176);
        public static readonly Color CardShadow = Color.FromArgb(244, 196, 210);
        public static readonly Color DropZoneBackground = Color.FromArgb(255, 244, 247);
        public static readonly Color ProgressTop = Color.FromArgb(255, 170, 196);
        public static readonly Color ProgressBottom = Color.FromArgb(240, 100, 143);

        private static PrivateFontCollection titleFonts;

        // 배포 페이지 제목 글꼴(경기천년제목)과 같은 Assets\Fonts\title_Medium.ttf를 쓴다.
        public static void LoadTitleFont(string fontPath)
        {
            if (titleFonts != null || !File.Exists(fontPath))
            {
                return;
            }

            try
            {
                PrivateFontCollection fonts = new PrivateFontCollection();
                fonts.AddFontFile(fontPath);
                if (fonts.Families.Length > 0)
                {
                    titleFonts = fonts;
                }
            }
            catch
            {
                titleFonts = null;
            }
        }

        public static Font TitleFont(float size)
        {
            if (titleFonts != null)
            {
                return new Font(titleFonts.Families[0], size, FontStyle.Regular, GraphicsUnit.Point);
            }

            return new Font("Malgun Gothic", size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            float diameter = Math.Min(radius * 2F, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();
            if (diameter <= 0F)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180F, 90F);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270F, 90F);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0F, 90F);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90F, 90F);
            path.CloseFigure();
            return path;
        }

        // 제목 글꼴은 힌팅을 쓰면 획이 깨져 보여서, 격자 맞춤 없이 부드럽게만 그린다.
        public static void PrepareGraphics(Graphics graphics)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static Color Mix(Color from, Color to, float amount)
        {
            return Color.FromArgb(
                (int)(from.R + (to.R - from.R) * amount),
                (int)(from.G + (to.G - from.G) * amount),
                (int)(from.B + (to.B - from.B) * amount));
        }

        public static Color Gray(Color color)
        {
            int l = (color.R * 30 + color.G * 59 + color.B * 11) / 100;
            return Mix(color, Color.FromArgb(l, l, l), 0.75F);
        }

        // 게임 금색 버튼: 양 끝은 갈색 장식 칸 + 꽃무늬, 가운데는 금색, 테두리는 짙은 주황 갈색.
        // 글자는 가운데 칸(반환값)에 쓴다.
        public static RectangleF DrawGoldCapsule(Graphics g, RectangleF body, bool enabled, float brighten)
        {
            float radius = Math.Min(10F, body.Height / 3.2F);
            float cap = Math.Min(body.Height * 0.58F, body.Width / 6F);

            Func<Color, Color> tone = delegate(Color c)
            {
                if (!enabled)
                {
                    return Gray(c);
                }

                return brighten > 0F ? Mix(c, Color.White, brighten) : c;
            };

            using (GraphicsPath outer = RoundedRectangle(body, radius))
            {
                // 금색 바탕
                using (LinearGradientBrush fill = new LinearGradientBrush(body, tone(GoldTop), tone(GoldBottom), LinearGradientMode.Vertical))
                {
                    ColorBlend blend = new ColorBlend(3);
                    blend.Colors = new[] { tone(GoldTop), tone(GoldMiddle), tone(GoldBottom) };
                    blend.Positions = new[] { 0F, 0.45F, 1F };
                    fill.InterpolationColors = blend;
                    g.FillPath(fill, outer);
                }

                // 양 끝 장식 칸
                Region old = g.Clip;
                g.SetClip(outer, CombineMode.Intersect);
                RectangleF left = new RectangleF(body.Left, body.Top, cap, body.Height);
                RectangleF right = new RectangleF(body.Right - cap, body.Top, cap, body.Height);
                using (LinearGradientBrush capFill = new LinearGradientBrush(body, tone(CapTop), tone(CapBottom), LinearGradientMode.Vertical))
                {
                    g.FillRectangle(capFill, left);
                    g.FillRectangle(capFill, right);
                }

                using (Pen seam = new Pen(tone(GoldOutline), 1.5F))
                {
                    g.DrawLine(seam, left.Right, body.Top, left.Right, body.Bottom);
                    g.DrawLine(seam, right.Left, body.Top, right.Left, body.Bottom);
                }

                // 금색 칸 윗부분의 빛
                using (Pen shine = new Pen(Color.FromArgb(enabled ? 170 : 90, tone(GoldHighlight)), 2F))
                {
                    float y = body.Top + 3.5F;
                    g.DrawLine(shine, left.Right + 4F, y, right.Left - 4F, y);
                }

                g.Clip = old;

                DrawFlower(g, new PointF(left.Left + cap / 2F + 1F, body.Top + body.Height / 2F), Math.Min(cap * 0.36F, body.Height * 0.2F), tone(Ornament), tone(Cream));
                DrawFlower(g, new PointF(right.Left + cap / 2F - 1F, body.Top + body.Height / 2F), Math.Min(cap * 0.36F, body.Height * 0.2F), tone(Ornament), tone(Cream));

                using (Pen border = new Pen(tone(GoldOutline), 2.5F))
                {
                    g.DrawPath(border, outer);
                }
            }

            return new RectangleF(body.Left + cap, body.Top, body.Width - cap * 2F, body.Height);
        }

        // 다섯 잎 꽃 장식.
        public static void DrawFlower(Graphics g, PointF center, float radius, Color petal, Color heart)
        {
            float petalRadius = radius * 0.48F;
            using (SolidBrush petals = new SolidBrush(petal))
            {
                for (int i = 0; i < 5; i++)
                {
                    double angle = -Math.PI / 2 + i * 2 * Math.PI / 5;
                    float x = center.X + (float)Math.Cos(angle) * radius * 0.55F;
                    float y = center.Y + (float)Math.Sin(angle) * radius * 0.55F;
                    g.FillEllipse(petals, x - petalRadius, y - petalRadius, petalRadius * 2F, petalRadius * 2F);
                }
            }

            using (SolidBrush middle = new SolidBrush(heart))
            {
                float r = radius * 0.28F;
                g.FillEllipse(middle, center.X - r, center.Y - r, r * 2F, r * 2F);
            }
        }

        // 상단 막대 아래쪽의 흰 레이스(배포 페이지의 lace-white).
        public static void DrawLaceEdge(Graphics g, Rectangle band, Color below)
        {
            PrepareGraphics(g);
            using (SolidBrush page = new SolidBrush(below))
            {
                g.FillRectangle(page, band);
            }

            const float step = 14F;
            float radius = step / 2F;
            using (SolidBrush lace = new SolidBrush(Color.White))
            using (SolidBrush hole = new SolidBrush(Mix(below, Color.White, 0.35F)))
            using (Pen thread = new Pen(Color.FromArgb(240, 200, 214), 1F))
            {
                g.FillRectangle(lace, band.Left, band.Top, band.Width, band.Height / 2F);
                for (float x = band.Left; x < band.Right + step; x += step)
                {
                    g.FillEllipse(lace, x, band.Top, step, band.Height - 1F);
                    g.FillEllipse(hole, x + radius - 1.8F, band.Top + band.Height / 2F - 2F, 3.6F, 3.6F);
                }

                g.DrawLine(thread, band.Left, band.Top + 1.5F, band.Right, band.Top + 1.5F);
            }
        }
    }

    // 크림색 바탕 + 금색 액자 테두리 + 아래 분홍 그림자가 있는 카드 (배포 페이지 frame-gold).
    internal sealed class CardPanel : Panel
    {
        private const float Radius = 10F;
        private const int ShadowDepth = 5;

        public CardPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = UiTheme.CardBackground;
            Padding = new Padding(16, 14, 16, 16 + ShadowDepth);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color outside = Parent != null ? Parent.BackColor : UiTheme.PageBackground;
            e.Graphics.Clear(outside);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF card = new RectangleF(1F, 1F, Width - 3F, Height - 3F - ShadowDepth);
            RectangleF shadow = card;
            shadow.Offset(0F, ShadowDepth);

            using (GraphicsPath shadowPath = UiTheme.RoundedRectangle(shadow, Radius))
            using (SolidBrush shadowBrush = new SolidBrush(UiTheme.CardShadow))
            {
                e.Graphics.FillPath(shadowBrush, shadowPath);
            }

            // 바깥 짙은 선 → 금색 띠 → 안쪽 밝은 선 → 크림 바탕
            using (GraphicsPath outer = UiTheme.RoundedRectangle(card, Radius))
            using (LinearGradientBrush band = new LinearGradientBrush(card, UiTheme.FrameLight, UiTheme.Gold, LinearGradientMode.Vertical))
            using (Pen dark = new Pen(UiTheme.FrameDark, 1.5F))
            {
                e.Graphics.FillPath(band, outer);
                e.Graphics.DrawPath(dark, outer);
            }

            RectangleF inner = RectangleF.Inflate(card, -5F, -5F);
            using (GraphicsPath innerPath = UiTheme.RoundedRectangle(inner, Radius - 4F))
            using (SolidBrush fill = new SolidBrush(UiTheme.CardBackground))
            using (Pen line = new Pen(UiTheme.FrameDark, 1F))
            {
                e.Graphics.FillPath(fill, innerPath);
                e.Graphics.DrawPath(line, innerPath);
            }
        }
    }

    // 상단 막대 왼쪽의 아이콘 + "나의 신부 한글패치" + 버전 (배포 페이지 logo-mini).
    internal sealed class BrandTitle : Control
    {
        private readonly Image icon;
        private readonly Font versionFont;

        public BrandTitle(string title, string version, Image icon)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = title;
            Version = version;
            this.icon = icon;
            Font = UiTheme.TitleFont(17F);
            versionFont = UiTheme.TitleFont(10.5F);
            ForeColor = UiTheme.Brand;
        }

        public string Version { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                versionFont.Dispose();
                if (icon != null)
                {
                    icon.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            float x = 0F;
            if (icon != null)
            {
                float iconHeight = 32F;
                float iconWidth = iconHeight * icon.Width / icon.Height;
                e.Graphics.DrawImage(icon, new RectangleF(x, (Height - iconHeight) / 2F, iconWidth, iconHeight));
                x += iconWidth + 10F;
            }

            SizeF titleSize = e.Graphics.MeasureString(Text, Font);
            float titleTop = (Height - titleSize.Height) / 2F;
            using (SolidBrush titleBrush = new SolidBrush(ForeColor))
            {
                e.Graphics.DrawString(Text, Font, titleBrush, x, titleTop);
            }

            if (!String.IsNullOrEmpty(Version))
            {
                // 버전은 제목 글자 아래쪽 줄에 맞춰 작게 붙인다.
                SizeF versionSize = e.Graphics.MeasureString(Version, versionFont);
                float versionTop = titleTop + titleSize.Height - versionSize.Height - 3F;
                using (SolidBrush versionBrush = new SolidBrush(UiTheme.BrownSoft))
                {
                    e.Graphics.DrawString(Version, versionFont, versionBrush, x + titleSize.Width + 2F, versionTop);
                }
            }
        }
    }

    // 옵션 카드 안의 소제목. 첫 소제목이 아니면 위에 구분선을 긋는다.
    internal sealed class SectionLabel : Control
    {
        public const int DividerSpace = 14;

        public SectionLabel(string text, bool drawDivider)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = text;
            DrawDivider = drawDivider;
            Font = UiTheme.TitleFont(11.5F);
            ForeColor = UiTheme.Heading;
            BackColor = UiTheme.CardBackground;
        }

        public bool DrawDivider { get; private set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            float textTop = 0F;
            if (DrawDivider)
            {
                float lineY = DividerSpace / 2F;
                using (Pen divider = new Pen(UiTheme.Mix(UiTheme.Gold, UiTheme.Cream, 0.45F), 2F))
                {
                    divider.DashStyle = DashStyle.Dot;
                    e.Graphics.DrawLine(divider, 0F, lineY, Width, lineY);
                }
                textTop = DividerSpace;
            }

            RectangleF textBounds = new RectangleF(0F, textTop, Width, Height - textTop);
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush brush = new SolidBrush(ForeColor))
            {
                format.Alignment = StringAlignment.Near;
                e.Graphics.DrawString(Text, Font, brush, textBounds, format);
            }
        }
    }

    // 카드 머리에 붙는 금색 이름판 (배포 페이지 nameplate).
    internal sealed class PillLabel : Control
    {
        public PillLabel(string text)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = text;
            Font = UiTheme.TitleFont(12F);
            ForeColor = UiTheme.Brown;
            BackColor = UiTheme.CardBackground;
            Height = 36;
            Dock = DockStyle.Top;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF bounds = new RectangleF(1F, 1F, Width - 3F, Height - 3F);
            RectangleF textBounds = UiTheme.DrawGoldCapsule(e.Graphics, bounds, true, 0F);
            using (StringFormat format = CreateCenteredFormat())
            using (SolidBrush textBrush = new SolidBrush(ForeColor))
            {
                e.Graphics.DrawString(Text, Font, textBrush, textBounds, format);
            }
        }

        internal static StringFormat CreateCenteredFormat()
        {
            StringFormat format = new StringFormat();
            format.Alignment = StringAlignment.Center;
            format.LineAlignment = StringAlignment.Center;
            format.Trimming = StringTrimming.EllipsisCharacter;
            format.FormatFlags = StringFormatFlags.NoWrap;
            return format;
        }
    }

    internal enum XboxButtonBadge
    {
        A,
        B,
        X,
        Y
    }

    // 게임 금색 버튼 + 엑스박스 컨트롤러 버튼 배지 (배포 페이지 btn-gold, btn-b).
    internal sealed class XboxButton : Control
    {
        private bool hovering;
        private bool pressing;

        public XboxButton(string text, XboxButtonBadge badge, float fontSize)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.Selectable, true);
            Text = text;
            Badge = badge;
            Font = UiTheme.TitleFont(fontSize);
            ForeColor = UiTheme.Brown;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public XboxButtonBadge Badge { get; set; }

        // true: 배지 + 흰 테두리 글자만 그린다 (배포 페이지 상단의 "B 다른 게임 보기" 같은 안내 버튼).
        public bool Plain { get; set; }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovering = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovering = false;
            pressing = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                pressing = true;
                Focus();
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressing = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space))
            {
                OnClick(EventArgs.Empty);
            }
            base.OnKeyUp(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color outside = Parent != null ? Parent.BackColor : UiTheme.PageBackground;
            e.Graphics.Clear(outside);
            UiTheme.PrepareGraphics(e.Graphics);

            if (Plain)
            {
                PaintPlain(e.Graphics);
                return;
            }

            const float shadowDepth = 3F;
            float lift = hovering && !pressing && Enabled ? 0F : 1F;
            RectangleF body = new RectangleF(1.5F, lift + 0.5F, Width - 4F, Height - 3F - shadowDepth);

            if (Enabled && !pressing)
            {
                RectangleF shadow = body;
                shadow.Offset(0F, shadowDepth);
                using (GraphicsPath shadowPath = UiTheme.RoundedRectangle(shadow, Math.Min(10F, body.Height / 3.2F)))
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(60, 160, 64, 96)))
                {
                    e.Graphics.FillPath(shadowBrush, shadowPath);
                }
            }

            float brighten = hovering && Enabled ? 0.12F : 0F;
            RectangleF middle = UiTheme.DrawGoldCapsule(e.Graphics, body, Enabled, brighten);

            if (Focused && Enabled)
            {
                using (GraphicsPath ring = UiTheme.RoundedRectangle(RectangleF.Inflate(body, -4F, -4F), Math.Min(8F, body.Height / 4F)))
                using (Pen focus = new Pen(UiTheme.Accent, 2F))
                {
                    focus.DashStyle = DashStyle.Dot;
                    e.Graphics.DrawPath(focus, ring);
                }
            }

            // 배지 + 글자를 가운데 칸 안에서 한 덩어리로 가운데 정렬한다.
            float badgeSize = Math.Min(body.Height * 0.62F, 34F);
            SizeF textSize = e.Graphics.MeasureString(Text, Font);
            float gap = 7F;
            float total = badgeSize + gap + textSize.Width;
            float left = middle.Left + Math.Max(4F, (middle.Width - total) / 2F);
            RectangleF badgeBounds = new RectangleF(left, middle.Top + (middle.Height - badgeSize) / 2F, badgeSize, badgeSize);
            DrawBadge(e.Graphics, badgeBounds, Badge, Enabled);

            RectangleF textBounds = new RectangleF(badgeBounds.Right + gap, middle.Top, middle.Right - badgeBounds.Right - gap - 2F, middle.Height);
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush textBrush = new SolidBrush(Enabled ? ForeColor : UiTheme.Gray(ForeColor)))
            {
                format.Alignment = StringAlignment.Near;
                e.Graphics.DrawString(Text, Font, textBrush, textBounds, format);
            }
        }

        private void PaintPlain(Graphics g)
        {
            float lift = hovering && Enabled && !pressing ? -1.5F : 0F;
            float badgeSize = Math.Min(Height - 6F, 32F);
            RectangleF badgeBounds = new RectangleF(2F, (Height - badgeSize) / 2F + lift, badgeSize, badgeSize);
            DrawBadge(g, badgeBounds, Badge, Enabled);

            RectangleF textBounds = new RectangleF(badgeBounds.Right + 7F, lift, Width - badgeBounds.Right - 9F, Height);
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush halo = new SolidBrush(Color.White))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(0x3d, 0x2a, 0x2a)))
            {
                format.Alignment = StringAlignment.Near;
                for (int dx = -2; dx <= 2; dx++)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        if (dx * dx + dy * dy <= 5 && (dx != 0 || dy != 0))
                        {
                            RectangleF o = textBounds;
                            o.Offset(dx, dy);
                            g.DrawString(Text, Font, halo, o, format);
                        }
                    }
                }

                g.DrawString(Text, Font, textBrush, textBounds, format);
            }

            if (Focused && Enabled)
            {
                using (Pen focus = new Pen(UiTheme.Accent, 2F))
                {
                    focus.DashStyle = DashStyle.Dot;
                    g.DrawRectangle(focus, 1, 1, Width - 3, Height - 3);
                }
            }
        }

        // 흰 테두리 + 위가 밝은 광택 + 짙은 아래쪽 + 흰 글자의 둥근 배지.
        internal static void DrawBadge(Graphics graphics, RectangleF bounds, XboxButtonBadge badge, bool enabled)
        {
            Color color = BadgeColor(badge);
            if (!enabled)
            {
                color = UiTheme.Gray(color);
            }

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(50, 0, 0, 0)))
            {
                RectangleF s = bounds;
                s.Offset(0F, 1.5F);
                graphics.FillEllipse(shadow, s);
            }

            using (SolidBrush rim = new SolidBrush(Color.White))
            {
                graphics.FillEllipse(rim, bounds);
            }

            RectangleF inner = RectangleF.Inflate(bounds, -2.2F, -2.2F);
            using (LinearGradientBrush fill = new LinearGradientBrush(inner, UiTheme.Mix(color, Color.White, 0.25F), UiTheme.Mix(color, Color.Black, 0.45F), LinearGradientMode.Vertical))
            {
                graphics.FillEllipse(fill, inner);
            }

            RectangleF gloss = new RectangleF(inner.Left + inner.Width * 0.18F, inner.Top + inner.Height * 0.06F, inner.Width * 0.64F, inner.Height * 0.42F);
            using (LinearGradientBrush shine = new LinearGradientBrush(gloss, Color.FromArgb(170, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
            {
                graphics.FillEllipse(shine, gloss);
            }

            using (Font letterFont = new Font("Segoe UI", bounds.Height * 0.46F, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush outline = new SolidBrush(UiTheme.Mix(color, Color.Black, 0.55F)))
            using (SolidBrush letterBrush = new SolidBrush(Color.White))
            {
                RectangleF letterBounds = inner;
                letterBounds.Offset(0F, 0.5F);
                foreach (PointF d in new[] { new PointF(-1F, 0F), new PointF(1F, 0F), new PointF(0F, -1F), new PointF(0F, 1F) })
                {
                    RectangleF o = letterBounds;
                    o.Offset(d);
                    graphics.DrawString(badge.ToString(), letterFont, outline, o, format);
                }
                graphics.DrawString(badge.ToString(), letterFont, letterBrush, letterBounds, format);
            }
        }

        private static Color BadgeColor(XboxButtonBadge badge)
        {
            switch (badge)
            {
                case XboxButtonBadge.B:
                    return Color.FromArgb(214, 40, 33);
                case XboxButtonBadge.X:
                    return Color.FromArgb(40, 112, 214);
                case XboxButtonBadge.Y:
                    return Color.FromArgb(232, 172, 20);
                default:
                    return Color.FromArgb(86, 176, 44);
            }
        }
    }

    // 분홍으로 차오르는 둥근 진행 막대 (금색 테두리).
    internal sealed class ThemedProgressBar : Control
    {
        private int minimum;
        private int maximum = 100;
        private int value;

        public ThemedProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; Invalidate(); }
        }

        public int Value
        {
            get { return value; }
            set
            {
                this.value = Math.Max(minimum, Math.Min(maximum, value));
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Color outside = Parent != null ? Parent.BackColor : UiTheme.PageBackground;
            e.Graphics.Clear(outside);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF track = new RectangleF(1F, 3F, Width - 3F, Height - 7F);
            float radius = track.Height / 2F;
            using (GraphicsPath trackPath = UiTheme.RoundedRectangle(track, radius))
            using (SolidBrush trackBrush = new SolidBrush(UiTheme.CardBackground))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
            }

            int range = Math.Max(1, maximum - minimum);
            float ratio = (value - minimum) / (float)range;
            if (ratio > 0F)
            {
                RectangleF fill = RectangleF.Inflate(track, -3F, -3F);
                fill.Width = Math.Max(fill.Height, fill.Width * ratio);
                using (GraphicsPath fillPath = UiTheme.RoundedRectangle(fill, fill.Height / 2F))
                using (LinearGradientBrush fillBrush = new LinearGradientBrush(fill, UiTheme.ProgressTop, UiTheme.ProgressBottom, LinearGradientMode.Vertical))
                {
                    e.Graphics.FillPath(fillBrush, fillPath);
                }
            }

            using (GraphicsPath borderPath = UiTheme.RoundedRectangle(track, radius))
            using (Pen border = new Pen(UiTheme.Gold, 2F))
            {
                e.Graphics.DrawPath(border, borderPath);
            }
        }
    }

    // 파일을 끌어다 놓는 점선 영역.
    internal sealed class DropZone : Control
    {
        private readonly Font hintFont;

        public DropZone(string title, string hint)
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Text = title;
            Hint = hint;
            Font = UiTheme.TitleFont(13F);
            hintFont = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = UiTheme.CardBackground;
            Cursor = Cursors.Hand;
        }

        public string Hint { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                hintFont.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            UiTheme.PrepareGraphics(e.Graphics);

            RectangleF zone = new RectangleF(1F, 1F, Width - 3F, Height - 3F);
            using (GraphicsPath path = UiTheme.RoundedRectangle(zone, 10F))
            using (SolidBrush fill = new SolidBrush(UiTheme.DropZoneBackground))
            using (Pen border = new Pen(UiTheme.Gold, 2F))
            {
                border.DashStyle = DashStyle.Dash;
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            }

            // 제목과 안내 문구를 한 덩어리로 보고 세로 가운데에 놓는다.
            const float gap = 8F;
            float titleHeight = e.Graphics.MeasureString(Text, Font).Height;
            float hintHeight = e.Graphics.MeasureString(Hint, hintFont).Height;
            float top = zone.Top + (zone.Height - titleHeight - gap - hintHeight) / 2F;
            RectangleF titleBounds = new RectangleF(zone.Left + 8F, top, zone.Width - 16F, titleHeight);
            RectangleF hintBounds = new RectangleF(zone.Left + 8F, top + titleHeight + gap, zone.Width - 16F, hintHeight);
            using (StringFormat format = PillLabel.CreateCenteredFormat())
            using (SolidBrush titleBrush = new SolidBrush(UiTheme.Wine))
            using (SolidBrush hintBrush = new SolidBrush(UiTheme.SubText))
            {
                e.Graphics.DrawString(Text, Font, titleBrush, titleBounds, format);
                e.Graphics.DrawString(Hint, hintFont, hintBrush, hintBounds, format);
            }
        }
    }
}
