using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OreNoYomeKoreanPatcher
{
    // 화면 배치는 표준 패처(imas)와 같다. 색·테마만 UiTheme에서 바꾼다.
    public sealed class MainForm : Form
    {
        private const string HomePageUrl = "https://rnrmfdlapdlf.github.io/";

        private Panel dropPanel;
        private Label sourceStatusLabel;
        private Label dlcStatusLabel;
        private CheckBox introSkipCheckBox;
        private CheckBox developerModeCheckBox;
        private CheckBox outputIsoCheckBox;
        private CheckBox outputGodCheckBox;
        private CheckBox outputXexCheckBox;
        private XboxButton patchButton;
        private ThemedProgressBar progressBar;
        private TextBox statusTextBox;

        private GameSource selectedSource;
        private string selectedDlcFolder;
        private int selectedDlcCount;
        private BackgroundWorker patchWorker;

        private sealed class ProgressMessage
        {
            public string Text;
        }

        public MainForm()
        {
            UiTheme.LoadTitleFont(Path.Combine(PatchAssets.FindRoot(), Path.Combine("Fonts", "title_Medium.ttf")));

            Text = "나의 신부 ~당신만의 새 신부~ 한글 패치";
            Font = new Font("Malgun Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = UiTheme.PageBackground;
            ForeColor = UiTheme.Text;
            MinimumSize = new Size(1000, 660);
            Size = new Size(1100, 680);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            TableLayoutPanel root = new TableLayoutPanel();
            root.ColumnCount = 3;
            root.RowCount = 3;
            root.Dock = DockStyle.Fill;
            root.Padding = new Padding(18, 16, 18, 14);
            root.BackColor = BackColor;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110F));

            dropPanel = BuildDropPanel();
            root.Controls.Add(dropPanel, 0, 0);
            root.Controls.Add(BuildOptionsPanel(), 1, 0);
            root.Controls.Add(BuildPatchButtonPanel(), 2, 0);

            progressBar = new ThemedProgressBar();
            progressBar.Dock = DockStyle.Fill;
            progressBar.Margin = new Padding(0, 0, 0, 4);
            progressBar.Minimum = 0;
            progressBar.Maximum = 100;
            root.Controls.Add(progressBar, 0, 1);
            root.SetColumnSpan(progressBar, 3);

            CardPanel statusCard = new CardPanel();
            statusCard.Dock = DockStyle.Fill;
            statusCard.Margin = new Padding(0);
            statusCard.Padding = new Padding(14, 10, 10, 16);

            statusTextBox = new TextBox();
            statusTextBox.Dock = DockStyle.Fill;
            statusTextBox.BorderStyle = BorderStyle.None;
            statusTextBox.BackColor = UiTheme.CardBackground;
            statusTextBox.ForeColor = UiTheme.Text;
            statusTextBox.ReadOnly = true;
            statusTextBox.Multiline = true;
            statusTextBox.ScrollBars = ScrollBars.Vertical;
            statusTextBox.WordWrap = false;
            statusTextBox.Text = String.Join(Environment.NewLine, new string[]
            {
                "원본 게임(ISO 파일 / XEX 폴더 / GOD 폴더)을 넣고 [한글 패치] 버튼을 눌러 주세요.",
                "DLC 폴더를 함께 넣으면 DLC도 패치합니다."
            });
            statusCard.Controls.Add(statusTextBox);
            root.Controls.Add(statusCard, 0, 2);
            root.SetColumnSpan(statusCard, 3);

            // Dock 순서: 위쪽 막대를 먼저 붙이고, 본문(Fill)은 맨 앞으로 가져와 남은 공간을 채운다.
            Controls.Add(BuildTopBar());
            Controls.Add(root);
            root.BringToFront();

            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            UpdateStatusDisplay();
        }

        private Panel BuildTopBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Top;
            bar.Height = 60;
            bar.BackColor = UiTheme.TopBarBackground;
            bar.Padding = new Padding(22, 0, 18, 12);
            bar.Paint += delegate(object sender, PaintEventArgs e)
            {
                // 배포 페이지처럼 흰 상단 막대 아래에 레이스를 단다.
                UiTheme.DrawLaceEdge(e.Graphics, new Rectangle(0, bar.Height - 12, bar.Width, 12), UiTheme.PageBackground);
            };

            BrandTitle brandTitle = new BrandTitle("나의 신부 한글패치", "v" + Application.ProductVersion, LoadBrandIcon());
            brandTitle.Dock = DockStyle.Left;
            brandTitle.Width = 520;
            brandTitle.BackColor = bar.BackColor;
            bar.Controls.Add(brandTitle);

            XboxButton homePageButton = new XboxButton("배포 사이트", XboxButtonBadge.B, 13F);
            homePageButton.Plain = true;
            homePageButton.Size = new Size(150, 40);
            homePageButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            homePageButton.Click += OnHomePageButtonClick;
            bar.Controls.Add(homePageButton);
            bar.Resize += delegate
            {
                homePageButton.Location = new Point(
                    bar.ClientSize.Width - bar.Padding.Right - homePageButton.Width,
                    (bar.ClientSize.Height - bar.Padding.Bottom - homePageButton.Height) / 2);
            };

            return bar;
        }

        // 위쪽 막대 아이콘(Resources\brand-icon.png)은 실행 파일 안에서 읽는다.
        private static Image LoadBrandIcon()
        {
            using (Stream stream = typeof(MainForm).Assembly.GetManifestResourceStream("OreNoYomeKoreanPatcher.BrandIcon.png"))
            {
                if (stream == null)
                {
                    return null;
                }

                using (Image image = Image.FromStream(stream))
                {
                    return new Bitmap(image);
                }
            }
        }

        private void OnHomePageButtonClick(object sender, EventArgs e)
        {
            try
            {
                Process.Start(HomePageUrl);
            }
            catch (Exception ex)
            {
                SetStatus("배포 사이트를 열 수 없습니다: " + HomePageUrl + Environment.NewLine + ex.Message);
            }
        }

        private Panel BuildDropPanel()
        {
            CardPanel panel = new CardPanel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 14, 14);
            panel.Cursor = Cursors.Hand;

            TableLayoutPanel inner = new TableLayoutPanel();
            inner.ColumnCount = 1;
            inner.RowCount = 6;
            inner.Dock = DockStyle.Fill;
            inner.BackColor = UiTheme.CardBackground;
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 12F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 130F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 18F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Controls.Add(inner);
            panel.Controls.Add(new PillLabel("원본 파일"));

            DropZone dropZone = new DropZone(
                "게임·DLC 폴더를 드래그 & 드롭",
                "ISO 파일 · XEX 폴더 · GOD 폴더 지원 (클릭해서 파일 선택)");
            dropZone.Dock = DockStyle.Fill;
            dropZone.Margin = new Padding(0);
            inner.Controls.Add(dropZone, 0, 1);

            sourceStatusLabel = CreateFileStatusLabel();
            inner.Controls.Add(sourceStatusLabel, 0, 3);

            dlcStatusLabel = CreateFileStatusLabel();
            inner.Controls.Add(dlcStatusLabel, 0, 4);

            AttachDropPanelHandlers(panel);
            return panel;
        }

        private Label CreateFileStatusLabel()
        {
            Label label = new Label();
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.AutoEllipsis = true;
            label.UseMnemonic = false;
            label.Font = new Font(Font.FontFamily, 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            label.BackColor = UiTheme.CardBackground;
            label.Margin = new Padding(0);
            return label;
        }

        private void AttachDropPanelHandlers(Control control)
        {
            control.AllowDrop = true;
            control.Click += OnDropPanelClick;
            control.DragEnter += OnDragEnter;
            control.DragDrop += OnDragDrop;
            foreach (Control child in control.Controls)
            {
                AttachDropPanelHandlers(child);
            }
        }

        private Panel BuildOptionsPanel()
        {
            CardPanel panel = new CardPanel();
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 14, 14);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.ColumnCount = 1;
            layout.RowCount = 9;
            layout.Dock = DockStyle.Fill;
            layout.BackColor = UiTheme.CardBackground;
            float sectionHeight = 28F;
            float optionHeight = 26F;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 4F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, sectionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, sectionHeight + SectionLabel.DividerSpace));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, optionHeight));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            panel.Controls.Add(layout);
            panel.Controls.Add(new PillLabel("패치 옵션"));

            layout.Controls.Add(CreateSectionLabel("치트", false), 0, 1);

            introSkipCheckBox = CreateOptionCheckBox("인트로 스킵");
            layout.Controls.Add(introSkipCheckBox, 0, 2);

            developerModeCheckBox = CreateOptionCheckBox("개발자 모드 활성화");
            layout.Controls.Add(developerModeCheckBox, 0, 3);

            layout.Controls.Add(CreateSectionLabel("출력 형식", true), 0, 4);

            // 출력 형식은 여러 개를 함께 고를 수 있다.
            outputIsoCheckBox = CreateOptionCheckBox("ISO");
            outputIsoCheckBox.Checked = true;
            layout.Controls.Add(outputIsoCheckBox, 0, 5);

            outputGodCheckBox = CreateOptionCheckBox("GOD (Games on Demand)");
            layout.Controls.Add(outputGodCheckBox, 0, 6);

            outputXexCheckBox = CreateOptionCheckBox("XEX (폴더 추출형)");
            layout.Controls.Add(outputXexCheckBox, 0, 7);

            return panel;
        }

        private SectionLabel CreateSectionLabel(string text, bool drawDivider)
        {
            SectionLabel label = new SectionLabel(text, drawDivider);
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(0);
            return label;
        }

        private CheckBox CreateOptionCheckBox(string text)
        {
            CheckBox checkBox = new CheckBox();
            checkBox.Anchor = AnchorStyles.Left;
            checkBox.AutoSize = true;
            checkBox.Text = text;
            checkBox.ForeColor = UiTheme.Text;
            checkBox.BackColor = UiTheme.CardBackground;
            checkBox.Margin = new Padding(4, 0, 0, 0);
            return checkBox;
        }

        private Panel BuildPatchButtonPanel()
        {
            Panel panel = new Panel();
            panel.BackColor = BackColor;
            panel.Dock = DockStyle.Fill;
            panel.Margin = new Padding(0, 0, 0, 14);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.Dock = DockStyle.Fill;
            layout.BackColor = BackColor;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            panel.Controls.Add(layout);

            patchButton = new XboxButton("한글 패치", XboxButtonBadge.A, 15F);
            patchButton.Anchor = AnchorStyles.None;
            patchButton.Size = new Size(206, 64);
            patchButton.Enabled = false;
            patchButton.Click += OnPatchButtonClick;
            layout.Controls.Add(patchButton, 0, 1);
            return panel;
        }

        private bool IsBusy
        {
            get { return patchWorker != null && patchWorker.IsBusy; }
        }

        private void OnDropPanelClick(object sender, EventArgs e)
        {
            if (IsBusy)
            {
                return;
            }

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "원본 게임 선택 (XEX는 default.xex, GOD는 헤더 파일 선택)";
                dialog.Filter = "지원 파일 (*.iso; default.xex; GOD 헤더)|*.iso;default.xex;*.|ISO files (*.iso)|*.iso|XEX (default.xex)|default.xex|All files (*.*)|*.*";
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    SelectPaths(dialog.FileNames);
                }
            }
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = !IsBusy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            if (IsBusy)
            {
                return;
            }

            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths != null)
            {
                SelectPaths(paths);
            }
        }

        // 원본 게임(ISO / XEX 폴더 / GOD)은 게임 줄에, 이 게임의 DLC가 든 폴더는 DLC 줄에 넣는다.
        private void SelectPaths(string[] paths)
        {
            foreach (string path in paths)
            {
                GameSource source = GameSource.TryDetect(path);
                if (source != null)
                {
                    selectedSource = source;
                    SetStatus("원본 게임 선택 [" + source.KindLabel + "]: " + source.Path);
                    continue;
                }

                if (Directory.Exists(path))
                {
                    int count;
                    try
                    {
                        count = DlcPatcher.FindPackages(path).Count;
                    }
                    catch (Exception ex)
                    {
                        SetStatus("폴더를 읽을 수 없습니다: " + ex.Message);
                        continue;
                    }

                    if (count > 0)
                    {
                        selectedDlcFolder = path;
                        selectedDlcCount = count;
                        SetStatus(String.Format("DLC 폴더 선택: {0} (DLC {1}개)", path, count));
                        continue;
                    }
                }

                SetStatus("ISO 파일, XEX 폴더, GOD 폴더 또는 DLC 폴더를 넣어 주세요: " + path);
            }

            UpdateStatusDisplay();
        }

        private bool HasSelectedSource()
        {
            return selectedSource != null && selectedSource.Exists();
        }

        private bool HasSelectedDlc()
        {
            return selectedDlcFolder != null && Directory.Exists(selectedDlcFolder);
        }

        private void UpdateStatusDisplay()
        {
            if (HasSelectedSource())
            {
                sourceStatusLabel.Text = "✅ 원본 게임 [" + selectedSource.KindLabel + "]  —  " + selectedSource.DisplayName;
                sourceStatusLabel.ForeColor = UiTheme.Ready;
            }
            else
            {
                sourceStatusLabel.Text = "❌ (필수) 원본 게임 (ISO / XEX / GOD)";
                sourceStatusLabel.ForeColor = UiTheme.Missing;
            }

            if (HasSelectedDlc())
            {
                dlcStatusLabel.Text = String.Format("✅ (옵션) DLC 폴더  —  {0} (DLC {1}개)", Path.GetFileName(selectedDlcFolder.TrimEnd('\\', '/')), selectedDlcCount);
                dlcStatusLabel.ForeColor = UiTheme.Ready;
            }
            else
            {
                dlcStatusLabel.Text = "○ (옵션) DLC 폴더";
                dlcStatusLabel.ForeColor = UiTheme.SubText;
            }

            bool busy = IsBusy;
            patchButton.Enabled = (HasSelectedSource() || HasSelectedDlc()) && !busy;
            introSkipCheckBox.Enabled = !busy;
            developerModeCheckBox.Enabled = !busy;
            outputIsoCheckBox.Enabled = !busy;
            outputGodCheckBox.Enabled = !busy;
            outputXexCheckBox.Enabled = !busy;
            dropPanel.Enabled = !busy;
        }

        private void OnPatchButtonClick(object sender, EventArgs e)
        {
            PatchOptions options = new PatchOptions
            {
                Source = HasSelectedSource() ? selectedSource : null,
                DlcFolder = HasSelectedDlc() ? selectedDlcFolder : null,
                IntroSkip = introSkipCheckBox.Checked,
                DeveloperMode = developerModeCheckBox.Checked,
                OutputIso = outputIsoCheckBox.Checked,
                OutputGod = outputGodCheckBox.Checked,
                OutputXex = outputXexCheckBox.Checked,
            };
            if (options.Source == null && options.DlcFolder == null)
            {
                SetStatus("패치할 원본 게임(ISO / XEX / GOD) 또는 DLC 폴더를 먼저 넣어 주세요.");
                return;
            }

            if (options.Source != null && !options.HasOutput)
            {
                SetStatus("출력 형식(ISO / GOD / XEX)을 하나 이상 선택해 주세요.");
                return;
            }

            progressBar.Value = 0;
            SetStatus("패치 실행 중...");

            patchWorker = new BackgroundWorker();
            patchWorker.WorkerReportsProgress = true;
            patchWorker.DoWork += delegate(object s, DoWorkEventArgs args)
            {
                BackgroundWorker worker = (BackgroundWorker)s;
                PatchLog log = new PatchLog(delegate(int percent, string message, bool append)
                {
                    worker.ReportProgress(percent, new ProgressMessage { Text = message });
                });
                PatchEngine.Run(options, log);
            };
            patchWorker.ProgressChanged += delegate(object s, ProgressChangedEventArgs args)
            {
                if (args.ProgressPercentage >= 0)
                {
                    progressBar.Value = args.ProgressPercentage;
                }

                ProgressMessage message = args.UserState as ProgressMessage;
                if (message != null)
                {
                    AppendStatus(message.Text);
                }
            };
            patchWorker.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs args)
            {
                UpdateStatusDisplay();
                if (args.Error != null)
                {
                    AppendStatus("오류: " + args.Error.Message);
                    MessageBox.Show(this, args.Error.Message, "패치 실패", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                MessageBox.Show(this, "한글 패치가 완료되었습니다.", "완료", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            patchWorker.RunWorkerAsync();
            UpdateStatusDisplay();
        }

        private void SetStatus(string message)
        {
            statusTextBox.Text = message;
            statusTextBox.SelectionStart = statusTextBox.TextLength;
            statusTextBox.ScrollToCaret();
        }

        private void AppendStatus(string message)
        {
            if (String.IsNullOrEmpty(message))
            {
                return;
            }

            if (statusTextBox.TextLength > 0)
            {
                statusTextBox.AppendText(Environment.NewLine);
            }

            statusTextBox.AppendText(message);
            statusTextBox.SelectionStart = statusTextBox.TextLength;
            statusTextBox.ScrollToCaret();
        }
    }
}
