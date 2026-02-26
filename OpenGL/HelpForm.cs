using System.Drawing.Drawing2D;

public class HelpForm : Form
{
    private System.Windows.Forms.Timer _pulseTimer;
    private float _pulse;
    private Label _header;

    public HelpForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        TopMost = true;

        BackColor = Color.FromArgb(10, 12, 20);
        Width = 380;
        Height = 630;

        DoubleBuffered = true;
        _pulseTimer = new System.Windows.Forms.Timer();
        _pulseTimer.Interval = 16;
        _pulseTimer.Tick += PulseTimer_Tick;

        _header = new Label
        {
            Dock = DockStyle.Top,
            Height = 45,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Consolas", 14, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 255, 200),   // startfarve, bliver hurtigt overskrevet
            BackColor = Color.FromArgb(15, 20, 30),
            Text = "┌─── MU/TH/ER 6000 ───┐"
        };
        Controls.Add(_header);

        string helpText = @"
        > mouse controls
            • LMB drag      => rotate camera
            • wheel scroll  => zoom in/out
            • click object  => select object

        > object movement
            • W / S         => move forward/back
            • A / D         => move left/right
            • Q / E         => move up/down

        > rotation
            • Simple arrow keys
            ↑ / ↓         => pitch up/down
            ← / →         => yaw left/right

        > scaling
            • + (plus)      => scale up
            • - (minus)     => scale down
            • R             => reset scale

        > camera
            • mouse drag    => orbit camera
            • wheel         => zoom

        > extra
            • Delete        => remove selected object
            • F1            => show this help window

         ──────────────────────────────────────────
            click anywhere to close this window
        ";

        var lbl = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            Font = new Font("Consolas", 8),
            ForeColor = Color.FromArgb(0, 255, 170),
            Padding = new Padding(10, 40, 10, 10),
            MaximumSize = new Size(390, 0),
            BackColor = Color.Transparent,
            Text = helpText
        };

        Controls.Add(lbl);

        // klik for at lukke
        Click += (s, e) => Close();
        _header.Click += (s, e) => Close();
        lbl.Click += (s, e) => Close();
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        Close();
    }

    // positionering af vinduet 
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        _pulseTimer.Start();

        var screen = Screen.FromControl(this);
        int x = screen.WorkingArea.X + (screen.WorkingArea.Width - this.Width) / 2;
        int y = screen.WorkingArea.Y + (screen.WorkingArea.Height - this.Height) / 2;

        this.Location = new Point(x, y);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        // Puls mellem 0 og 1 (styrer "åndedrættet")
        float glow = (float)(Math.Sin(_pulse) * 0.5 + 0.5);

        // Samme hue-beregning som i PulseTimer_Tick
        float hue = (_pulse * 40f) % 360f;          // 40 styrer hastigheden på farveskiftet
        Color rainbow = HsvToRgb(hue, 1f, 1f);      // fuld saturation og value

        // Skaler RGB med glow, så farven pulser i lysstyrke
        int r = (int)(rainbow.R * glow);
        int g = (int)(rainbow.G * glow);
        int b = (int)(rainbow.B * glow);

        using (var pen = new Pen(Color.FromArgb(r, g, b), 3))
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawRectangle(pen, 1, 1, Width - 3, Height - 3);
        }
    }


    private void PulseTimer_Tick(object sender, EventArgs e)
    {
        _pulse += 0.1f;

        // Beregn regnbuefarve ud fra _pulse
        float hue = (_pulse * 40f) % 360f;      // justér 40 for hurtigere/langsommere skift
        Color rainbow = HsvToRgb(hue, 1f, 1f);  // fuld saturation og value

        // Sæt farven på header-teksten
        if (_header != null)
            _header.ForeColor = rainbow;

        Invalidate();
    }

    // Hjælpefunktion: konverterer HSV til RGB (regnbuefarve)
    private Color HsvToRgb(float h, float s, float v)
    {
        // h: 0–360, s/v: 0–1
        int hi = (int)Math.Floor(h / 60f) % 6;
        float f = h / 60f - (float)Math.Floor(h / 60f);

        float p = v * (1f - s);
        float q = v * (1f - f * s);
        float t = v * (1f - (1f - f) * s);

        float r = 0, g = 0, b = 0;

        switch (hi)
        {
            case 0: r = v; g = t; b = p; break;
            case 1: r = q; g = v; b = p; break;
            case 2: r = p; g = v; b = t; break;
            case 3: r = p; g = q; b = v; break;
            case 4: r = t; g = p; b = v; break;
            case 5: r = v; g = p; b = q; break;
        }

        return Color.FromArgb(
            (int)(r * 255),
            (int)(g * 255),
            (int)(b * 255));
    }
}
