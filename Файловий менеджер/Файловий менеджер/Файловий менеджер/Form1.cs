using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Файловий_менеджер;

public sealed class Form1 : Form
{
    private readonly ComboBox cbDrives = new() { Name = "cbDrives", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ProgressBar pbDiskSpace = new ThemedProgressBar { Name = "pbDiskSpace" };
    private readonly Label lblDiskInfo = new() { Name = "lblDiskInfo", AutoSize = false };
    private readonly TreeView tvFolders = new() { Name = "tvFolders" };
    private readonly ComboBox cbExtensions = new() { Name = "cbExtensions", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label lblFolderStats = new() { Name = "lblFolderStats", AutoSize = false };
    private readonly ListBox lbFiles = new() { Name = "lbFiles" };
    private readonly Label lblFileInfo = new() { Name = "lblFileInfo", AutoSize = false };
    private readonly Button btnOpen = new() { Name = "btnOpen", Text = "Відкрити" };
    private readonly Button btnDelete = new() { Name = "btnDelete", Text = "Видалити" };
    private readonly Button btnRename = new() { Name = "btnRename", Text = "Змінити ім'я" };
    private readonly Button btnChangeExtension = new() { Name = "btnChangeExtension", Text = "Змінити розширення" };
    private readonly Button btnSearch = new() { Name = "btnSearch", Text = "Пошук" };

    private string? currentFolder;

    public Form1()
    {
        InitializeComponent();

        Load += Form1_Load;
        cbDrives.SelectedIndexChanged += cbDrives_SelectedIndexChanged;
        tvFolders.BeforeExpand += tvFolders_BeforeExpand;
        tvFolders.AfterSelect += tvFolders_AfterSelect;
        cbExtensions.SelectedIndexChanged += cbExtensions_SelectedIndexChanged;
        lbFiles.SelectedIndexChanged += lbFiles_SelectedIndexChanged;
        btnOpen.Click += btnOpen_Click;
        btnDelete.Click += btnDelete_Click;
        btnRename.Click += btnRename_Click;
        btnChangeExtension.Click += btnChangeExtension_Click;
        btnSearch.Click += btnSearch_Click;
    }

    private void InitializeComponent()
    {
        Text = "Файловий менеджер";
        ClientSize = new Size(1120, 680);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10F);

        var lblDrive = CreateLabel("Диск:", 18, 18, 80, 25);
        cbDrives.SetBounds(100, 16, 180, 30);
        pbDiskSpace.SetBounds(300, 18, 360, 24);
        lblDiskInfo.SetBounds(680, 14, 420, 40);

        tvFolders.SetBounds(18, 70, 370, 520);

        var lblExtension = CreateLabel("Тип файлів:", 410, 70, 120, 25);
        cbExtensions.SetBounds(530, 68, 180, 30);
        lblFolderStats.SetBounds(730, 64, 370, 55);
        lbFiles.SetBounds(410, 125, 360, 465);
        lblFileInfo.SetBounds(790, 125, 310, 200);

        btnOpen.SetBounds(410, 610, 110, 38);
        btnDelete.SetBounds(535, 610, 110, 38);
        btnRename.SetBounds(660, 610, 125, 38);
        btnChangeExtension.SetBounds(800, 610, 175, 38);
        btnSearch.SetBounds(990, 610, 110, 38);

        Controls.AddRange(new Control[]
        {
            lblDrive, cbDrives, pbDiskSpace, lblDiskInfo, tvFolders, lblExtension,
            cbExtensions, lblFolderStats, lbFiles, lblFileInfo, btnOpen, btnDelete,
            btnRename, btnChangeExtension, btnSearch
        });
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

    private void Form1_Load(object? sender, EventArgs e)
    {
        Theme.Apply(this);
        LoadDrives();
    }

    private void LoadDrives()
    {
        cbDrives.Items.Clear();
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
        {
            cbDrives.Items.Add(drive);
        }

        if (cbDrives.Items.Count > 0)
        {
            cbDrives.SelectedIndex = 0;
        }
    }

    private void cbDrives_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (cbDrives.SelectedItem is not DriveInfo drive)
        {
            return;
        }

        ShowDiskInfo(drive);
        tvFolders.Nodes.Clear();

        var root = new TreeNode(drive.Name) { Tag = drive.RootDirectory.FullName };
        AddDummyIfNeeded(root);
        tvFolders.Nodes.Add(root);
        root.Expand();
    }

    private void ShowDiskInfo(DriveInfo drive)
    {
        var total = drive.TotalSize;
        var free = drive.AvailableFreeSpace;
        var usedPercent = total == 0 ? 0 : (int)Math.Round((total - free) * 100D / total);

        pbDiskSpace.Value = Math.Clamp(usedPercent, pbDiskSpace.Minimum, pbDiskSpace.Maximum);
        lblDiskInfo.Text = $"Загалом: {FormatSize(total)} | Вільно: {FormatSize(free)} | Зайнято: {usedPercent}%";
    }

    private void tvFolders_BeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        if (e.Node?.Tag is not string path || !HasDummy(e.Node))
        {
            return;
        }

        e.Node.Nodes.Clear();
        LoadChildDirectories(e.Node, path);
    }

