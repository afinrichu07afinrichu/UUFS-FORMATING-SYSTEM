using System.IO.Compression;

namespace UUFS.Windows;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private readonly ListBox items = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly Label status = new() { Dock = DockStyle.Bottom, Height = 48, TextAlign = ContentAlignment.MiddleLeft };
    private readonly List<string> selected = new();

    public MainForm()
    {
        Text = "UUFS — USB File Companion";
        Width = 760; Height = 560; MinimumSize = new Size(560, 420);
        BackColor = Color.FromArgb(7, 17, 31);
        ForeColor = Color.FromArgb(237, 245, 255);
        var title = new Label { Text = "UUFS  |  UNIVERSAL USB FILE SYSTEM", Dock = DockStyle.Top, Height = 62,
            Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.FromArgb(94, 234, 212),
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(18, 0, 0, 0) };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(12), WrapContents = true };
        AddButton(buttons, "Add files", AddFiles);
        AddButton(buttons, "Add folder / USB", AddFolder);
        AddButton(buttons, "Create backup ZIP", CreateBackup);
        AddButton(buttons, "Clear", () => { selected.Clear(); RefreshItems(); });
        var warning = new Label { Dock = DockStyle.Bottom, Height = 68, Padding = new Padding(14),
            ForeColor = Color.FromArgb(255, 209, 138), Text = "Safety: formatting is not included. Keep a second verified copy before any future format operation. USB access depends on Windows, the drive and permissions." };
        Controls.Add(items); Controls.Add(warning); Controls.Add(status); Controls.Add(buttons); Controls.Add(title);
        status.Text = "Ready — files are processed locally on this PC.";
    }

    private static void AddButton(Control parent, string text, Action action)
    {
        var b = new Button { Text = text, AutoSize = true, Height = 34, Margin = new Padding(5) };
        b.Click += (_, _) => action(); parent.Controls.Add(b);
    }

    private void AddFiles()
    {
        using var dialog = new OpenFileDialog { Multiselect = true, Title = "Choose files" };
        if (dialog.ShowDialog(this) == DialogResult.OK) { selected.AddRange(dialog.FileNames); RefreshItems(); }
    }

    private void AddFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "Choose a folder on this PC or an attached USB drive" };
        if (dialog.ShowDialog(this) == DialogResult.OK) { selected.Add(dialog.SelectedPath); RefreshItems(); }
    }

    private void RefreshItems()
    {
        items.Items.Clear();
        foreach (var path in selected.Distinct(StringComparer.OrdinalIgnoreCase)) items.Items.Add(path);
        status.Text = $"{items.Items.Count} selected item(s). Nothing is uploaded.";
    }

    private void CreateBackup()
    {
        if (selected.Count == 0) { MessageBox.Show(this, "Add files or a folder first."); return; }
        using var dialog = new SaveFileDialog { Filter = "ZIP archive (*.zip)|*.zip", FileName = "UUFS-backup.zip" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var destinationPath = Path.GetFullPath(dialog.FileName);
        foreach (var source in selected)
        {
            if (File.Exists(source) && string.Equals(Path.GetFullPath(source), destinationPath, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Choose a backup destination different from the selected source file.", "UUFS");
                return;
            }
            if (Directory.Exists(source))
            {
                var root = Path.GetFullPath(source).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (destinationPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "Choose a backup destination outside the selected source folder.", "UUFS");
                    return;
                }
            }
        }
        try
        {
            using var archive = ZipFile.Open(dialog.FileName, ZipArchiveMode.Create);
            var usedEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string UniqueEntry(string proposed)
            {
                var candidate = proposed;
                var index = 2;
                while (!usedEntries.Add(candidate))
                {
                    var directory = Path.GetDirectoryName(proposed)?.Replace('\\', '/');
                    var name = Path.GetFileNameWithoutExtension(proposed);
                    var extension = Path.GetExtension(proposed);
                    var renamed = $"{name} ({index++}){extension}";
                    candidate = string.IsNullOrEmpty(directory) ? renamed : $"{directory}/{renamed}";
                }
                return candidate;
            }
            foreach (var source in selected.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (File.Exists(source))
                    archive.CreateEntryFromFile(source, UniqueEntry(Path.GetFileName(source)), CompressionLevel.Optimal);
                else if (Directory.Exists(source))
                {
                    var root = Path.GetFullPath(source);
                    var rootName = new DirectoryInfo(root).Name;
                    foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                    {
                        var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
                        archive.CreateEntryFromFile(file, UniqueEntry($"{rootName}/{relative}"), CompressionLevel.Optimal);
                    }
                }
            }
            status.Text = "ZIP backup created. Extract and verify its contents before deleting originals.";
            MessageBox.Show(this, "Backup created. Please extract and verify the ZIP before relying on it.", "UUFS");
        }
        catch (Exception ex)
        {
            status.Text = "Backup failed.";
            MessageBox.Show(this, ex.Message, "UUFS backup error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
