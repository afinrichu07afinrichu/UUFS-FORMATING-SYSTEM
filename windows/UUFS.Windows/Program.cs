using System.IO.Compression;
using System.Diagnostics;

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
    private readonly ComboBox drivePicker = new() { Width = 280, DropDownStyle = ComboBoxStyle.DropDownList };

    public MainForm()
    {
        Text = "UUFS — USB File Companion";
        Width = 900; Height = 680; MinimumSize = new Size(640, 500);
        BackColor = Color.FromArgb(7, 17, 31);
        ForeColor = Color.FromArgb(237, 245, 255);
        Font = new Font("Segoe UI", 10F);
        Padding = new Padding(18);

        var header = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = Color.FromArgb(12, 35, 54), Padding = new Padding(18, 12, 18, 10) };
        var title = new Label { Text = "UUFS", Dock = DockStyle.Top, Height = 48,
            Font = new Font("Segoe UI", 27, FontStyle.Bold), ForeColor = Color.FromArgb(94, 234, 212),
            TextAlign = ContentAlignment.MiddleLeft };
        var subtitle = new Label { Text = "UNIVERSAL USB FILE COMPANION  •  LOCAL BACKUP WORKSPACE", Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.FromArgb(125, 211, 252),
            TextAlign = ContentAlignment.MiddleLeft };
        header.Controls.Add(subtitle);
        header.Controls.Add(title);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(8, 12, 8, 8),
            WrapContents = true, BackColor = Color.FromArgb(7, 17, 31) };
        AddButton(buttons, "＋  Add files", AddFiles);
        AddButton(buttons, "▣  Add folder / USB", AddFolder);
        AddButton(buttons, "✦  Create backup ZIP", CreateBackup);
        AddButton(buttons, "↻  Refresh USB drives", RefreshUsbDrives);
        AddButton(buttons, "⚠  Format selected USB", FormatSelectedUsb);
        buttons.Controls.Add(drivePicker);
        RefreshUsbDrives();
        AddButton(buttons, "Clear selection", () => { selected.Clear(); RefreshItems(); });

        items.BackColor = Color.FromArgb(13, 31, 48);
        items.ForeColor = Color.FromArgb(226, 239, 250);
        items.BorderStyle = BorderStyle.FixedSingle;
        items.Font = new Font("Segoe UI", 10F);
        items.ItemHeight = 28;
        items.IntegralHeight = false;

        var warning = new Label { Dock = DockStyle.Bottom, Height = 72, Padding = new Padding(12),
            ForeColor = Color.FromArgb(255, 209, 138), BackColor = Color.FromArgb(28, 35, 43),
            Text = "SAFETY NOTE  •  Formatting permanently erases the selected removable drive. Back up and verify files first. Only Windows-detected removable drives are listed.",
            TextAlign = ContentAlignment.MiddleLeft };
        status.BackColor = Color.FromArgb(10, 25, 39);
        status.ForeColor = Color.FromArgb(94, 234, 212);
        status.Padding = new Padding(10, 0, 0, 0);
        status.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);

        Controls.Add(items);
        Controls.Add(warning);
        Controls.Add(status);
        Controls.Add(buttons);
        Controls.Add(header);
        status.Text = "Ready — files are processed locally on this PC.";

        var glow = new System.Windows.Forms.Timer { Interval = 1400 };
        var bright = false;
        glow.Tick += (_, _) =>
        {
            bright = !bright;
            title.ForeColor = bright ? Color.FromArgb(94, 234, 212) : Color.FromArgb(125, 211, 252);
        };
        glow.Start();
        FormClosed += (_, _) => glow.Dispose();
    }

    private static void AddButton(Control parent, string text, Action action)
    {
        var b = new Button
        {
            Text = text, AutoSize = true, Height = 40, MinimumSize = new Size(130, 40),
            Margin = new Padding(5), FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(14, 116, 144), ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand,
            Padding = new Padding(10, 4, 10, 4)
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(94, 234, 212);
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(21, 94, 117);
        b.FlatAppearance.MouseDownBackColor = Color.FromArgb(8, 87, 107);
        b.Click += (_, _) => action();
        parent.Controls.Add(b);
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


    private void RefreshUsbDrives()
    {
        drivePicker.Items.Clear();
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Removable))
        {
            try
            {
                var label = drive.IsReady ? drive.VolumeLabel : "Not ready";
                var size = drive.IsReady ? $"{drive.TotalSize / (1024d * 1024 * 1024):0.##} GB" : "Size unavailable";
                drivePicker.Items.Add(new UsbDriveChoice(drive.Name, label, size));
            }
            catch { /* A drive may be removed while the list is refreshed. */ }
        }
        if (drivePicker.Items.Count > 0) drivePicker.SelectedIndex = 0;
        status.Text = drivePicker.Items.Count == 0
            ? "No removable USB drives detected. Connect one and refresh."
            : $"{drivePicker.Items.Count} removable drive(s) detected. Verify the selected drive carefully.";
    }

    private void FormatSelectedUsb()
    {
        if (drivePicker.SelectedItem is not UsbDriveChoice choice)
        {
            MessageBox.Show(this, "Connect a removable USB drive and refresh the drive list.", "UUFS");
            return;
        }

        var root = choice.Root;
        var driveLetter = root.Length >= 2 && root[1] == ':' ? root[..1] : "";
        if (driveLetter.Length != 1 || !char.IsLetter(driveLetter[0]) ||
            string.Equals(driveLetter + @":\", Environment.SystemDirectory[..2], StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "This drive cannot be formatted by UUFS.", "UUFS");
            return;
        }

        var fs = Microsoft.VisualBasic.Interaction.InputBox(
            "Enter the file system exactly: exFAT, FAT32, or NTFS.",
            "Choose file system", "exFAT").Trim();
        if (!new[] { "exFAT", "FAT32", "NTFS" }.Contains(fs, StringComparer.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "No valid file system was selected. Choose exFAT, FAT32, or NTFS.", "UUFS");
            return;
        }
        fs = fs.ToUpperInvariant() == "EXFAT" ? "exFAT" : fs.ToUpperInvariant();

        var warning = $"ALL DATA ON THIS DRIVE WILL BE PERMANENTLY ERASED.\n\nDrive: {root}\nName: {choice.Label}\nCapacity: {choice.Size}\nFile system: {fs}\n\nBack up and verify all important files before continuing.";
        if (MessageBox.Show(this, warning, "Destructive operation — confirm drive", MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

        var typed = Microsoft.VisualBasic.Interaction.InputBox(
            $"To confirm the exact target, type {driveLetter.ToUpperInvariant()}.",
            "Final confirmation");
        if (!string.Equals(typed.Trim(), driveLetter, StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            var script = $"$ErrorActionPreference='Stop'; Format-Volume -DriveLetter '{driveLetter}' -FileSystem '{fs}' -NewFileSystemLabel 'UUFS' -Force -Confirm:$false";
            var start = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -Command \"" + script + "\"",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Normal
            };
            Process.Start(start);
            status.Text = $"Windows formatting was launched for {root}. Follow the administrator prompt and wait for completion.";
            MessageBox.Show(this, "The Windows format operation was launched. Do not unplug the drive while it is working. Refresh the drive list after it finishes.", "UUFS");
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            status.Text = "Formatting cancelled at the Windows administrator prompt.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "UUFS formatting error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private sealed record UsbDriveChoice(string Root, string Label, string Size)
    {
        public override string ToString() => $"{Root}  •  {Label}  •  {Size}";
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
