using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Media;
using System.Windows.Forms;

static class PomodoroApp {
    [STAThread]
    static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TimerWindow());
    }
}

class TimerWindow : Form {
    Label clock, status, modeCaption;
    Button start, reset, focusTab, breakTab;
    NumericUpDown focusMinutes, breakMinutes;
    Timer timer;
    TimerRing ring;
    bool isBreak = false, running = false;
    int seconds, initialSeconds;
    readonly Color blue = Color.FromArgb(57, 112, 242);
    readonly Color ink = Color.FromArgb(29, 43, 68);
    readonly Color muted = Color.FromArgb(122, 137, 160);

    public TimerWindow() {
        Text = "뽀모도로 타이머";
        ClientSize = new Size(500, 660);
        MinimumSize = new Size(516, 699);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(244, 248, 255);
        Font = new Font("Segoe UI", 10F);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        Label eyebrow = new Label { Text = "FOCUS  ·  REST  ·  REPEAT", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = blue, AutoSize = true, Location = new Point(164, 24) };
        Label title = new Label { Text = "뽀모도로 타이머", Font = new Font("Segoe UI", 23F, FontStyle.Bold), ForeColor = ink, AutoSize = true, Location = new Point(127, 48) };
        Label subtitle = new Label { Text = "한 번에 하나씩, 차분하게 집중해요.", Font = new Font("Segoe UI", 10F), ForeColor = muted, AutoSize = true, Location = new Point(145, 87) };
        Controls.Add(eyebrow); Controls.Add(title); Controls.Add(subtitle);

        focusTab = MakeTab("집중", new Point(112, 126), new Size(130, 42));
        breakTab = MakeTab("휴식", new Point(258, 126), new Size(130, 42));
        focusTab.Click += delegate { SelectMode(false); };
        breakTab.Click += delegate { SelectMode(true); };
        Controls.Add(focusTab); Controls.Add(breakTab);

        ring = new TimerRing { Location = new Point(125, 190), Size = new Size(250, 250), Accent = blue, Percent = 1f };
        clock = new Label { Text = "25:00", Font = new Font("Segoe UI", 48F, FontStyle.Bold), ForeColor = blue, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(135, 264), Size = new Size(230, 70), BackColor = Color.Transparent };
        modeCaption = new Label { Text = "집중 시간", Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = muted, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(160, 329), Size = new Size(180, 28), BackColor = Color.Transparent };
        Controls.Add(ring); ring.Controls.Add(clock); ring.Controls.Add(modeCaption);

        start = new Button { Text = "시작", Location = new Point(113, 456), Size = new Size(165, 50), Font = new Font("Segoe UI", 12F, FontStyle.Bold), BackColor = blue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        start.FlatAppearance.BorderSize = 0; start.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 95, 217); start.Click += Toggle;
        reset = new Button { Text = "초기화", Location = new Point(290, 456), Size = new Size(96, 50), Font = new Font("Segoe UI", 10F, FontStyle.Bold), BackColor = Color.White, ForeColor = ink, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        reset.FlatAppearance.BorderColor = Color.FromArgb(224, 232, 245); reset.FlatAppearance.BorderSize = 1;
        reset.Click += delegate { StopTimer(); seconds = Duration(); status.Text = "타이머를 초기화했어요."; UpdateDisplay(); };
        Controls.Add(start); Controls.Add(reset);

        status = new Label { Text = "집중할 준비가 되면 시작을 누르세요.", Font = new Font("Segoe UI", 9.5F), ForeColor = muted, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(55, 516), Size = new Size(390, 26) };
        Controls.Add(status);

        Panel settings = new Panel { Location = new Point(38, 556), Size = new Size(424, 76), BackColor = Color.White };
        Label settingsTitle = new Label { Text = "세션 길이", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = muted, Location = new Point(15, 8), AutoSize = true };
        Label fl = new Label { Text = "집중", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ink, Location = new Point(20, 39), AutoSize = true };
        Label bl = new Label { Text = "휴식", Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = ink, Location = new Point(223, 39), AutoSize = true };
        focusMinutes = new NumericUpDown { Minimum = 1, Maximum = 180, Value = 25, Location = new Point(68, 34), Size = new Size(90, 28), Font = new Font("Segoe UI", 10F), TextAlign = HorizontalAlignment.Center };
        breakMinutes = new NumericUpDown { Minimum = 1, Maximum = 60, Value = 5, Location = new Point(271, 34), Size = new Size(90, 28), Font = new Font("Segoe UI", 10F), TextAlign = HorizontalAlignment.Center };
        focusMinutes.ValueChanged += SettingsChanged; breakMinutes.ValueChanged += SettingsChanged;
        settings.Controls.Add(settingsTitle); settings.Controls.Add(fl); settings.Controls.Add(bl); settings.Controls.Add(focusMinutes); settings.Controls.Add(breakMinutes);
        Controls.Add(settings);

        timer = new Timer { Interval = 1000 };
        timer.Tick += delegate { if (seconds > 0) seconds--; UpdateDisplay(); if (seconds <= 0) { StopTimer(); SystemSounds.Exclamation.Play(); status.Text = isBreak ? "휴식이 끝났어요. 다시 집중해 볼까요?" : "집중 시간이 끝났어요. 휴식해 보세요!"; MessageBox.Show(status.Text, "뽀모도로 타이머", MessageBoxButtons.OK, MessageBoxIcon.Information); } };
        seconds = Duration(); initialSeconds = seconds; UpdateModeButtons(); UpdateDisplay();
    }

    Button MakeTab(string text, Point location, Size size) {
        return new Button { Text = text, Location = location, Size = size, Font = new Font("Segoe UI", 10F, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
    }
    int Duration() { return (int)(isBreak ? breakMinutes.Value : focusMinutes.Value) * 60; }
    void SettingsChanged(object sender, EventArgs e) { if (!running) { seconds = Duration(); initialSeconds = seconds; UpdateDisplay(); } }
    void SelectMode(bool rest) { StopTimer(); isBreak = rest; seconds = Duration(); initialSeconds = seconds; status.Text = isBreak ? "잠깐 쉬어 가세요." : "집중할 준비가 되면 시작을 누르세요."; UpdateModeButtons(); UpdateDisplay(); }
    void UpdateModeButtons() {
        focusTab.BackColor = isBreak ? Color.White : blue; focusTab.ForeColor = isBreak ? muted : Color.White;
        breakTab.BackColor = isBreak ? Color.FromArgb(226, 236, 252) : Color.White; breakTab.ForeColor = isBreak ? blue : muted;
        focusTab.FlatAppearance.BorderColor = Color.FromArgb(226, 233, 245); breakTab.FlatAppearance.BorderColor = Color.FromArgb(226, 233, 245);
        Color accent = isBreak ? Color.FromArgb(40, 157, 132) : blue;
        clock.ForeColor = accent; ring.Accent = accent; start.BackColor = accent;
        modeCaption.Text = isBreak ? "휴식 시간" : "집중 시간";
        start.FlatAppearance.MouseOverBackColor = isBreak ? Color.FromArgb(29, 137, 114) : Color.FromArgb(43, 95, 217);
        ring.Invalidate();
    }
    void UpdateDisplay() {
        clock.Text = String.Format("{0:00}:{1:00}", Math.Max(0, seconds) / 60, Math.Max(0, seconds) % 60);
        ring.Percent = initialSeconds <= 0 ? 0 : Math.Max(0f, Math.Min(1f, (float)seconds / initialSeconds));
        ring.Invalidate();
    }
    void StopTimer() { timer.Stop(); running = false; start.Text = "시작"; }
    void Toggle(object sender, EventArgs e) { if (running) { StopTimer(); status.Text = "일시 정지했어요."; } else { running = true; timer.Start(); start.Text = "일시 정지"; status.Text = isBreak ? "휴식 중…" : "집중 중…"; } }
}

class TimerRing : Panel {
    public Color Accent { get; set; }
    public float Percent { get; set; }
    public TimerRing() { DoubleBuffered = true; BackColor = Color.FromArgb(244, 248, 255); Accent = Color.FromArgb(57, 112, 242); Percent = 1f; }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle bounds = new Rectangle(15, 15, Width - 30, Height - 30);
        using (Pen track = new Pen(Color.FromArgb(226, 234, 247), 12)) e.Graphics.DrawArc(track, bounds, -90, 360);
        using (Pen progress = new Pen(Accent, 12) { StartCap = LineCap.Round, EndCap = LineCap.Round }) e.Graphics.DrawArc(progress, bounds, -90, -360 * Percent);
    }
}

