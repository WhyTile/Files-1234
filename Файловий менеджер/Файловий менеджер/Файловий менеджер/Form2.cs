using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Файловий_менеджер;

public sealed class Form2 : Form
{
    private readonly string searchRoot;
    private readonly TextBox txtPattern = new() { Text = "*", Name = "txtPattern" };
    private readonly TextBox txtMinSize = new() { Name = "txtMinSize" };
    private readonly TextBox txtMaxSize = new() { Name = "txtMaxSize" };
    private readonly DateTimePicker dtFrom = new() { Name = "dtFrom", Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    private readonly DateTimePicker dtTo = new() { Name = "dtTo", Format = DateTimePickerFormat.Short, ShowCheckBox = true };
    private readonly CheckedListBox clbAttributes = new() { Name = "clbAttributes", CheckOnClick = true };
    private readonly Button btnFind = new() { Name = "btnFind", Text = "Шукати" };
    private readonly ListBox lbResults = new() { Name = "lbResults" };
    private readonly Label lblRoot = new() { Name = "lblRoot", AutoSize = false };
    private readonly Label lblStatus = new() { Name = "lblStatus", AutoSize = false };

    public Form2(string folderPath)
    {
        searchRoot = folderPath;
        InitializeComponent();

        Load += Form2_Load;
        btnFind.Click += btnFind_Click;
        lbResults.SelectedIndexChanged += lbResults_SelectedIndexChanged;
    }

    private void InitializeComponent()
    {
        Text = "Пошук файлів";
        ClientSize = new Size(880, 560);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10F);

        lblRoot.SetBounds(18, 15, 840, 35);
        lblRoot.Text = $"Папка: {searchRoot}";

        AddLabeledControl("Шаблон імені:", txtPattern, 18, 62, 160);
        AddLabeledControl("Розмір від (байт):", txtMinSize, 18, 105, 160);
        AddLabeledControl("Розмір до (байт):", txtMaxSize, 18, 148, 160);
        AddLabeledControl("Створено від:", dtFrom, 18, 191, 160);
        AddLabeledControl("Створено до:", dtTo, 18, 234, 160);

        var lblAttributes = CreateLabel("Атрибути:", 18, 278, 160, 25);
        clbAttributes.SetBounds(180, 278, 220, 100);
        clbAttributes.Items.AddRange(new object[]
        {
            FileAttributes.Archive,
            FileAttributes.Hidden,
            FileAttributes.ReadOnly,
            FileAttributes.System
        });

        btnFind.SetBounds(180, 395, 120, 38);
        lbResults.SetBounds(430, 62, 430, 420);
        lblStatus.SetBounds(430, 495, 430, 45);

        Controls.AddRange(new Control[] { lblRoot, lblAttributes, clbAttributes, btnFind, lbResults, lblStatus });
    }

    private void AddLabeledControl(string labelText, Control control, int x, int y, int labelWidth)
    {
        Controls.Add(CreateLabel(labelText, x, y + 3, labelWidth, 25));
        control.SetBounds(x + labelWidth + 2, y, 220, 30);
        Controls.Add(control);
    }

    private static Label CreateLabel(string text, int x, int y, int width, int height) =>
        new()
        {
            Text = text,
            AutoSize = false,
            Bounds = new Rectangle(x, y, width, height),
            ForeColor = Color.Red,
            BackColor = Color.Transparent
        };

    private void Form2_Load(object? sender, EventArgs e)
    {
        Theme.Apply(this);
    }

    private void btnFind_Click(object? sender, EventArgs e)
    {
        lbResults.Items.Clear();
        lblStatus.Text = "Пошук...";
        Cursor = Cursors.WaitCursor;

        try
        {
            var criteria = ReadCriteria();
            var count = 0;

            foreach (var file in EnumerateFilesSafe(searchRoot))
            {
                if (Matches(file, criteria))
                {
                    lbResults.Items.Add(new SearchResultItem(file.FullName));
                    count++;
                }
            }

            lblStatus.Text = $"Знайдено: {count}";
        }
        catch (ArgumentException ex)
        {
            lblStatus.Text = ex.Message;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private SearchCriteria ReadCriteria()
    {
        if (!long.TryParse(string.IsNullOrWhiteSpace(txtMinSize.Text) ? "0" : txtMinSize.Text, out var minSize) || minSize < 0)
        {
            throw new ArgumentException("Некоректний мінімальний розмір.");
        }

        long? maxSize = null;
        if (!string.IsNullOrWhiteSpace(txtMaxSize.Text))
        {
            if (!long.TryParse(txtMaxSize.Text, out var parsedMax) || parsedMax < minSize)
            {
                throw new ArgumentException("Некоректний максимальний розмір.");
            }

            maxSize = parsedMax;
        }

        var attributes = clbAttributes.CheckedItems.Cast<FileAttributes>().ToList();

        return new SearchCriteria(
            string.IsNullOrWhiteSpace(txtPattern.Text) ? "*" : txtPattern.Text,
            minSize,
            maxSize,
            dtFrom.Checked ? dtFrom.Value.Date : null,
            dtTo.Checked ? dtTo.Value.Date.AddDays(1).AddTicks(-1) : null,
            attributes);
    }

    private static IEnumerable<FileInfo> EnumerateFilesSafe(string root)
    {
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            var folder = pending.Pop();

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(folder).ToList();
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var file in files)
            {
                FileInfo info;
                try
                {
                    info = new FileInfo(file);
                }
                catch (Exception)
                {
                    continue;
                }

                yield return info;
            }

            IEnumerable<string> directories;
            try
            {
                directories = Directory.EnumerateDirectories(folder).ToList();
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (IOException)
            {
                continue;
            }

            foreach (var directory in directories)
            {
                pending.Push(directory);
            }
        }
    }

    private static bool Matches(FileInfo file, SearchCriteria criteria)
    {
        if (!FileSystemNameMatches(file.Name, criteria.Pattern))
        {
            return false;
        }

        if (file.Length < criteria.MinSize)
        {
            return false;
        }

        if (criteria.MaxSize is not null && file.Length > criteria.MaxSize.Value)
        {
            return false;
        }

        if (criteria.CreatedFrom is not null && file.CreationTime < criteria.CreatedFrom.Value)
        {
            return false;
        }

        if (criteria.CreatedTo is not null && file.CreationTime > criteria.CreatedTo.Value)
        {
            return false;
        }

        return criteria.Attributes.All(attribute => file.Attributes.HasFlag(attribute));
    }

    private static bool FileSystemNameMatches(string fileName, string pattern)
    {
        var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern)
            .Replace("\\*", ".*")
            .Replace("\\?", ".") + "$";

        return System.Text.RegularExpressions.Regex.IsMatch(
            fileName,
            regexPattern,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    private void lbResults_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lbResults.SelectedItem is SearchResultItem item)
        {
            lblStatus.Text = item.FullPath;
        }
    }

    private sealed record SearchCriteria(
        string Pattern,
        long MinSize,
        long? MaxSize,
        DateTime? CreatedFrom,
        DateTime? CreatedTo,
        List<FileAttributes> Attributes);

    private sealed class SearchResultItem
    {
        public SearchResultItem(string fullPath) => FullPath = fullPath;

        public string FullPath { get; }

        public override string ToString() => Path.GetFileName(FullPath);
    }
}
