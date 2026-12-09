using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new PlayerForm());
    }
}

internal sealed class PlayerForm : Form
{
    private readonly Color bg = Color.FromArgb(16, 19, 26);
    private readonly Color surface = Color.FromArgb(25, 30, 40);
    private readonly Color surface2 = Color.FromArgb(34, 41, 54);
    private readonly Color textColor = Color.FromArgb(242, 244, 248);
    private readonly Color muted = Color.FromArgb(154, 165, 181);
    private readonly Color accent = Color.FromArgb(139, 108, 255);
    private readonly Color teal = Color.FromArgb(93, 224, 194);
    private readonly string[] extensions = { ".3gp", ".avi", ".m2ts", ".m4v", ".mkv", ".mov", ".mp4", ".mpeg", ".mpg", ".mts", ".ts", ".webm", ".wmv" };

    private readonly TextBox folderBox = new TextBox();
    private readonly ComboBox recentBox = new ComboBox();
    private readonly NumericUpDown countBox = new NumericUpDown();
    private readonly CheckBox subfoldersBox = new CheckBox();
    private readonly CheckBox noRepeatBox = new CheckBox();
    private readonly ListBox fileList = new ListBox();
    private readonly Label status = new Label();
    private readonly Label countBadge = new Label();
    private List<string> files = new List<string>();
    private List<string> selected = new List<string>();
    private List<string> recentFolders = new List<string>();
    private Dictionary<string, object> history = new Dictionary<string, object>();
    private readonly Random random = new Random();

