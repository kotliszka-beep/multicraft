using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.Json;

ApplicationConfiguration.Initialize();
Application.Run(new Main());

class Main : Form
{
    delegate bool EnumProc(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr p);
    [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

    class Bot { public StreamWriter Out; public int Pid; public IntPtr Win; public bool Hidden; }
    readonly ConcurrentDictionary<int, Bot> bots = new();
    readonly NumericUpDown count = new() { Minimum = 1, Maximum = 100, Value = 2, Width = 60 };
    readonly ListBox list = new() { Dock = DockStyle.Fill };
    readonly TextBox chat = new() { Dock = DockStyle.Bottom, PlaceholderText = "Type and press Enter: all instances say it (your own server only)" };
    List<string> names = new();
    static readonly string secret = Secret();
    static string Secret()
    {
        var f = Path.Combine(AppContext.BaseDirectory, "secret.txt");
        if (!File.Exists(f)) File.WriteAllText(f, Guid.NewGuid().ToString("N"));
        return File.ReadAllText(f).Trim();
    }
    static string Tag => "mc" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(secret))).ToLower()[..16];

    public Main()
    {
        Text = "MultiCraft"; Width = 620; Height = 520;
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        top.Controls.Add(count);
        Btn(top, "Launch", Launch);
        Btn(top, "Show selected", () => Show(true));
        Btn(top, "Hide selected", () => Show(false));
        Controls.Add(list); Controls.Add(new TextBox { Dock = DockStyle.Top, ReadOnly = true, Text = "For your public server, put this in its MOTD: " + Tag }); Controls.Add(top); Controls.Add(chat);
        list.DoubleClick += (_, _) => Show(true);
        chat.KeyDown += (_, e) => {
            if (e.KeyCode != Keys.Enter || chat.Text.Trim() == "") return;
            foreach (var b in bots.Values) try { b.Out.WriteLine(chat.Text); } catch { }
            chat.Clear(); e.SuppressKeyPress = true;
        };
        var timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (_, _) => Refresh_(); timer.Start();
        new Thread(Listen) { IsBackground = true }.Start();
        // never leave invisible games running after the app closes
        FormClosing += (_, _) => { foreach (var b in bots.Values) if (b.Hidden) ShowWindow(b.Win, 5); };
    }

    void Btn(Control p, string t, Action a) { var b = new Button { Text = t, AutoSize = true }; b.Click += (_, _) => a(); p.Controls.Add(b); }

    void Listen()
    {
        var l = new TcpListener(IPAddress.Loopback, 25599); l.Start();
        while (true)
        {
            var c = l.AcceptTcpClient();
            new Thread(() => {
                int n = 0; Bot b = null;
                try {
                    var r = new StreamReader(c.GetStream());
                    var hello = r.ReadLine().Split(' ');
                    n = int.Parse(hello[0]);
                    b = new Bot { Pid = int.Parse(hello[1]), Out = new StreamWriter(c.GetStream()) { AutoFlush = true } };
                    bots[n] = b;
                    while (r.ReadLine() != null) { }
                } catch { }
                if (b != null) bots.TryRemove(new KeyValuePair<int, Bot>(n, b));
            }) { IsBackground = true }.Start();
        }
    }

    void Refresh_()
    {
        foreach (var b in bots.Values.Where(b => b.Win == IntPtr.Zero))
        {
            EnumWindows((h, _) => {
                GetWindowThreadProcessId(h, out var pid);
                var s = new System.Text.StringBuilder(64); GetClassName(h, s, 64);
                if (pid == b.Pid && s.ToString().StartsWith("GLFW")) { b.Win = h; return false; }
                return true;
            }, IntPtr.Zero);
            if (b.Win != IntPtr.Zero) { ShowWindow(b.Win, 0); b.Hidden = true; }
        }
        var items = bots.OrderBy(k => k.Key).Select(k => $"{k.Key}  {(k.Key <= names.Count ? names[k.Key - 1] : "")}  {(k.Value.Hidden ? "(hidden)" : "(visible)")}").ToArray();
        if (items.SequenceEqual(list.Items.Cast<string>())) return;
        var sel = list.SelectedIndex; list.Items.Clear(); list.Items.AddRange(items);
        if (sel < list.Items.Count) list.SelectedIndex = sel;
    }

    void Show(bool show)
    {
        if (list.SelectedItem is not string s || !bots.TryGetValue(int.Parse(s.Split(' ')[0]), out var b) || b.Win == IntPtr.Zero) return;
        ShowWindow(b.Win, show ? 5 : 0); b.Hidden = !show;
        if (show) SetForegroundWindow(b.Win);
    }

    static List<string> LoadNames(int n)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "accounts.json");
        var list = File.Exists(path) ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(path)) : new();
        string[] a = { "Swift", "Lazy", "Iron", "Mossy", "Frosty", "Lucky", "Sneaky", "Amber" }, z = { "Fox", "Creeper", "Otter", "Miner", "Panda", "Wolf", "Badger", "Owl" };
        var r = Random.Shared;
        while (list.Count < n)
        {
            var name = a[r.Next(a.Length)] + z[r.Next(z.Length)] + r.Next(10, 999);
            if (!list.Contains(name)) list.Add(name);
        }
        File.WriteAllText(path, JsonSerializer.Serialize(list));
        return list;
    }

    async void Launch()
    {
        try
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PrismLauncher", "instances");
            var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "PrismLauncher", "prismlauncher.exe");
            if (!File.Exists(exe)) { var o = new OpenFileDialog { Title = "Find prismlauncher.exe", Filter = "exe|*.exe" }; if (o.ShowDialog() != DialogResult.OK) return; exe = o.FileName; }
            var pick = new FolderBrowserDialog { Description = "Pick your template instance folder", UseDescriptionForTitle = true, InitialDirectory = root };
            if (pick.ShowDialog() != DialogResult.OK) return;
            var mod = Path.Combine(AppContext.BaseDirectory, "multicraft-bridge.jar");
            int total = (int)count.Value; names = LoadNames(total);
            for (int i = 1; i <= total; i++)
            {
                if (bots.ContainsKey(i)) continue;
                var dir = Path.Combine(root, "mc-" + i);
                if (!Directory.Exists(dir)) Copy(pick.SelectedPath, dir);
                var cfg = Path.Combine(dir, "instance.cfg");
                File.WriteAllLines(cfg, File.ReadAllLines(cfg).Select(x => x.StartsWith("name=") ? "name=" + i : x).ToArray());
                var game = Path.Combine(dir, Directory.Exists(Path.Combine(dir, "minecraft")) ? "minecraft" : ".minecraft");
                Directory.CreateDirectory(Path.Combine(game, "mods"));
                File.Copy(mod, Path.Combine(game, "mods", "multicraft-bridge.jar"), true);
                File.WriteAllText(Path.Combine(game, "bot.txt"), i + "\n" + secret);
                var p = new ProcessStartInfo(exe);
                foreach (var arg in new[] { "--launch", "mc-" + i, "--offline", names[i - 1] }) p.ArgumentList.Add(arg);
                Process.Start(p);
                await Task.Delay(10000);
            }
        }
        catch (Exception e) { MessageBox.Show(e.Message); }
    }

    static void Copy(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        foreach (var d in Directory.GetDirectories(from))
        {
            var n = Path.GetFileName(d);
            if (n.StartsWith("_IAS") || n is "logs" or "crash-reports" or "saves" or ".fabric") continue;
            Copy(d, Path.Combine(to, n));
        }
        foreach (var f in Directory.GetFiles(to, "command_history.txt")) File.Delete(f);
        foreach (var f in Directory.GetFiles(to, "IAS*.jar")) File.Delete(f);
    }
}
