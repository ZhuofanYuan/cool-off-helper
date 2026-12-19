using System;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;

[assembly:System.Reflection.AssemblyVersion("3.0.0.0")]
[assembly:System.Reflection.AssemblyProduct("Cool Off")]
class CoolOff : Form
{
    static int lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh"   ? 0
                      : System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? 2
                                                                                                           : 1;
    static string T(string zh, string en, string ja)
    {
        return lang == 0 ? zh : lang == 2 ? ja : en;
    }
    static string home = AppDomain.CurrentDomain.BaseDirectory;
    static string dir = Path.Combine(home, "Backups");
    static string game;
    static string pending = Path.Combine(dir, "ActiveGame.txt");
    static string ResolveGame(string input)
    {
        string p = input.Trim().Trim('"').Trim();
        Need(Regex.IsMatch(p, @"^(?:[a-zA-Z]:[\\/]|\\\\[^\\]+\\[^\\]+)"),
             T("请填写完整的游戏安装路径。", "Enter a full game path.", "ゲームのフルパスを入力してください。"));
        p = Path.GetFullPath(p);
        const string title = "PUKEY_GODDESS_SHOT_TRICK";
        if (File.Exists(p) &&
            String.Equals(Path.GetFileName(p), title + ".exe", StringComparison.OrdinalIgnoreCase))
            p = Path.GetDirectoryName(p);
        Need(
            File.Exists(Path.Combine(p, title + ".exe")),
            T("请选择包含 ", "Select the folder containing ", "次のファイルを含むフォルダーを選択してください  ") +
                title + T(".exe 的游戏根目录。", ".exe.", ".exe"));
        string f = Path.Combine(p, title, @"Content\Paks", title + "-Windows.ucas");
        Need(File.Exists(f) && File.Exists(Path.ChangeExtension(f, ".utoc")),
             T("该目录缺少游戏资源，请确认安装位置。", "Missing game data. Check the folder.",
               "ゲームデータが見つかりません。場所を確認してください。"));
        return f;
    }
    TextBox location = new TextBox();
    Button browse = new Button();
    Label caption = new Label();
    void Remember()
    {
        Directory.CreateDirectory(dir);
        File.WriteAllText(binding, stats);
        File.WriteAllText(pending, location.Text.Trim());
    }
    static string stats;
    static string binding = Path.Combine(dir, "ActiveStats.txt");
    static string FindStats()
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam\ActiveProcess"))
        {
            Need(k != null, T("请先启动 Steam 并登录。", "Start Steam and sign in.",
                              "Steam を起動し、ログインしてください。"));
            object raw = k.GetValue("ActiveUser");
            uint id = raw is int ? unchecked((uint)(int)raw) : 0;
            int pid = Convert.ToInt32(k.GetValue("pid", 0));
            Need(id != 0 && pid > 0,
                 T("未识别到当前账号，请登录 Steam 后重试。", "No active account. Sign in to Steam and retry.",
                   "Steam にログインしてからもう一度お試しください。"));
            using (var p = Process.GetProcessById(pid))
            {
                Need(p.ProcessName.Equals("steam", StringComparison.OrdinalIgnoreCase),
                     T("请等待 Steam 完成启动。", "Wait for Steam to finish starting.",
                       "Steam の起動が完了するまでお待ちください。"));
                string root = Path.GetDirectoryName(p.MainModule.FileName);
                return Cache(root, id);
            }
        }
    }
    static string Cache(string root, uint id)
    {
        Need(id != 0, T("请登录 Steam。", "Sign in to Steam.", "Steam にログインしてください。"));
        return Path.Combine(root, "appcache", "stats",
                            "UserGameStats_" + id.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                                "_4150720.bin");
    }
    static bool Done()
    {
        string current = FindStats();
        Need(String.Equals(current, stats, StringComparison.OrdinalIgnoreCase),
             T("已切换账号，请切回安装时的账号。", "Account changed. Switch back to the original account.",
               "インストール時のアカウントに戻してください。"));
        Need(File.Exists(current),
             T("请用当前账号启动一次游戏，退出并等待 Steam 同步后重试。",
               "Run the game once on this account, exit and let Steam sync.",
               "このアカウントでゲームを一度起動し、終了後に Steam の同期を待ってください。"));
        return ReadFlag(current);
    }
    static string Detect()
    {
        string f = FindStats();
        string name = Path.GetFileName(f).Split('_')[1];
        return T("Steam 已识别   ·   账号尾号 ", "Steam   ·   account ending in ", "Steam   ·   アカウント末尾 ") +
               name.Substring(Math.Max(0, name.Length - 4));
    }
    static string saves = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                                       @"AppData\LocalLow\AllianceArts\PUKEY_GODDESS_SHOT_TRICK");
    static string backup = Path.Combine(dir, "original.ucas");
    const string clean = "03a5b87ed0fb7629b01eb1ec83505112cb2949485d56c89b75fd157a1b198d4b",
                 mod = "84b8eb8473c37a8efd65fb90794e5a219debee59aeaeb0091c3dfb505dbc6a80";
    static string Hash(string f)
    {
        using (var s = File.OpenRead(f)) using (var h = SHA256.Create()) return BitConverter
            .ToString(h.ComputeHash(s))
            .Replace("-", "")
            .ToLowerInvariant();
    }
    static void Need(bool ok, string msg)
    {
        if (!ok)
            throw new Exception(msg);
    }
    static bool Running()
    {
        return Process.GetProcessesByName("PUKEY_GODDESS_SHOT_TRICK").Length > 0 ||
               Process.GetProcessesByName("PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping").Length > 0;
    }
    static bool ReadFlag(string path)
    {
        byte[] b = File.ReadAllBytes(path);
        string a = Encoding.ASCII.GetString(b);
        var m = Regex.Match(a, @"\x001\x00\x02data\x00(?=....\x00AchievementTimes\x00)", RegexOptions.Singleline);
        Need(a.StartsWith("\0cache\0", StringComparison.Ordinal) && m.Success,
             T("Steam 成就缓存暂时不可读", "Cannot read Steam achievement data yet.",
               "Steam の実績データを読み込めません。"));
        return (BitConverter.ToUInt32(b, m.Index + m.Length) & 512) != 0;
    }
    static void Swap(string source, string target, string before, string after, bool edit)
    {
        Need(Hash(source) == (edit ? clean : after),
             T("源文件与支持的版本不符", "Unsupported source file.", "対応していないファイルです。"));
        string tmp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.Copy(source, tmp);
        try
        {
            if (edit)
                using (var w = new BinaryWriter(File.Open(tmp, FileMode.Open, FileAccess.Write)))
                {
                    foreach (int offset in new[] { 39267148, 41131980 })
                        for (int i = 0; i < 3; i++)
                        {
                            w.BaseStream.Position = offset + 10 * i;
                            w.Write(-4);
                            w.Write(i == 2 ? 100 : 0);
                        }
                }
            Need(Hash(tmp) == after && Hash(target) == before,
                 T("校验失败或文件发生变化，已停止替换",
                   "File changed or verification failed. Replacement cancelled.",
                   "ファイル変更または検証失敗のため、置換を中止しました。"));
            Need(!Running(),
                 T("请退出游戏后再试", "Exit the game and retry.", "ゲームを終了して再試行してください。"));
            File.Replace(tmp, target, null);
            Need(Hash(target) == after,
                 T("写入后校验失败，请检查备份", "Verification failed after writing. Check the backup.",
                   "書き込み後の検証に失敗しました。バックアップを確認してください。"));
        }
        finally
        {
            if (File.Exists(tmp))
                File.Delete(tmp);
        }
    }

    static string pointer = Path.Combine(dir, "ActiveRun.txt");
    static string challenge
    {
        get {
            return Path.Combine(saves, "ChallengeData.sav");
        }
    }
    static string run;
    static int saved;
    static string key = "";
    static int Field(string s, byte[] b, string name, int missing)
    {
        int pos = s.IndexOf(name + "\0", StringComparison.Ordinal);
        if (pos < 0)
            return missing;
        int t = pos + name.Length + 1;
        Need(pos >= 4 && BitConverter.ToInt32(b, pos - 4) == name.Length + 1 &&
                 s.Substring(t + 4, 11) == "IntProperty" && BitConverter.ToInt32(b, t + 20) == 4,
             T("挑战存档字段格式不匹配", "Unexpected challenge field.", "チャレンジデータの項目が一致しません。"));
        return BitConverter.ToInt32(b, t + 25);
    }
    static int Round(byte[] b)
    {
        string s = Encoding.ASCII.GetString(b);
        Need(s.StartsWith("GVAS", StringComparison.Ordinal) &&
                 s.EndsWith("None\0\0\0\0\0", StringComparison.Ordinal) && Field(s, b, "GameLevel", 0) == 5 &&
                 Field(s, b, "SaveDataVersion", 0) == 19 && s.Contains("LastSavedTime"),
             T("挑战存档格式无法确认", "Unknown challenge save format.",
               "チャレンジのセーブ形式を認識できません。"));
        int n = Field(s, b, "ClearRoundIndex", 0), w = Field(s, b, "LevelWinCount", 0);
        int max = Field(s, b, "AlcoholMax", 0);
        if (n == 0 && w == 0 && max == 15 && Field(s, b, "Coins", -1) == 300 && !s.Contains("SearchState") &&
            !s.Contains("CurrentSkillItemIDs") && !s.Contains("EachRoundWinCounts"))
            return 0;
        if (n < 1 || n >= 99 || w < 1 || max < 1)
            return -1;
        return n;
    }
    static void BeginRun()
    {
        string id = Guid.NewGuid().ToString("N");
        run = Path.Combine(dir, id);
        Directory.CreateDirectory(run);
        saved = 0;
        key = "";
        File.WriteAllLines(pointer, new[] { id, stats });
        CaptureRound();
    }
    static void Resume()
    {
        run = null;
        saved = 0;
        key = "";
        if (!File.Exists(pointer))
            return;
        string[] lines = File.ReadAllLines(pointer);
        if (lines.Length != 2 || !Regex.IsMatch(lines[0], "^[0-9a-f]{32}$") || lines[1] != stats)
            return;
        run = Path.Combine(dir, lines[0]);
        if (!Directory.Exists(run))
        {
            run = null;
            return;
        }
        string f = Latest();
        if (f != null)
        {
            saved = Round(File.ReadAllBytes(f));
            key = Hash(f);
        }
    }
    static string Latest()
    {
        if (run == null)
            return null;
        return Directory.GetFiles(run, "*.sav")
            .Where(x => Regex.IsMatch(Path.GetFileName(x), @"^\d{19}-[0-9a-f]{64}\.sav$"))
            .OrderByDescending(x => x, StringComparer.Ordinal)
            .FirstOrDefault();
    }
    static void CaptureRound()
    {
        if (run == null || !File.Exists(challenge))
            return;
        byte[] b = File.ReadAllBytes(challenge);
        int n = Round(b);
        if (n <= 0)
            return;
        string h;
        using (var sha = SHA256.Create()) h =
            BitConverter.ToString(sha.ComputeHash(b)).Replace("-", "").ToLowerInvariant();
        if (key == h || n < saved)
            return;
        Need(Hash(challenge) == h, T("正在写入存档，稍后重试", "Save in progress. Retry shortly.",
                                     "セーブ中です。しばらくお待ちください。"));
        string path = Path.Combine(run, DateTime.UtcNow.Ticks.ToString("D19") + "-" + h + ".sav");
        File.WriteAllBytes(path + ".tmp", b);
        Need(Hash(path + ".tmp") == h,
             T("备份校验失败", "Backup verification failed.", "バックアップの検証に失敗しました。"));
        File.Move(path + ".tmp", path);
        saved = n;
        key = h;
    }
    static string Recover(string file, bool manual)
    {
        if (file == null)
            return T("未捕获可恢复的挑战轮次，保留当前存档。", "No checkpoint available. Save unchanged.",
                     "復元できる記録がないため、セーブはそのままです。");
        string h = Hash(file);
        if (!manual)
            Need(Path.GetFileNameWithoutExtension(file).EndsWith("-" + h, StringComparison.Ordinal),
                 T("轮次备份校验失败", "Checkpoint verification failed.", "進行記録の検証に失敗しました。"));
        int n = Round(File.ReadAllBytes(file));
        Need(n > 0, T("该文件没有可恢复的胜场", "No wins to restore in this file.",
                      "このファイルには復元できる勝利記録がありません。"));
        string current = Hash(challenge);
        if (Round(File.ReadAllBytes(challenge)) != 0)
            return T("当前挑战档不符合重置特征，未覆盖。", "No reset detected. Save unchanged.",
                     "初期化を確認できないため、変更しませんでした。");
        Need(!Running(), T("请先退出游戏", "Exit the game first.", "先にゲームを終了してください。"));
        Directory.CreateDirectory(dir);
        string before = Path.Combine(dir, "BeforeRecovery-" + Guid.NewGuid().ToString("N") + ".sav");
        File.Copy(challenge, before);
        Need(Hash(before) == current, T("现有挑战档变动，已取消写入", "Save changed. Write cancelled.",
                                        "セーブが変更されたため、書き込みを中止しました。"));
        Swap(file, challenge, current, h, false);
        return T("已恢复第 ", "Restored the save after win ", "復元した勝利数  ") + n +
               T(" 胜的存档。请从挑战模式继续。", ". Continue in challenge mode.",
                 "。チャレンジを再開してください。");
    }
    static string AutoRecover()
    {
        if (run == null || !File.Exists(challenge) || Latest() == null)
            return T("未找到本次挑战的有效轮次，未覆盖。", "No valid checkpoint this session. Save unchanged.",
                     "今回の有効な記録がないため、変更しませんでした。");
        Need(Done(), T("请登录原账号确认成就", "Sign in with the original account to confirm the unlock.",
                       "元のアカウントで実績を確認してください。"));
        if (Round(File.ReadAllBytes(challenge)) != 0)
            return T("当前挑战档没有重置，已保留。", "Challenge progress intact. No changes made.",
                     "進行状況が残っているため変更しませんでした。");
        byte[] bytes = File.ReadAllBytes(stats);
        string s = Encoding.ASCII.GetString(bytes);
        int p = s.IndexOf("AchievementTimes\0", StringComparison.Ordinal);
        Need(p >= 0, T("无法核对成就时间", "Cannot verify unlock time.", "解除時刻を確認できません。"));
        p += "AchievementTimes".Length + 1;
        while (p + 7 <= bytes.Length && bytes[p] == 2)
        {
            int e = s.IndexOf('\0', p + 1);
            if (e < 0 || e + 5 > bytes.Length)
                break;
            if (s.Substring(p + 1, e - p - 1) == "9")
            {
                DateTime time = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                                    .AddSeconds(BitConverter.ToUInt32(bytes, e + 1));
                double delta = (File.GetLastWriteTimeUtc(challenge) - time).TotalSeconds;
                if (delta < -30 || delta > 180)
                    return T("重置与成就时间不匹配，未覆盖。可手动恢复。",
                             "Reset time does not match. Use manual recovery if needed.",
                             "初期化時刻が一致しません。必要なら手動で復元してください。");
                return Recover(Latest(), false);
            }
            p = e + 5;
        }
        return T("无法核对成就时间，未覆盖。可手动恢复。",
                 "Unlock time unavailable. Manual recovery is available.",
                 "解除時刻が不明です。手動で復元できます。");
    }
    void Manual()
    {
        try
        {
            Need(!Running(), T("请先退出游戏并等待 Steam 同步完成。", "Exit the game and wait for Steam sync.",
                               "ゲームを終了し、Steam の同期を待ってください。"));
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = T("选择本人的备份或原始挑战档", "Select your challenge backup",
                                 "ご自身のチャレンジのバックアップを選択");
                dialog.Filter = T("挑战存档|*.sav", "Challenge saves|*.sav", "チャレンジデータ|*.sav");
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;
                string file = dialog.FileName;
                int n = Round(File.ReadAllBytes(file));
                Need(n > 0, T("所选文件不是有效的挑战进度", "Invalid challenge checkpoint.",
                              "有効な進行記録ではありません。"));
                if (MessageBox.Show(T("仅当当前挑战档为初始状态时，备份后恢复至第 ",
                                      "If the save is at its initial state, back it up and restore win ",
                                      "初期状態の場合に限り、バックアップ後に次の勝利数まで復元します  ") +
                                        n +
                                        T(" 胜。\n请确认这是本人存档。\n", ".\nConfirm this is your own save.\n",
                                          "。\nご自身のデータか確認してください。\n") +
                                        file,
                                    T("恢复挑战进度", "Recover challenge progress", "チャレンジの復元"),
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                    MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                    ShowState(Recover(file, true));
            }
        }
        catch (Exception ex)
        {
            ShowState(ex.Message);
        }
    }
    Button recover = new Button();
    DateTime? exited = null;

    static void Install()
    {
        Need(!Running(), T("请先退出游戏", "Exit the game first.", "先にゲームを終了してください。"));
        Need(Hash(game) == clean,
             T("游戏版本不同或已有其他修改，未覆盖", "Unsupported or modified game files. Nothing replaced.",
               "未対応または変更済みのため、置換しませんでした。"));
        Directory.CreateDirectory(dir);
        if (File.Exists(backup) && Hash(backup) != clean)
            throw new IOException(
                T("请换用空目录解压工具。", "Extract to a fresh folder.", "新しいフォルダーに展開してください。"));
        if (!File.Exists(backup))
            File.Copy(game, backup);
        Need(Hash(backup) == clean, T("原版备份校验失败", "Original file backup failed verification.",
                                      "元のファイルのバックアップを検証できません。"));
        string snap = Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(snap);
        if (Directory.Exists(saves))
            foreach (string f in Directory.GetFiles(saves, "*.sav"))
            {
                string copy = Path.Combine(snap, Path.GetFileName(f));
                File.Copy(f, copy);
                Need(Hash(copy) == Hash(f), T("存档变动，请重试", "Save changed. Please retry.",
                                              "セーブが変更されました。もう一度お試しください。"));
            }
        BeginRun();
        Swap(backup, game, clean, mod, true);
    }
    static void Restore()
    {
        if (Hash(game) != clean)
            Swap(backup, game, mod, clean, false);
    }
    Button scan = new Button();
    static string[] Discover(string root)
    {
        var libs = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var found = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        libs.Add(root);
        foreach (string sub in new[] { "steamapps", "config" })
            try
            {
                foreach (string line in File.ReadLines(Path.Combine(root, sub, "libraryfolders.vdf")))
                {
                    var m = Regex.Match(line, @"^\s*""(?:path|\d+)""\s+""([^""]+)""", RegexOptions.IgnoreCase);
                    if (m.Success)
                    {
                        string path = m.Groups[1].Value.Replace(@"\\", @"\");
                        if (Regex.IsMatch(path, @"^[A-Za-z]:[\\/]"))
                            libs.Add(path);
                    }
                }
            }
            catch
            {
            }
        foreach (string lib in libs)
            try
            {
                string apps = Path.Combine(lib, "steamapps");
                string text = File.ReadAllText(Path.Combine(apps, "appmanifest_4150720.acf"));
                if (!Regex.IsMatch(text, @"""appid""\s+""4150720""", RegexOptions.IgnoreCase))
                    continue;
                string name =
                    Regex.Match(text, @"""installdir""\s+""([^""]+)""", RegexOptions.IgnoreCase).Groups[1].Value;
                if (name.Length == 0 || name == "." || name == ".." ||
                    name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    continue;
                string folder = Path.GetFullPath(Path.Combine(apps, "common", name));
                ResolveGame(folder);
                found.Add(folder);
            }
            catch
            {
            }
        return found.ToArray();
    }
    static string SteamRoot()
    {
        try
        {
            return Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(FindStats())));
        }
        catch
        {
        }
        foreach (string k in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam",
                                     @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",
                                     @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam" })
            try
            {
                string p = Microsoft.Win32.Registry.GetValue(
                    k, k.StartsWith("HKEY_CURRENT_USER") ? "SteamPath" : "InstallPath", null) as string;
                if (!String.IsNullOrWhiteSpace(p) && File.Exists(Path.Combine(p, "steam.exe")))
                    return Path.GetFullPath(p);
            }
            catch
            {
            }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
    }

    readonly Color muted = Color.FromArgb(178, 194, 211), mint = Color.FromArgb(95, 232, 214);
    Label caption2 = new Label(), title = new Label(), status = new Label(), account = new Label(),
          note = new Label();
    TextBox info = new TextBox();
    Button apply = new Button(), uninstall = new Button();
    ComboBox language = new ComboBox();
    Timer timer = new Timer();
    bool active, won, busy, finished, stopping;
    int match;
    string result = "";
    void ShowState(string text)
    {
        info.Text = text.Replace("\r\n", "\n").Replace("\n", "\r\n");
    }
    void Place(Control c, int x, int y, int w, int h)
    {
        c.SetBounds(x, y, w, h);
        Controls.Add(c);
        Button b = c as Button;
        if (b != null)
        {
            b.UseMnemonic = false;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(69, 86, 109);
            b.Cursor = Cursors.Hand;
            b.BackColor = Color.FromArgb(33, 45, 65);
        }
    }
    void RefreshText()
    {
        title.Text = T("自我亵渎成就助手", "SELF-POLLUTION Achievement Helper", "SELF-POLLUTION 実績サポート");
        Text = "Cool Off   /   " + title.Text;
        browse.Text = T("浏览…", "Browse…", "参照…");
        scan.Text = T("重新识别", "Rescan", "再検索");
        recover.Text = T("恢复挑战档", "Recover save", "セーブ復元");
        uninstall.Text = T("卸载 Mod", "Uninstall mod", "Mod を解除");
        apply.Text = active ? T("辅助已启用", "Mod active", "適用中")
                            : T("备份并安装", "Back up and install", "バックアップして適用");
        caption2.Text = T("游戏目录", "Game directory", "ゲームフォルダー") +
                        (match == 1   ? T("   /   Steam 已识别", "   /   Found in Steam", "   /   Steam で検出")
                         : match == 2 ? T("   /   多个副本，请手动选择", "   /   Multiple copies, select one",
                                          "   /   複数の候補から選択")
                         : match < 0  ? T("   /   请手动选择", "   /   Select a folder", "   /   手動で選択")
                                      : "");
        status.Text = active ? (won ? T("已解锁", "Unlocked", "解除済み") : T("监测中", "Monitoring", "監視中"))
                      : finished ? T("已还原", "Restored", "復元済み")
                                 : T("准备", "Setup", "準備");
        note.Text = T("卸载仅还原游戏资源。备份保存在程序旁的 Backups 文件夹。",
                      "Uninstall restores game data. Backups stay in the Backups folder.",
                      "解除するとゲームが元に戻ります。Backups フォルダーは残ります。");
        try
        {
            account.Text = Detect();
        }
        catch
        {
            account.Text = T("请登录 Steam", "Sign in to Steam", "Steam にログインしてください");
        }
        if (!active && !finished)
            ShowState(T("退出游戏，核对目录后安装。普通味美思和普通龙舌兰的基础抽牌将改为冷静，主线和地狱 99 " +
                        "同时生效。\n请保持窗口开启。解锁后退出游戏，助手会还原资源，并检查挑战进度是否重置。",
                        "Exit the game and check its folder. The two standard drinks will draw Cool Off in " +
                        "story mode and 99 Showdowns.\nKeep this window open. After unlocking, exit the game so " +
                        "the helper can restore the original files and check for a challenge reset.",
                        "ゲームを終了し、場所を確認してください。通常酒2種の基本ドローを冷静（アイスピック）に変" +
                        "更します。ストーリーと99連戦の両方に適用されます。\n解除後はこの画面を開いたままゲーム" +
                        "を終了してください。元のファイルに戻し、進行状況を確認します。"));
        else if (finished)
            ShowState(result);
        UpdateButtons();
    }
    void UpdateButtons()
    {
        bool path = !String.IsNullOrWhiteSpace(location.Text);
        apply.Enabled = !busy && !active && path;
        uninstall.Enabled = !busy && (active || path);
        recover.Enabled = !active && !busy;
        browse.Enabled = scan.Enabled = !active && !busy;
        location.ReadOnly = active || busy;
    }
    void Locate()
    {
        string[] choices = Discover(SteamRoot());
        if (choices.Length == 1)
            location.Text = choices[0];
        match = choices.Length == 1 ? 1 : choices.Length > 1 ? 2 : -1;
        RefreshText();
    }
    void WaitState(string message)
    {
        busy = true;
        UpdateButtons();
        ShowState(message);
        Refresh();
    }
    void StartMonitor()
    {
        active = true;
        won = stopping = finished = false;
        exited = null;
        timer.Start();
        RefreshText();
    }
    void InstallClick()
    {
        if (active || busy)
            return;
        try
        {
            WaitState(T("正在验证并备份，请勿启动游戏。", "Verifying and backing up. Keep the game closed.",
                        "検証とバックアップ中です。起動しないでください。"));
            game = ResolveGame(location.Text);
            if (Hash(game) == mod)
            {
                Need(File.Exists(backup) && Hash(backup) == clean,
                     T("请从原安装目录启动助手。", "Use the original helper folder.",
                       "適用時のフォルダーから起動してください。"));
                stats = File.Exists(binding) ? File.ReadAllText(binding) : FindStats();
                Resume();
                StartMonitor();
                return;
            }
            stats = FindStats();
            if (Done())
            {
                ShowState(T("本账号已解锁，无需安装。仍可使用恢复挑战档功能。",
                            "Already unlocked. You can still recover a challenge save.",
                            "実績は解除済みです。セーブ復元は引き続き利用できます。"));
                return;
            }
            Need(!Running(), T("请先退出游戏。", "Exit the game first.", "先にゲームを終了してください。"));
            Need(Hash(game) == clean, T("游戏版本不匹配或资源已修改。", "Unsupported build or modified data.",
                                        "未対応のバージョンか変更済みのデータです。"));
            Remember();
            Install();
            StartMonitor();
        }
        catch (Exception ex)
        {
            ShowState(ex.Message);
        }
        finally
        {
            busy = false;
            UpdateButtons();
            if (active)
                Check();
        }
    }
    void RemoveClick()
    {
        if (busy)
            return;
        try
        {
            if (!active)
            {
                game = ResolveGame(location.Text);
                string digest = Hash(game);
                if (digest == clean)
                {
                    ShowState(T("原版资源校验通过，未安装此 Mod。", "Original data verified. No mod to remove.",
                                "元のデータを確認しました。解除する Mod はありません。"));
                    return;
                }
                Need(digest == mod, T("修改来源不明，未覆盖。", "Unrecognized changes. No files replaced.",
                                      "不明な変更のため上書きしません。"));
                if (File.Exists(binding))
                {
                    stats = File.ReadAllText(binding);
                    Resume();
                    try
                    {
                        won = Done();
                    }
                    catch
                    {
                    }
                }
            }
            if (MessageBox.Show(T("还原原版游戏资源？保留存档、备份和便携程序。",
                                  "Restore original game files? Saves, backups and the portable app will be kept.",
                                  "元のゲームファイルに戻しますか？セーブ、バックアップ、アプリは残ります。"),
                                uninstall.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            if (active && !won)
                try
                {
                    won = Done();
                }
                catch
                {
                }
            active = true;
            stopping = true;
            timer.Start();
            UpdateButtons();
            Finish();
        }
        catch (Exception ex)
        {
            ShowState(ex.Message);
        }
    }
    void Finish()
    {
        if (Running())
        {
            exited = null;
            ShowState(T("请正常退出游戏，保留本窗口，游戏关闭后将自动还原。",
                        "Exit the game normally. Keep this window open for restoration.",
                        "この画面を開いたままゲームを終了すると元に戻ります。"));
            return;
        }
        if (won)
        {
            if (!exited.HasValue)
                exited = DateTime.UtcNow;
            if ((DateTime.UtcNow - exited.Value).TotalSeconds < 12)
            {
                ShowState(T("等待存档和 Steam 同步，请勿启动游戏。",
                            "Waiting for saves and Steam sync. Keep the game closed.",
                            "セーブと同期を待っています。起動しないでください。"));
                return;
            }
        }
        timer.Stop();
        WaitState(
            T("正在还原并验证游戏资源…", "Restoring and verifying game data…", "ゲームデータを復元、検証中…"));
        try
        {
            Restore();
            result = T("已还原原版游戏资源。可关闭窗口。", "Original files restored. You may close the app.",
                       "元のファイルに戻しました。画面を閉じられます。");
            if (won)
                try
                {
                    result += "\n" + AutoRecover();
                }
                catch (Exception ex)
                {
                    result +=
                        "\n" +
                        T("请检查挑战备份。", "Check challenge backups. ", "バックアップを確認してください。") +
                        ex.Message;
                }
            File.Delete(pointer);
            File.Delete(pending);
            File.Delete(binding);
            active = false;
            finished = true;
            RefreshText();
        }
        catch (Exception ex)
        {
            ShowState(ex.Message + "\n" +
                      T("请检查备份，重试卸载。", "Check backups and retry uninstall.",
                        "バックアップを確認し、再度解除してください。"));
        }
        finally
        {
            busy = false;
            UpdateButtons();
        }
    }
    void Check()
    {
        if (busy || !active)
            return;
        try
        {
            if (!won && !stopping)
            {
                won = Done();
                if (won)
                    RefreshText();
                else
                    CaptureRound();
            }
            if (stopping || won)
            {
                Finish();
                return;
            }
            ShowState(T("保持窗口开启。解锁后请正常退出游戏，等待资源还原完成。\n本次已保护的挑战胜场数  ",
                        "Keep this window open. Exit the game after unlocking and wait for " +
                        "restoration.\nChallenge wins backed up this session   ",
                        "この画面を開いたまま実績を解除し、ゲームを終了して復元をお待ちください。\n今回保存した" +
                        "勝利数   ") +
                      saved);
        }
        catch (Exception ex)
        {
            ShowState(T("检测暂停，可手动卸载。\n", "Monitoring paused. Manual uninstall is available.\n",
                        "監視を一時停止中です。手動で解除できます。\n") +
                      ex.Message);
        }
    }

    public CoolOff()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        ClientSize = new Size(704, 488);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 10.5f);
        BackColor = Color.FromArgb(16, 24, 39);
        ForeColor = Color.White;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var logo = new PictureBox();
        logo.SizeMode = PictureBoxSizeMode.Zoom;
        using (var stream = typeof(CoolOff).Assembly.GetManifestResourceStream("logo.png")) using (
            var im = Image.FromStream(stream)) logo.Image = new Bitmap(im);
        Place(logo, 24, 20, 70, 70);
        Label brand = new Label();
        brand.Font = new Font("Segoe UI", 21, FontStyle.Bold);
        brand.Text = "Cool Off";
        Place(brand, 106, 13, 160, 46);
        Label ver = new Label();
        ver.Text = "v3.0.0";
        ver.ForeColor = mint;
        Place(ver, 258, 32, 86, 24);
        title.ForeColor = muted;
        Place(title, 109, 60, 380, 28);
        language.DropDownStyle = ComboBoxStyle.DropDownList;
        language.Items.AddRange(new object[] { "简体中文", "English", "日本語" });
        language.SelectedIndex = lang;
        Place(language, 513, 33, 163, 35);
        language.SelectedIndexChanged += (s, e) =>
        {
            lang = language.SelectedIndex;
            RefreshText();
            if (active && timer.Enabled)
                Check();
        };
        Place(caption2, 28, 110, 648, 26);
        location.BorderStyle = BorderStyle.FixedSingle;
        location.BackColor = Color.FromArgb(240, 246, 250);
        location.Font = new Font("Segoe UI", 12);
        Place(location, 28, 144, 425, 34);
        Place(scan, 463, 140, 102, 36);
        Place(browse, 574, 140, 102, 36);
        scan.Click += (s, e) => Locate();
        browse.Click += (s, e) =>
        {
            using (var pick = new FolderBrowserDialog())
            {
                pick.Description =
                    T("选择游戏主程序所在文件夹", "Select the folder containing the game executable",
                      "ゲーム本体のフォルダーを選択");
                pick.ShowNewFolderButton = false;
                if (pick.ShowDialog(this) == DialogResult.OK)
                    location.Text = pick.SelectedPath;
            }
        };
        location.TextChanged += (s, e) =>
        {
            if (!busy && !active)
            {
                match = 0;
                caption2.Text = T("游戏目录", "Game directory", "ゲームフォルダー");
                UpdateButtons();
            }
        };
        status.ForeColor = mint;
        Place(status, 28, 205, 160, 26);
        account.TextAlign = ContentAlignment.TopRight;
        account.ForeColor = muted;
        Place(account, 205, 205, 471, 26);
        info.Multiline = true;
        info.ReadOnly = true;
        info.BackColor = BackColor;
        info.ForeColor = Color.White;
        info.BorderStyle = BorderStyle.None;
        info.ScrollBars = ScrollBars.Vertical;
        Place(info, 28, 240, 648, 108);
        Place(apply, 28, 364, 240, 50);
        apply.BackColor = mint;
        apply.ForeColor = BackColor;
        apply.FlatAppearance.BorderSize = 0;
        apply.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        Place(recover, 280, 364, 190, 50);
        Place(uninstall, 482, 364, 194, 50);
        note.ForeColor = muted;
        note.Font = new Font("Segoe UI", 9.5f);
        Place(note, 28, 436, 650, 46);
        timer.Interval = 700;
        timer.Tick += (s, e) => Check();
        apply.Click += (s, e) => InstallClick();
        recover.Click += (s, e) => Manual();
        uninstall.Click += (s, e) => RemoveClick();
        FormClosing += (s, e) =>
        {
            if (busy || active)
            {
                e.Cancel = true;
                if (!busy)
                    RemoveClick();
            }
        };
        RefreshText();
        Shown += (s, e) =>
        {
            if (File.Exists(pending))
                try
                {
                    location.Text = File.ReadAllText(pending);
                    game = ResolveGame(location.Text);
                    if (Hash(game) == mod)
                    {
                        stats = File.Exists(binding) ? File.ReadAllText(binding) : "";
                        Resume();
                        StartMonitor();
                        Check();
                        return;
                    }
                    if (Hash(game) == clean)
                    {
                        File.Delete(binding);
                        File.Delete(pending);
                        location.Clear();
                    }
                }
                catch (Exception ex)
                {
                    ShowState(ex.Message);
                    return;
                }
            Locate();
        };
    }
    [STAThread]
    static void Main()
    {
        bool first;
        using (var mutex = new System.Threading.Mutex(true, "Local\\Ice99_4150720", out first))
        {
            if (!first)
            {
                MessageBox.Show(T("已有助手在运行。", "The helper is already running.", "既に起動しています。"));
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new CoolOff());
        }
    }
}

