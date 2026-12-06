using System.Drawing;
using TimeTestNDI.Ndi;

namespace TimeTestNDI;

public sealed class MainForm : Form
{
    private static readonly (string Label, int W, int H)[] Resolutions =
    {
        ("1280 x 720  (HD)", 1280, 720),
        ("1920 x 1080 (Full HD)", 1920, 1080),
        ("2560 x 1440 (QHD)", 2560, 1440),
        ("3840 x 2160 (4K UHD)", 3840, 2160),
        ("1080 x 1920 (vertical)", 1080, 1920),
        ("720 x 576  (PAL SD)", 720, 576),
        ("720 x 480  (NTSC SD)", 720, 480),
        ("", 0, 0),   // personalitzada (text segons idioma)
    };

    private static readonly Color BgDark = Color.FromArgb(24, 24, 28);
    private static readonly Color BgPanel = Color.FromArgb(34, 34, 40);
    private static readonly Color BgInput = Color.FromArgb(48, 48, 56);
    private static readonly Color Fg = Color.FromArgb(230, 230, 235);
    private static readonly Color Accent = Color.FromArgb(0, 170, 220);
    private static readonly Color Live = Color.FromArgb(200, 40, 40);

    private readonly TextBox _txtName = new();
    private readonly TextBox _txtGroups = new();
    private readonly ComboBox _cmbRes = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly NumericUpDown _numW = new() { Minimum = 16, Maximum = 7680, Increment = 2 };
    private readonly NumericUpDown _numH = new() { Minimum = 16, Maximum = 4320, Increment = 2 };
    private readonly ComboBox _cmbFps = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly CheckBox _chkDf = new() { AutoSize = true };
    private readonly CheckBox _chkAudio = new() { AutoSize = true };
    private readonly ComboBox _cmbLang = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _title = new();
    private readonly List<(Label Label, string Key)> _rowLabels = new();
    private string _statusKey = "Stopped";
    private readonly NumericUpDown _numBeep = new() { Minimum = 100, Maximum = 12000, Increment = 100 };
    private readonly NumericUpDown _numFlash = new() { Minimum = 1, Maximum = 30 };
    private readonly Button _btnStart = new() { Height = 48, FlatStyle = FlatStyle.Flat };
    private readonly Label _lblStatus = new() { AutoSize = false, Height = 24 };
    private readonly Label _lblStats = new() { AutoSize = false, Height = 110, Font = new Font("Consolas", 9.5f) };
    private readonly Label _lblNdi = new() { AutoSize = false, Height = 40 };
    private readonly PictureBox _preview = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };

    private readonly AppSettings _settings = AppSettings.Load();
    private PatternSender? _sender;
    private bool _closing;

    public MainForm()
    {
        Loc.SetLanguage(_settings.Language ?? Loc.DefaultFromSystem());
        MinimumSize = new Size(900, 560);
        Size = new Size(1280, 720);
        BackColor = BgDark;
        ForeColor = Fg;
        Font = new Font("Segoe UI", 9.5f);
        StartPosition = FormStartPosition.CenterScreen;

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 330,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(14),
            BackColor = BgPanel,
        };

        var logo = LoadLogo();
        if (logo != null)
        {
            panel.Controls.Add(new PictureBox
            {
                Image = logo,
                SizeMode = PictureBoxSizeMode.Zoom,
                Width = 140,
                Height = (int)Math.Round(140.0 * logo.Height / logo.Width),
                Margin = new Padding(0, 0, 0, 6),
                BackColor = Color.Transparent,
            });
        }

        _title.Font = new Font("Segoe UI Semibold", 16f);
        _title.ForeColor = Accent;
        _title.AutoSize = true;
        _title.Margin = new Padding(0, 0, 0, 10);
        panel.Controls.Add(_title);

        AddRow(panel, "Language", _cmbLang);
        AddRow(panel, "SourceName", _txtName);
        AddRow(panel, "Groups", _txtGroups);
        AddRow(panel, "Resolution", _cmbRes);

        var wh = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 0, 0, 8), WrapContents = false };
        _numW.Width = 120;
        _numH.Width = 120;
        wh.Controls.Add(_numW);
        wh.Controls.Add(new Label { Text = "x", AutoSize = true, Margin = new Padding(6, 6, 6, 0) });
        wh.Controls.Add(_numH);
        panel.Controls.Add(wh);

        AddRow(panel, "Fps", _cmbFps);
        panel.Controls.Add(_chkDf);
        _chkDf.Margin = new Padding(0, 2, 0, 12);

        panel.Controls.Add(_chkAudio);
        AddRow(panel, "BeepHz", _numBeep);
        AddRow(panel, "FlashFrames", _numFlash);

        _btnStart.Width = 296;
        _btnStart.Margin = new Padding(0, 10, 0, 10);
        _btnStart.BackColor = Accent;
        _btnStart.ForeColor = Color.White;
        _btnStart.Font = new Font("Segoe UI Semibold", 11f);
        _btnStart.FlatAppearance.BorderSize = 0;
        _btnStart.Click += (_, _) => Toggle();
        panel.Controls.Add(_btnStart);

        foreach (var l in new[] { _lblStatus, _lblStats, _lblNdi }) { l.Width = 296; panel.Controls.Add(l); }
        _lblStatus.Font = new Font("Segoe UI Semibold", 10f);
        _lblNdi.ForeColor = Color.FromArgb(150, 150, 160);

        Controls.Add(_preview);
        Controls.Add(panel);

        foreach (var r in Resolutions) _cmbRes.Items.Add(r.Label);
        foreach (var lang in Loc.Languages) _cmbLang.Items.Add(lang.Label);
        _cmbLang.SelectedIndex = Math.Max(0, Array.FindIndex(Loc.Languages, x => x.Code == Loc.Lang));
        _cmbLang.SelectedIndexChanged += (_, _) =>
        {
            Loc.SetLanguage(Loc.Languages[Math.Max(0, _cmbLang.SelectedIndex)].Code);
            _settings.Language = Loc.Lang;
            ApplyTexts();
        };
        foreach (var fr in FrameRate.Presets) _cmbFps.Items.Add(fr);

        _cmbRes.SelectedIndexChanged += (_, _) => OnResolutionChanged();
        _cmbFps.SelectedIndexChanged += (_, _) => UpdateDfEnabled();
        _chkAudio.CheckedChanged += (_, _) => _numBeep.Enabled = _chkAudio.Checked && _sender == null;

        LoadSettings();

        _ndiVersion = PatternSender.NdiVersion();
        ApplyTexts();
    }

    private string? _ndiVersion;

    /// <summary>Logo d'emet (recurs incrustat a l'exe).</summary>
    private static Image? LoadLogo()
    {
        try
        {
            using var st = typeof(MainForm).Assembly.GetManifestResourceStream("TimeTestNDI.Assets.emet_logo.png");
            if (st == null) return null;
            using var tmp = Image.FromStream(st);
            return new Bitmap(tmp);
        }
        catch { return null; }
    }

    /// <summary>Escriu tots els textos de la finestra en l'idioma actual (el patró NDI canvia en la propera emissió).</summary>
    private void ApplyTexts()
    {
        Text = Loc.T("WindowTitle");
        _title.Text = Loc.T("AppName");
        foreach (var (label, key) in _rowLabels) label.Text = Loc.T(key);
        _chkDf.Text = Loc.T("DropFrame");
        _chkAudio.Text = Loc.T("Audio");
        _btnStart.Text = Loc.T(_sender != null ? "Stop" : "Start");
        if (_sender == null) _lblStatus.Text = Loc.T(_statusKey);
        _lblNdi.Text = _ndiVersion != null ? Loc.F("NdiVersion", _ndiVersion) : Loc.T("NdiMissing");

        int sel = _cmbRes.SelectedIndex;
        _cmbRes.Items[Resolutions.Length - 1] = Loc.T("ResCustom");
        _cmbRes.Items[4] = $"1080 x 1920 ({Loc.T("ResVertical")})";
        if (sel >= 0 && _cmbRes.SelectedIndex != sel) _cmbRes.SelectedIndex = sel;
    }

    private void AddRow(Control parent, string labelKey, Control input)
    {
        var label = new Label { Text = Loc.T(labelKey), AutoSize = true, Margin = new Padding(0, 4, 0, 2) };
        _rowLabels.Add((label, labelKey));
        parent.Controls.Add(label);
        input.Width = 296;
        input.Margin = new Padding(0, 0, 0, 8);
        input.BackColor = BgInput;
        input.ForeColor = Fg;
        parent.Controls.Add(input);
    }

    private void LoadSettings()
    {
        _txtName.Text = _settings.Name;
        _txtGroups.Text = _settings.Groups;
        _numW.Value = Math.Clamp(_settings.Width, (int)_numW.Minimum, (int)_numW.Maximum);
        _numH.Value = Math.Clamp(_settings.Height, (int)_numH.Minimum, (int)_numH.Maximum);
        int ri = Array.FindIndex(Resolutions, r => r.W == _settings.Width && r.H == _settings.Height);
        _cmbRes.SelectedIndex = ri >= 0 ? ri : Resolutions.Length - 1;
        int fi = Array.FindIndex(FrameRate.Presets, f => f.Label == _settings.Fps);
        _cmbFps.SelectedIndex = fi >= 0 ? fi : 6;
        _chkDf.Checked = _settings.DropFrame;
        _chkAudio.Checked = _settings.Audio;
        _numBeep.Value = Math.Clamp(_settings.BeepHz, (int)_numBeep.Minimum, (int)_numBeep.Maximum);
        _numFlash.Value = Math.Clamp(_settings.FlashFrames, (int)_numFlash.Minimum, (int)_numFlash.Maximum);
        UpdateDfEnabled();
    }

    private void SaveSettings()
    {
        _settings.Name = _txtName.Text;
        _settings.Groups = _txtGroups.Text;
        _settings.Width = (int)_numW.Value;
        _settings.Height = (int)_numH.Value;
        _settings.Fps = ((FrameRate)_cmbFps.SelectedItem!).Label;
        _settings.DropFrame = _chkDf.Checked;
        _settings.Audio = _chkAudio.Checked;
        _settings.BeepHz = (int)_numBeep.Value;
        _settings.FlashFrames = (int)_numFlash.Value;
        _settings.Language = Loc.Lang;
        _settings.Save();
    }

    private void OnResolutionChanged()
    {
        var r = Resolutions[_cmbRes.SelectedIndex];
        bool custom = r.W == 0;
        if (!custom)
        {
            _numW.Value = r.W;
            _numH.Value = r.H;
        }
        _numW.Enabled = _numH.Enabled = custom && _sender == null;
    }

    private void UpdateDfEnabled()
    {
        var fr = _cmbFps.SelectedItem is FrameRate f ? f : FrameRate.Presets[6];
        _chkDf.Enabled = fr.SupportsDropFrame && _sender == null;
    }

    private void Toggle()
    {
        if (_sender == null) StartSending();
        else StopSending("Stopped");
    }

    private void StartSending()
    {
        string name = _txtName.Text.Trim();
        if (name.Length == 0) { MessageBox.Show(this, Loc.T("NeedName"), Text); return; }

        // NDI i els formats de croma volen amplades parelles.
        int w = (int)_numW.Value & ~1, h = (int)_numH.Value & ~1;
        var fr = (FrameRate)_cmbFps.SelectedItem!;
        SaveSettings();

        var s = new SenderSettings(
            name, _txtGroups.Text.Trim(), w, h, fr,
            _chkDf.Checked && fr.SupportsDropFrame,
            _chkAudio.Checked, (int)_numBeep.Value, (int)_numFlash.Value,
            PreviewWidth: Math.Min(960, w));

        _sender = new PatternSender(s);
        _sender.PreviewReady += OnPreview;
        _sender.StatsUpdated += st => UI(() => ShowStats(st, fr));
        _sender.Failed += msg => UI(() =>
        {
            StopSending("Error");
            MessageBox.Show(this, msg, Loc.T("AppName"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        });
        _sender.Start();

        SetRunning(true);
        _lblStatus.Text = Loc.F("Live", w, h, fr.Label);
        _lblStatus.ForeColor = Color.FromArgb(255, 90, 90);
        _lblStats.Text = "";
    }

    private void StopSending(string statusKey)
    {
        var s = _sender;
        _sender = null;
        if (s != null)
        {
            s.PreviewReady -= OnPreview;
            s.Stop();
        }
        SetRunning(false);
        _statusKey = statusKey;
        _lblStatus.Text = Loc.T(statusKey);
        _lblStatus.ForeColor = Fg;
    }

    private void SetRunning(bool running)
    {
        foreach (Control c in new Control[] { _txtName, _txtGroups, _cmbRes, _cmbFps, _chkAudio, _numFlash })
            c.Enabled = !running;
        _numBeep.Enabled = !running && _chkAudio.Checked;
        OnResolutionChanged();
        UpdateDfEnabled();
        _btnStart.Text = Loc.T(running ? "Stop" : "Start");
        _btnStart.BackColor = running ? Live : Accent;
    }

    private void ShowStats(SenderStats st, FrameRate fr)
    {
        if (_sender == null) return;
        _lblStats.Text = Loc.F("Stats", st.FramesSent, st.MeasuredFps, fr.Fps, st.RenderMs, 1000.0 / fr.Fps,
                               st.Connections, st.LateFrames);
    }

    private void OnPreview(Bitmap bmp)
    {
        if (_closing || !IsHandleCreated) { bmp.Dispose(); return; }
        try
        {
            BeginInvoke(() =>
            {
                if (_closing) { bmp.Dispose(); return; }
                var old = _preview.Image;
                _preview.Image = bmp;
                old?.Dispose();
            });
        }
        catch (InvalidOperationException) { bmp.Dispose(); }
    }

    private void UI(Action a)
    {
        if (_closing || !IsHandleCreated) return;
        try { BeginInvoke(a); } catch (InvalidOperationException) { }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _closing = true;
        StopSending("Stopped");
        SaveSettings();
        base.OnFormClosing(e);
    }
}