    private string AppDataDirectory { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RandomVideoPlayer"); } }
    private string SettingsPath { get { return Path.Combine(AppDataDirectory, "settings.json"); } }
    private string HistoryPath { get { return Path.Combine(AppDataDirectory, "draw_history.json"); } }

    public PlayerForm()
    {
        Text = "랜덤 영상 플레이어";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(780, 650);
        MinimumSize = new Size(820, 700);
        BackColor = bg;
        ForeColor = textColor;
        Font = new Font("Segoe UI", 9F);
        LoadData();
        BuildInterface();
        if (recentFolders.Count > 0)
        {
            folderBox.Text = recentFolders[0];
            RefreshVideos(false);
        }
    }

    private void BuildInterface()
    {
        Label eyebrow = LabelAt("PERSONAL VIDEO MIX", 28, 18, 260, 20, teal, 9F, true);
        Controls.Add(eyebrow);
        Controls.Add(LabelAt("랜덤 영상 플레이어", 28, 38, 550, 42, textColor, 22F, true));
        Controls.Add(LabelAt("보고 싶은 만큼 골라서, 편향 없이 가볍게 재생해요.", 30, 80, 560, 24, muted, 9F, false));

        Panel folderCard = Card(26, 115, 728, 112);
        Controls.Add(folderCard);
        folderCard.Controls.Add(LabelAt("영상 폴더", 18, 12, 200, 20, textColor, 10F, true));
        folderCard.Controls.Add(LabelAt("최근 경로는 오른쪽 메뉴에서 바로 선택할 수 있어요.", 18, 34, 460, 18, muted, 8.5F, false));
        folderBox.SetBounds(18, 63, 360, 32);
        StyleTextBox(folderBox);
        folderBox.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        folderBox.Width = 360;
        folderCard.Controls.Add(folderBox);
        recentBox.DropDownStyle = ComboBoxStyle.DropDownList;
        recentBox.SetBounds(388, 63, 205, 32);
        recentBox.BackColor = Color.FromArgb(19, 24, 33);
        recentBox.ForeColor = textColor;
        recentBox.FlatStyle = FlatStyle.Flat;
        recentBox.Items.Add("최근 경로");
        foreach (string recent in recentFolders) recentBox.Items.Add(recent);
        recentBox.SelectedIndex = 0;
        recentBox.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        recentBox.SelectedIndexChanged += delegate { if (recentBox.SelectedIndex > 0) { folderBox.Text = recentBox.SelectedItem.ToString(); RefreshVideos(true); } };
        folderCard.Controls.Add(recentBox);
        Button browseButton = ButtonAt("폴더 찾기", 603, 63, 105, 32, false);
        browseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        browseButton.Click += ChooseFolder;
        folderCard.Controls.Add(browseButton);
        folderBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        folderBox.Width = 360;

        Panel settingsCard = Card(26, 239, 728, 112);
        Controls.Add(settingsCard);
        settingsCard.Controls.Add(LabelAt("재생 설정", 18, 12, 200, 20, textColor, 10F, true));
        settingsCard.Controls.Add(LabelAt("개수", 18, 46, 50, 28, muted, 9F, false));
        countBox.Minimum = 1;
        countBox.Maximum = 9999;
        countBox.Value = 1;
        countBox.SetBounds(74, 43, 70, 30);
        countBox.BackColor = Color.FromArgb(19, 24, 33);
        countBox.ForeColor = textColor;
        countBox.BorderStyle = BorderStyle.FixedSingle;
        settingsCard.Controls.Add(countBox);
        subfoldersBox.Text = "하위 폴더 포함";
        StyleCheck(subfoldersBox);
        subfoldersBox.SetBounds(174, 44, 145, 28);
        settingsCard.Controls.Add(subfoldersBox);
        Button refreshButton = ButtonAt("목록 새로고침", 594, 42, 114, 32, false);
        refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        refreshButton.Click += delegate { RefreshVideos(true); };
        settingsCard.Controls.Add(refreshButton);
        Panel divider = new Panel();
        divider.BackColor = Color.FromArgb(48, 56, 71);
        divider.SetBounds(18, 79, 690, 1);
        divider.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        settingsCard.Controls.Add(divider);
        noRepeatBox.Text = "중복 방지";
        noRepeatBox.Checked = true;
        StyleCheck(noRepeatBox);
        noRepeatBox.SetBounds(18, 84, 115, 24);
        settingsCard.Controls.Add(noRepeatBox);
        settingsCard.Controls.Add(LabelAt("폴더의 영상을 한 바퀴씩 둘러본 뒤 다시 반복해요.", 137, 86, 480, 20, muted, 8.5F, false));

        Controls.Add(LabelAt("이번에 재생할 영상", 28, 365, 400, 25, textColor, 11F, true));
        countBadge.Text = "0개";
        countBadge.TextAlign = ContentAlignment.MiddleCenter;
        countBadge.BackColor = surface2;
        countBadge.ForeColor = teal;
        countBadge.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        countBadge.SetBounds(682, 362, 72, 27);
        countBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(countBadge);
        Panel listCard = Card(26, 398, 728, 174);
        listCard.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        Controls.Add(listCard);
        fileList.BorderStyle = BorderStyle.None;
        fileList.BackColor = surface;
        fileList.ForeColor = textColor;
        fileList.Font = new Font("Segoe UI", 9F);
        fileList.IntegralHeight = false;
        fileList.ItemHeight = 25;
        fileList.SetBounds(12, 10, 704, 154);
        fileList.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        listCard.Controls.Add(fileList);

        status.Text = "폴더를 선택하면 영상 목록을 불러옵니다.";
        status.ForeColor = muted;
        status.SetBounds(28, 584, 410, 26);
        status.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        Controls.Add(status);
        Button pickButton = ButtonAt("무작위로 다시 뽑기", 470, 580, 142, 38, false);
        pickButton.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        pickButton.Click += delegate { PickRandom(); };
        Controls.Add(pickButton);
        Button playButton = ButtonAt("▶  선택한 영상 재생", 622, 578, 132, 42, true);
        playButton.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
        playButton.Click += delegate { PlaySelected(); };
        Controls.Add(playButton);
    }

    private Panel Card(int x, int y, int w, int h)
    {
        Panel panel = new Panel();
        panel.SetBounds(x, y, w, h);
        panel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        panel.BackColor = surface;
        panel.BorderStyle = BorderStyle.FixedSingle;
        return panel;
    }

    private Label LabelAt(string value, int x, int y, int w, int h, Color color, float size, bool bold)
    {
        Label label = new Label();
        label.Text = value;
        label.SetBounds(x, y, w, h);
        label.ForeColor = color;
        label.BackColor = Color.Transparent;
        label.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
        label.AutoEllipsis = true;
        return label;
    }

    private Button ButtonAt(string value, int x, int y, int w, int h, bool primary)
    {
        Button button = new Button();
        button.Text = value;
        button.SetBounds(x, y, w, h);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = primary ? accent : surface2;
        button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI", primary ? 9F : 8.5F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
        return button;
    }

    private void StyleTextBox(TextBox box)
    {
        box.BackColor = Color.FromArgb(19, 24, 33);
        box.ForeColor = textColor;
        box.BorderStyle = BorderStyle.FixedSingle;
    }

    private void StyleCheck(CheckBox box)
    {
        box.BackColor = surface;
        box.ForeColor = textColor;
        box.FlatStyle = FlatStyle.Flat;
        box.FlatAppearance.BorderColor = Color.FromArgb(70, 80, 98);
        box.Cursor = Cursors.Hand;
    }

    private void ChooseFolder(object sender, EventArgs e)
    {
        using (FolderBrowserDialog dialog = new FolderBrowserDialog())
        {
            dialog.Description = "영상 폴더 선택";
            if (Directory.Exists(folderBox.Text)) dialog.SelectedPath = folderBox.Text;
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                folderBox.Text = dialog.SelectedPath;
                RefreshVideos(true);
            }
        }
    }