    private void tvFolders_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag is not string path)
        {
            return;
        }

        currentFolder = path;
        AnalyzeFolder(path);
    }

    private void LoadChildDirectories(TreeNode parent, string path)
    {
        try
        {
            foreach (var directory in Directory.GetDirectories(path).Select(item => new DirectoryInfo(item)))
            {
                if (HasHiddenOrSystemAttributes(directory))
                {
                    continue;
                }

                var node = new TreeNode(directory.Name)
                {
                    Tag = directory.FullName
                };
                AddDummyIfNeeded(node);
                parent.Nodes.Add(node);
            }
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (IOException)
        {
        }
    }

    private static void AddDummyIfNeeded(TreeNode node)
    {
        if (node.Tag is not string path)
        {
            return;
        }

        try
        {
            if (Directory.GetDirectories(path)
                .Select(item => new DirectoryInfo(item))
                .Any(directory => !HasHiddenOrSystemAttributes(directory)))
            {
                node.Nodes.Add(new TreeNode("...") { Tag = "__dummy__" });
            }
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (IOException)
        {
        }
    }

    private static bool HasDummy(TreeNode node) =>
        node.Nodes.Count == 1 && node.Nodes[0].Tag as string == "__dummy__";

    private void AnalyzeFolder(string path)
    {
        lbFiles.Items.Clear();
        lblFileInfo.Text = string.Empty;
        cbExtensions.Items.Clear();

        try
        {
            var files = new DirectoryInfo(path).GetFiles()
                .Where(file => !HasHiddenOrSystemAttributes(file))
                .ToList();
            var totalSize = files.Sum(file => SafeLength(file));
            var extensions = files
                .Select(file => string.IsNullOrWhiteSpace(file.Extension) ? "[без розширення]" : file.Extension.ToLowerInvariant())
                .Distinct()
                .OrderBy(extension => extension)
                .ToList();

            lblFolderStats.Text = $"Файлів: {files.Count} | Розмір: {FormatSize(totalSize)}";
            cbExtensions.Items.Add("Всі файли");
            foreach (var extension in extensions)
            {
                cbExtensions.Items.Add(extension);
            }

            cbExtensions.SelectedIndex = 0;
        }
        catch (UnauthorizedAccessException)
        {
            lblFolderStats.Text = "Немає доступу до папки.";
        }
        catch (IOException ex)
        {
            lblFolderStats.Text = ex.Message;
        }
    }

    private void cbExtensions_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (currentFolder is null)
        {
            return;
        }

        PopulateFiles(currentFolder);
    }

    private void PopulateFiles(string path)
    {
        lbFiles.Items.Clear();
        lblFileInfo.Text = string.Empty;

        var selectedExtension = cbExtensions.SelectedItem?.ToString() ?? "Всі файли";

        try
        {
            foreach (var file in new DirectoryInfo(path).GetFiles().Where(file => !HasHiddenOrSystemAttributes(file)))
            {
                var extension = string.IsNullOrWhiteSpace(file.Extension) ? "[без розширення]" : file.Extension.ToLowerInvariant();
                if (selectedExtension == "Всі файли" || selectedExtension == extension)
                {
                    lbFiles.Items.Add(new FileListItem(file.FullName));
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
            MessageBox.Show("Немає доступу до файлів цієї папки.", "Доступ заборонено", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (IOException ex)
        {
            MessageBox.Show(ex.Message, "Помилка читання", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void lbFiles_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (GetSelectedFilePath() is not { } path)
        {
            return;
        }

        try
        {
            var info = new FileInfo(path);
            lblFileInfo.Text = $"Файл: {info.FullName}{Environment.NewLine}" +
                               $"Створено: {info.CreationTime}{Environment.NewLine}" +
                               $"Змінено: {info.LastWriteTime}{Environment.NewLine}" +
                               $"Розмір: {FormatSize(info.Length)}{Environment.NewLine}" +
                               $"Атрибути: {info.Attributes}";
        }
        catch (IOException ex)
        {
            lblFileInfo.Text = ex.Message;
        }
    }

    private void btnDelete_Click(object? sender, EventArgs e)
    {
        if (GetSelectedFilePath() is not { } path)
        {
            MessageBox.Show("Оберіть файл для видалення.", "Файл не вибрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var result = MessageBox.Show($"Видалити файл?{Environment.NewLine}{path}", "Підтвердження", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (result != DialogResult.Yes)
        {
            return;
        }

        try
        {
            File.Delete(path);
            RefreshCurrentFolder();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            MessageBox.Show(ex.Message, "Не вдалося видалити", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnRename_Click(object? sender, EventArgs e)
    {
        if (GetSelectedFilePath() is not { } path)
        {
            MessageBox.Show("Оберіть файл для перейменування.", "Файл не вибрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var currentName = Path.GetFileName(path);
        var newName = PromptDialog.Show("Нове ім'я файлу:", "Перейменування", currentName);
        if (string.IsNullOrWhiteSpace(newName) || newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return;
        }

        MoveSelectedFile(path, Path.Combine(Path.GetDirectoryName(path)!, newName));
    }

    private void btnOpen_Click(object? sender, EventArgs e)
    {
        if (GetSelectedFilePath() is not { } path)
        {
            MessageBox.Show("Оберіть файл для відкриття.", "Файл не вибрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path)
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(ex.Message, "Не вдалося відкрити файл", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnChangeExtension_Click(object? sender, EventArgs e)
    {
        if (GetSelectedFilePath() is not { } path)
        {
            MessageBox.Show("Оберіть файл для зміни розширення.", "Файл не вибрано", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var extension = PromptDialog.Show("Нове розширення (.txt):", "Зміна розширення", Path.GetExtension(path));
        if (string.IsNullOrWhiteSpace(extension))
        {
            return;
        }

        extension = extension.StartsWith('.') ? extension : "." + extension;
        MoveSelectedFile(path, Path.ChangeExtension(path, extension));
    }

    private void MoveSelectedFile(string source, string destination)
    {
        try
        {
            if (File.Exists(destination))
            {
                MessageBox.Show("Файл із таким іменем уже існує.", "Конфлікт імен", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            File.Move(source, destination);
            RefreshCurrentFolder();
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            MessageBox.Show(ex.Message, "Не вдалося перейменувати", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnSearch_Click(object? sender, EventArgs e)
    {
        if (currentFolder is null)
        {
            MessageBox.Show("Спочатку оберіть папку.", "Папка не вибрана", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var form = new Form2(currentFolder);
        form.ShowDialog(this);
    }

    private string? GetSelectedFilePath() =>
        lbFiles.SelectedItem is FileListItem item ? item.FullPath : null;

    private void RefreshCurrentFolder()
    {
        if (currentFolder is null)
        {
            return;
        }

        AnalyzeFolder(currentFolder);
    }

    private static long SafeLength(FileInfo file)
    {
        try
        {
            return file.Length;
        }
        catch (IOException)
        {
            return 0;
        }
    }

    private static bool HasHiddenOrSystemAttributes(FileSystemInfo item)
    {
        try
        {
            const FileAttributes ignoredAttributes = FileAttributes.Hidden | FileAttributes.System;
            return (item.Attributes & ignoredAttributes) != 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return true;
        }
    }

    internal static string FormatSize(long bytes)
    {
        string[] units = ["Б", "КБ", "МБ", "ГБ", "ТБ"];
        var size = (double)bytes;
        var unit = 0;

        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return $"{size:0.##} {units[unit]}";
    }

    private sealed class FileListItem
    {
        public FileListItem(string fullPath) => FullPath = fullPath;

        public string FullPath { get; }

        public override string ToString() => Path.GetFileName(FullPath);
    }
}
