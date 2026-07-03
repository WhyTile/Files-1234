using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Файловий_менеджер;

internal static class Theme
{
    public static readonly Color Background = Color.FromArgb(14, 10, 12);
    public static readonly Color Surface = Color.FromArgb(31, 34, 40);
    public static readonly Color SurfaceAlt = Color.FromArgb(39, 43, 51);
    public static readonly Color Border = Color.FromArgb(96, 46, 55);
    public static readonly Color Accent = Color.FromArgb(168, 54, 68);
    public static readonly Color AccentHover = Color.FromArgb(190, 66, 82);
    public static readonly Color AccentPressed = Color.FromArgb(120, 35, 45);
    public static readonly Color Text = Color.FromArgb(236, 238, 241);

    public static void Apply(Form form)
    {
        form.BackColor = Background;
        form.ForeColor = Text;
        form.Font = new Font("Segoe UI Variable Text", 10F, FontStyle.Regular);
        ApplyIcon(form);
        ApplyDarkTitleBar(form);
        ApplyBackground(form);
        ApplyControls(form);
    }

    public static void ApplyIcon(Form form)
    {
        var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if (icon is not null)
        {
            form.Icon = icon;
        }
    }

    private static void ApplyBackground(Form form)
    {
        var backgroundPath = Path.Combine(AppContext.BaseDirectory, "Assets", "background.png");
        if (!File.Exists(backgroundPath))
        {
            return;
        }

        form.BackgroundImage = Image.FromFile(backgroundPath);
        form.BackgroundImageLayout = ImageLayout.Zoom;
    }

    private static void ApplyControls(Control parent)
    {
        foreach (Control control in parent.Controls)
        {
            switch (control)
            {
                case Label label:
                    label.BackColor = Color.Transparent;
                    label.ForeColor = Text;
                    break;
                case Button button:
                    button.FlatStyle = FlatStyle.Flat;
                    button.UseVisualStyleBackColor = false;
                    button.BackColor = SurfaceAlt;
                    button.ForeColor = Text;
                    button.Cursor = Cursors.Hand;
                    button.FlatAppearance.BorderColor = Accent;
                    button.FlatAppearance.BorderSize = 1;
                    button.FlatAppearance.MouseOverBackColor = AccentHover;
                    button.FlatAppearance.MouseDownBackColor = AccentPressed;
                    break;
                case TreeView treeView:
                    treeView.BackColor = Surface;
                    treeView.ForeColor = Text;
                    treeView.LineColor = Border;
                    treeView.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case CheckedListBox checkedListBox:
                    checkedListBox.BackColor = Surface;
                    checkedListBox.ForeColor = Text;
                    checkedListBox.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case ListBox listBox:
                    listBox.BackColor = Surface;
                    listBox.ForeColor = Text;
                    listBox.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case ComboBox comboBox:
                    comboBox.BackColor = SurfaceAlt;
                    comboBox.ForeColor = Text;
                    comboBox.FlatStyle = FlatStyle.Flat;
                    break;
                case TextBox textBox:
                    textBox.BackColor = SurfaceAlt;
                    textBox.ForeColor = Text;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                    break;
                case DateTimePicker dateTimePicker:
                    dateTimePicker.CalendarMonthBackground = Surface;
                    dateTimePicker.CalendarForeColor = Text;
                    dateTimePicker.CalendarTitleBackColor = SurfaceAlt;
                    dateTimePicker.CalendarTitleForeColor = Text;
                    break;
                case ProgressBar progressBar:
                    progressBar.BackColor = Surface;
                    progressBar.ForeColor = Accent;
                    break;
            }

            if (control.HasChildren)
            {
                ApplyControls(control);
            }
        }
    }

    private static void ApplyDarkTitleBar(Form form)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
        {
            return;
        }

        var enabled = 1;
        _ = DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int attributeValue, int attributeSize);
}

internal sealed class ThemedProgressBar : ProgressBar
{
    public ThemedProgressBar()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Style = ProgressBarStyle.Continuous;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var bounds = ClientRectangle;
        using var backgroundBrush = new SolidBrush(Theme.Surface);
        using var borderPen = new Pen(Theme.Border);
        using var fillBrush = new SolidBrush(Theme.Accent);

        e.Graphics.Clear(Theme.Surface);
        e.Graphics.FillRectangle(backgroundBrush, bounds);

        var range = Maximum - Minimum;
        if (range > 0 && Value > Minimum)
        {
            var fillWidth = (int)Math.Round((Value - Minimum) / (double)range * bounds.Width);
            var fillBounds = new Rectangle(bounds.X, bounds.Y, Math.Max(1, fillWidth), bounds.Height);
            e.Graphics.FillRectangle(fillBrush, fillBounds);
        }

        var borderBounds = new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        e.Graphics.DrawRectangle(borderPen, borderBounds);
    }
}

internal sealed class PromptDialog : Form
{
    private readonly TextBox txtValue = new();
    private readonly Button btnOk = new() { Text = "OK", DialogResult = DialogResult.OK };
    private readonly Button btnCancel = new() { Text = "Скасувати", DialogResult = DialogResult.Cancel };

    private PromptDialog(string prompt, string title, string defaultValue)
    {
        Text = title;
        ClientSize = new Size(420, 145);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;

        var label = new Label
        {
            Text = prompt,
            Bounds = new Rectangle(12, 15, 390, 25),
            ForeColor = Theme.Text,
            BackColor = Color.Transparent
        };

        txtValue.SetBounds(12, 45, 390, 30);
        txtValue.Text = defaultValue;

        btnOk.SetBounds(220, 95, 85, 32);
        btnCancel.SetBounds(315, 95, 85, 32);

        Controls.AddRange(new Control[] { label, txtValue, btnOk, btnCancel });
        AcceptButton = btnOk;
        CancelButton = btnCancel;

        Theme.Apply(this);
    }

    public static string? Show(string prompt, string title, string defaultValue = "")
    {
        using var dialog = new PromptDialog(prompt, title, defaultValue);
        return dialog.ShowDialog() == DialogResult.OK ? dialog.txtValue.Text.Trim() : null;
    }
}