    private void RefreshVideos(bool showMessages)
    {
        string folder = folderBox.Text.Trim();
        if (!Directory.Exists(folder))
        {
            files.Clear(); selected.Clear(); fileList.Items.Clear(); countBadge.Text = "0개";
            status.Text = "폴더를 찾을 수 없습니다. 경로를 확인해 주세요.";
            if (showMessages) MessageBox.Show(this, "먼저 영상 폴더를 선택해 주세요.", "폴더 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        folder = Path.GetFullPath(folder);
        folderBox.Text = folder;
        RememberFolder(folder);
        SearchOption search = subfoldersBox.Checked ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        try
        {
            files = Directory.GetFiles(folder, "*.*", search)
                .Where(p => extensions.Contains(Path.GetExtension(p).ToLowerInvariant()))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            files.Clear();
            status.Text = "폴더를 읽지 못했습니다.";
            if (showMessages) MessageBox.Show(this, ex.Message, "폴더 읽기 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        selected.Clear(); fileList.Items.Clear(); countBadge.Text = "0개";
        status.Text = "영상 파일 " + files.Count + "개를 찾았습니다.";
        if (files.Count == 0 && showMessages) MessageBox.Show(this, "선택한 폴더에서 지원하는 영상 파일을 찾지 못했습니다.", "영상 없음", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void PickRandom()
    {
        if (files.Count == 0) { RefreshVideos(true); if (files.Count == 0) return; }
        int amount = Math.Min((int)countBox.Value, files.Count);
        if (noRepeatBox.Checked)
        {
            string folderKey = Normalize(folderBox.Text);
            Dictionary<string, string> byKey = files.ToDictionary(Normalize, p => p, StringComparer.OrdinalIgnoreCase);
            HashSet<string> seen = ReadHistory(folderKey).Where(byKey.ContainsKey).ToHashSetCompat(StringComparer.OrdinalIgnoreCase);
            List<string> remaining = files.Where(p => !seen.Contains(Normalize(p))).ToList();
            if (remaining.Count == 0) { seen.Clear(); remaining = new List<string>(files); }
            if (remaining.Count >= amount)
            {
                selected = Sample(remaining, amount);
                foreach (string path in selected) seen.Add(Normalize(path));
            }
            else
            {
                selected = Sample(remaining, remaining.Count);
                HashSet<string> already = selected.Select(Normalize).ToHashSetCompat(StringComparer.OrdinalIgnoreCase);
                List<string> nextCycle = files.Where(p => !already.Contains(Normalize(p))).ToList();
                List<string> extra = Sample(nextCycle, amount - selected.Count);
                selected.AddRange(extra);
                seen = extra.Select(Normalize).ToHashSetCompat(StringComparer.OrdinalIgnoreCase);
            }
            WriteHistory(folderKey, seen);
        }
        else selected = Sample(files, amount);

        fileList.BeginUpdate(); fileList.Items.Clear();
        foreach (string path in selected) fileList.Items.Add(path);
        fileList.EndUpdate(); countBadge.Text = selected.Count + "개";
        status.Text = selected.Count + "개를 무작위로 선정했습니다." + (noRepeatBox.Checked ? " (중복 방지 기록 저장)" : "");
    }

    private List<string> Sample(IList<string> source, int amount)
    {
        List<string> pool = new List<string>(source);
        for (int i = 0; i < amount; i++)
        {
            int j = random.Next(i, pool.Count);
            string temp = pool[i]; pool[i] = pool[j]; pool[j] = temp;
        }
        return pool.Take(amount).ToList();
    }

    private void PlaySelected()
    {
        if (selected.Count == 0) { PickRandom(); if (selected.Count == 0) return; }
        try
        {
            string player = FindPotPlayer();
            if (player != null)
            {
                string directory = Path.Combine(Path.GetTempPath(), "RandomVideoPlayer");
                Directory.CreateDirectory(directory);
                string playlist = Path.Combine(directory, "playlist-" + Guid.NewGuid().ToString("N") + ".m3u8");
                using (StreamWriter writer = new StreamWriter(playlist, false, new UTF8Encoding(true)))
                {
                    writer.WriteLine("#EXTM3U");
                    foreach (string path in selected) writer.WriteLine(Path.GetFullPath(path));
                }
                Process.Start(new ProcessStartInfo(player, "\"" + playlist + "\"") { UseShellExecute = false });
                status.Text = "팟플레이어로 영상 " + selected.Count + "개를 열었습니다.";
            }
            else
            {
                foreach (string path in selected) Process.Start(new ProcessStartInfo(Path.GetFullPath(path)) { UseShellExecute = true });
                status.Text = "Windows 기본 앱으로 영상 " + selected.Count + "개를 열었습니다.";
            }
        }
        catch (Exception ex) { MessageBox.Show(this, "영상 재생기를 실행하지 못했습니다.\r\n\r\n" + ex.Message, "재생 오류", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private string FindPotPlayer()
    {
        string registered = FindRegisteredPotPlayer(Registry.CurrentUser) ?? FindRegisteredPotPlayer(Registry.LocalMachine);
        if (!String.IsNullOrEmpty(registered) && File.Exists(registered)) return registered;
        List<string> candidates = new List<string>();
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        candidates.AddRange(new[] {
            Path.Combine(pf, "DAUM", "PotPlayer", "PotPlayerMini64.exe"),
            Path.Combine(pf, "DAUM", "PotPlayer", "PotPlayerMini.exe"),
            Path.Combine(pf86, "DAUM", "PotPlayer", "PotPlayerMini64.exe"),
            Path.Combine(pf86, "DAUM", "PotPlayer", "PotPlayerMini.exe"),
            Path.Combine(local, "Programs", "DAUM", "PotPlayer", "PotPlayerMini64.exe"),
            Path.Combine(local, "Programs", "DAUM", "PotPlayer", "PotPlayerMini.exe")
        });
        foreach (string path in candidates) if (File.Exists(path)) return path;
        return null;
    }

    private string FindRegisteredPotPlayer(RegistryKey root)
    {
        string[] keys = {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\PotPlayerMini64.exe",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\PotPlayerMini.exe"
        };
        foreach (string key in keys)
        {
            try
            {
                using (RegistryKey app = root.OpenSubKey(key))
                {
                    if (app != null)
                    {
                        string value = app.GetValue(null) as string;
                        if (!String.IsNullOrEmpty(value)) return value.Trim('"');
                    }
                }
            }
            catch { }
        }
        return null;
    }

    private void LoadData()
    {
        try
        {
            Dictionary<string, object> settings = ReadObject(SettingsPath);
            object value;
            if (settings.TryGetValue("recent_folders", out value))
            {
                IEnumerable list = value as IEnumerable;
                if (list != null) foreach (object item in list) if (item is string && Directory.Exists((string)item)) recentFolders.Add((string)item);
            }
        }
        catch { }
        try { history = ReadObject(HistoryPath); } catch { history = new Dictionary<string, object>(); }
    }

    private void RememberFolder(string folder)
    {
        recentFolders = recentFolders.Where(p => !String.Equals(Normalize(p), Normalize(folder), StringComparison.OrdinalIgnoreCase)).ToList();
        recentFolders.Insert(0, folder); recentFolders = recentFolders.Take(8).ToList();
        Directory.CreateDirectory(AppDataDirectory);
        WriteObject(SettingsPath, new Dictionary<string, object> { { "recent_folders", recentFolders } });
        int index = recentBox.SelectedIndex;
        recentBox.Items.Clear(); recentBox.Items.Add("최근 경로");
        foreach (string path in recentFolders) recentBox.Items.Add(path);
        recentBox.SelectedIndex = 0;
    }

    private List<string> ReadHistory(string folderKey)
    {
        object value;
        if (!history.TryGetValue(folderKey, out value)) return new List<string>();
        IEnumerable list = value as IEnumerable;
        if (list == null) return new List<string>();
        List<string> result = new List<string>();
        foreach (object item in list) if (item is string) result.Add((string)item);
        return result;
    }

    private void WriteHistory(string folderKey, HashSet<string> seen)
    {
        history[folderKey] = seen.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
        Directory.CreateDirectory(AppDataDirectory);
        WriteObject(HistoryPath, history);
    }

    private static Dictionary<string, object> ReadObject(string path)
    {
        if (!File.Exists(path)) return new Dictionary<string, object>();
        JavaScriptSerializer serializer = new JavaScriptSerializer();
        return serializer.Deserialize<Dictionary<string, object>>(File.ReadAllText(path, Encoding.UTF8)) ?? new Dictionary<string, object>();
    }

    private static void WriteObject(string path, object value)
    {
        JavaScriptSerializer serializer = new JavaScriptSerializer();
        File.WriteAllText(path, serializer.Serialize(value), new UTF8Encoding(false));
    }

    private static string Normalize(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToLowerInvariant();
    }
}

internal static class SetExtensions
{
    public static HashSet<T> ToHashSetCompat<T>(this IEnumerable<T> values, IEqualityComparer<T> comparer)
    {
        return new HashSet<T>(values, comparer);
    }
}
