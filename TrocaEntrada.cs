// TrocaEntrada — troca a entrada do monitor (DDC/CI, VCP 0x60) por atalho de teclado.
// Ícone na bandeja, Win32 puro (sem WinForms): user32 + shell32 + dxva2.
// Uso:
//   TrocaEntrada.exe            -> fica na bandeja escutando os atalhos
//   TrocaEntrada.exe --listar   -> mostra monitores e a entrada atual
//   TrocaEntrada.exe --set 11   -> troca para a entrada 0x11 e sai
//   TrocaEntrada.exe --parar    -> encerra a instância que está rodando
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

static class TrocaEntrada
{
    // ---------- Win32 ----------
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PHYSICAL_MONITOR { public IntPtr h; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string desc; }
    struct RECT { public int l, t, r, b; }
    struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MONITORINFOEX { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }
    struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }
    delegate bool MonEnumProc(IntPtr hMon, IntPtr hdc, IntPtr rc, IntPtr data);
    delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WNDCLASS
    {
        public uint style; public WndProc lpfnWndProc; public int cbClsExtra, cbWndExtra;
        public IntPtr hInstance, hIcon, hCursor, hbrBackground; public string lpszMenuName, lpszClassName;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NOTIFYICONDATA
    {
        public int cbSize; public IntPtr hWnd; public uint uID, uFlags, uCallbackMessage; public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
    }

    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonEnumProc cb, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr hMon, ref MONITORINFOEX mi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string dev, uint i, ref DISPLAY_DEVICE dd, uint flags);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjects(uint n, IntPtr[] h, bool all, uint ms, uint mask);
    [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr hwnd, uint min, uint max, uint remove);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int MessageBox(IntPtr h, string text, string cap, uint type);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClass(ref WNDCLASS wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(uint exStyle, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
    [DllImport("user32.dll")] static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string text);
    [DllImport("user32.dll")] static extern int TrackPopupMenu(IntPtr menu, uint flags, int x, int y, int r, IntPtr hWnd, IntPtr rect);
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIcon(uint msg, ref NOTIFYICONDATA d);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern uint ExtractIconEx(string file, int idx, IntPtr[] large, IntPtr[] small, uint n);
    [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(IntPtr name);
    [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);
    [DllImport("dxva2.dll")] static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr h, out uint n);
    [DllImport("dxva2.dll")] static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr h, uint n, [Out] PHYSICAL_MONITOR[] arr);
    [DllImport("dxva2.dll")] static extern bool DestroyPhysicalMonitors(uint n, PHYSICAL_MONITOR[] arr);
    [DllImport("dxva2.dll")] static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h, byte code, IntPtr type, out uint cur, out uint max);
    [DllImport("dxva2.dll")] static extern bool SetVCPFeature(IntPtr h, byte code, uint value);
    [DllImport("dxva2.dll")] static extern bool GetCapabilitiesStringLength(IntPtr h, out uint len);
    [DllImport("dxva2.dll", CharSet = CharSet.Ansi)] static extern bool CapabilitiesRequestAndCapabilitiesReply(IntPtr h, StringBuilder s, uint len);

    const byte VCP_INPUT = 0x60;
    const uint WM_HOTKEY = 0x0312, WM_CLOSE = 0x0010, WM_APP_TRAY = 0x8001, WM_LBUTTONUP = 0x0202, WM_RBUTTONUP = 0x0205;
    const uint MOD_NOREPEAT = 0x4000, QS_ALLINPUT = 0x04FF, PM_REMOVE = 1;
    const uint NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIF_MESSAGE = 1, NIF_ICON = 2, NIF_TIP = 4;
    const uint MF_STRING = 0, MF_CHECKED = 8, MF_SEPARATOR = 0x800, MF_GRAYED = 1;
    const uint TPM_RETURNCMD = 0x100, TPM_RIGHTBUTTON = 2, TPM_BOTTOMALIGN = 0x20;
    const int ID_NEXT = 1, ID_PREV = 2, ID_DIRECT = 100;
    const int CMD_INPUT = 1000, CMD_STARTUP = 2, CMD_CONFIG = 3, CMD_RELOAD = 4, CMD_EXIT = 5;
    const string RUN_KEY = @"Software\Microsoft\Windows\CurrentVersion\Run", APP = "TrocaEntrada";

    // ---------- Estado ----------
    static string cfgMonitor = "";
    static readonly List<uint> cfgInputs = new List<uint>();
    static readonly List<string> cfgNames = new List<string>();
    static string cfgNext = "Ctrl+Alt+Right", cfgPrev = "Ctrl+Alt+Left";
    static readonly List<KeyValuePair<uint, string>> cfgDirect = new List<KeyValuePair<uint, string>>();
    static readonly Dictionary<string, uint> lastSet = new Dictionary<string, uint>();
    static uint lastAny = 0xFFFFFFFF; // última entrada mandada (para o menu e a dica do ícone)
    static string iniPath, exePath;
    static IntPtr hwnd, hIcon;
    static uint wmTaskbarCreated;
    static WndProc wndProcRef; // mantém o delegate vivo

    class Mon { public IntPtr Handle; public string Id; }

    [STAThread]
    static int Main(string[] args)
    {
        exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
        iniPath = Path.Combine(Path.GetDirectoryName(exePath), "TrocaEntrada.ini");
        LoadConfig();
        string cmd = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        if (cmd != "") return RunCli(cmd, args);

        bool created;
        var mutex = new Mutex(true, @"Local\TrocaEntrada_Instancia", out created);
        if (!created) return 0; // já está rodando
        var stop = new EventWaitHandle(false, EventResetMode.ManualReset, @"Local\TrocaEntrada_Parar");

        SetProcessDPIAware();
        CreateHiddenWindow();
        wmTaskbarCreated = RegisterWindowMessage("TaskbarCreated");
        var small = new IntPtr[1];
        ExtractIconEx(exePath, 0, null, small, 1);
        hIcon = small[0];
        AddTrayIcon();
        RegisterAllHotkeys(true);
        // devolve a memória da inicialização ao Windows
        SetProcessWorkingSetSize(System.Diagnostics.Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));

        var handles = new[] { stop.SafeWaitHandle.DangerousGetHandle() };
        bool running = true;
        while (running)
        {
            uint r = MsgWaitForMultipleObjects(1, handles, false, 0xFFFFFFFF, QS_ALLINPUT);
            if (r == 0) break; // --parar
            if (r == 0xFFFFFFFF) Thread.Sleep(50); // espera falhou: não girar sem descanso
            MSG msg;
            while (PeekMessage(out msg, IntPtr.Zero, 0, 0, PM_REMOVE))
            {
                if (msg.message == 0x0012) { running = false; break; } // WM_QUIT
                TranslateMessage(ref msg);
                DispatchMessage(ref msg);
            }
        }
        RemoveTrayIcon();
        GC.KeepAlive(mutex);
        GC.KeepAlive(stop); // sem isto o GC fecha o evento, a espera falha e o laço usa um núcleo inteiro
        return 0;
    }

    // ---------- Janela oculta + bandeja ----------
    static void CreateHiddenWindow()
    {
        wndProcRef = WindowProc;
        var wc = new WNDCLASS { lpfnWndProc = wndProcRef, hInstance = GetModuleHandle(IntPtr.Zero), lpszClassName = "TrocaEntradaWnd" };
        RegisterClass(ref wc);
        hwnd = CreateWindowEx(0, "TrocaEntradaWnd", APP, 0, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, wc.hInstance, IntPtr.Zero);
    }

    static IntPtr WindowProc(IntPtr h, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            if (id == ID_NEXT) Cycle(+1);
            else if (id == ID_PREV) Cycle(-1);
            else if (id >= ID_DIRECT && id - ID_DIRECT < cfgDirect.Count) SetAll(cfgDirect[id - ID_DIRECT].Key);
            return IntPtr.Zero;
        }
        if (msg == WM_APP_TRAY)
        {
            uint ev = (uint)(lParam.ToInt64() & 0xFFFF);
            if (ev == WM_LBUTTONUP || ev == WM_RBUTTONUP) ShowMenu();
            return IntPtr.Zero;
        }
        if (msg == wmTaskbarCreated && wmTaskbarCreated != 0) { AddTrayIcon(); return IntPtr.Zero; } // Explorer reiniciou
        if (msg == WM_CLOSE) { PostQuitMessage(); return IntPtr.Zero; }
        return DefWindowProc(h, msg, wParam, lParam);
    }

    [DllImport("user32.dll", EntryPoint = "PostQuitMessage")] static extern void PostQuitMessageNative(int code);
    static void PostQuitMessage() { PostQuitMessageNative(0); }

    static NOTIFYICONDATA TrayData()
    {
        var d = new NOTIFYICONDATA();
        d.cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA));
        d.hWnd = hwnd; d.uID = 1;
        d.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
        d.uCallbackMessage = WM_APP_TRAY;
        d.hIcon = hIcon;
        string tip = "TrocaEntrada";
        if (lastAny != 0xFFFFFFFF) tip += " — " + InputName(lastAny);
        tip += "\n" + cfgNext + " / " + cfgPrev;
        d.szTip = tip.Length > 127 ? tip.Substring(0, 127) : tip;
        return d;
    }
    static void AddTrayIcon() { var d = TrayData(); Shell_NotifyIcon(NIM_ADD, ref d); }
    static void UpdateTrayIcon() { var d = TrayData(); Shell_NotifyIcon(NIM_MODIFY, ref d); }
    static void RemoveTrayIcon() { var d = TrayData(); Shell_NotifyIcon(NIM_DELETE, ref d); }

    static void ShowMenu()
    {
        uint current = lastAny;
        if (current == 0xFFFFFFFF) ForEachMonitor(m => { uint c, mx; if (GetVCPFeatureAndVCPFeatureReply(m.Handle, VCP_INPUT, IntPtr.Zero, out c, out mx)) current = c & 0xFF; });

        IntPtr menu = CreatePopupMenu();
        AppendMenu(menu, MF_STRING | MF_GRAYED, UIntPtr.Zero, "Trocar entrada do monitor:");
        for (int i = 0; i < cfgInputs.Count; i++)
            AppendMenu(menu, MF_STRING | (cfgInputs[i] == current ? MF_CHECKED : 0), (UIntPtr)(uint)(CMD_INPUT + i), "    " + InputName(cfgInputs[i]));
        AppendMenu(menu, MF_SEPARATOR, UIntPtr.Zero, null);
        AppendMenu(menu, MF_STRING | (IsStartupEnabled() ? MF_CHECKED : 0), (UIntPtr)(uint)CMD_STARTUP, "Iniciar com o Windows");
        AppendMenu(menu, MF_STRING, (UIntPtr)(uint)CMD_CONFIG, "Editar configurações...");
        AppendMenu(menu, MF_STRING, (UIntPtr)(uint)CMD_RELOAD, "Recarregar configurações");
        AppendMenu(menu, MF_SEPARATOR, UIntPtr.Zero, null);
        AppendMenu(menu, MF_STRING, (UIntPtr)(uint)CMD_EXIT, "Sair");

        POINT p; GetCursorPos(out p);
        SetForegroundWindow(hwnd); // necessário para o menu fechar ao clicar fora
        int cmd = TrackPopupMenu(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON | TPM_BOTTOMALIGN, p.x, p.y, 0, hwnd, IntPtr.Zero);
        PostMessage(hwnd, 0, IntPtr.Zero, IntPtr.Zero);
        DestroyMenu(menu);

        if (cmd >= CMD_INPUT && cmd - CMD_INPUT < cfgInputs.Count) SetAll(cfgInputs[cmd - CMD_INPUT]);
        else if (cmd == CMD_STARTUP) SetStartup(!IsStartupEnabled());
        else if (cmd == CMD_CONFIG) System.Diagnostics.Process.Start("notepad.exe", "\"" + iniPath + "\"");
        else if (cmd == CMD_RELOAD) { RegisterAllHotkeys(false); LoadConfig(); RegisterAllHotkeys(true); UpdateTrayIcon(); }
        else if (cmd == CMD_EXIT) PostQuitMessage();
    }

    // ---------- Iniciar com o Windows (HKCU\...\Run) ----------
    static bool IsStartupEnabled()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RUN_KEY))
            return k != null && k.GetValue(APP) != null;
    }
    static void SetStartup(bool on)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(RUN_KEY))
        {
            if (on) k.SetValue(APP, "\"" + exePath + "\"");
            else k.DeleteValue(APP, false);
        }
    }

    // ---------- Atalhos ----------
    static void RegisterAllHotkeys(bool on)
    {
        if (!on)
        {
            UnregisterHotKey(hwnd, ID_NEXT); UnregisterHotKey(hwnd, ID_PREV);
            for (int i = 0; i < cfgDirect.Count; i++) UnregisterHotKey(hwnd, ID_DIRECT + i);
            return;
        }
        var falhas = new List<string>();
        if (cfgInputs.Count > 1)
        {
            if (!Register(ID_NEXT, cfgNext)) falhas.Add(cfgNext);
            if (!Register(ID_PREV, cfgPrev)) falhas.Add(cfgPrev);
        }
        for (int i = 0; i < cfgDirect.Count; i++)
            if (!Register(ID_DIRECT + i, cfgDirect[i].Value)) falhas.Add(cfgDirect[i].Value);
        if (falhas.Count > 0)
            MessageBox(IntPtr.Zero, "Não consegui registrar: " + string.Join(", ", falhas) +
                "\n(atalho inválido ou já usado por outro programa — mude no TrocaEntrada.ini)", APP, 0x30);
    }

    static bool Register(int id, string combo)
    {
        uint mods, vk;
        if (!ParseHotkey(combo, out mods, out vk)) return false;
        return RegisterHotKey(hwnd, id, mods | MOD_NOREPEAT, vk);
    }

    static bool ParseHotkey(string s, out uint mods, out uint vk)
    {
        mods = 0; vk = 0;
        foreach (var raw in s.Split('+'))
        {
            string t = raw.Trim().ToLowerInvariant();
            switch (t)
            {
                case "ctrl": case "control": mods |= 2; continue;
                case "alt": mods |= 1; continue;
                case "shift": mods |= 4; continue;
                case "win": mods |= 8; continue;
                case "left": case "esquerda": vk = 0x25; continue;
                case "up": case "cima": vk = 0x26; continue;
                case "right": case "direita": vk = 0x27; continue;
                case "down": case "baixo": vk = 0x28; continue;
                case "pageup": vk = 0x21; continue;
                case "pagedown": vk = 0x22; continue;
                case "end": vk = 0x23; continue;
                case "home": vk = 0x24; continue;
                case "insert": vk = 0x2D; continue;
                case "delete": vk = 0x2E; continue;
                case "space": vk = 0x20; continue;
            }
            if (t.Length == 1 && char.IsLetterOrDigit(t[0])) { vk = char.ToUpperInvariant(t[0]); continue; }
            int f;
            if (t.StartsWith("f") && int.TryParse(t.Substring(1), out f) && f >= 1 && f <= 24) { vk = (uint)(0x6F + f); continue; }
            if (t.StartsWith("numpad") && int.TryParse(t.Substring(6), out f) && f >= 0 && f <= 9) { vk = (uint)(0x60 + f); continue; }
            return false;
        }
        return vk != 0;
    }

    // ---------- Ações ----------
    static void Cycle(int dir)
    {
        ForEachMonitor(m =>
        {
            // Alguns monitores (ex.: Acer) continuam informando a entrada antiga depois da troca,
            // então a última entrada que o programa mandou tem prioridade sobre a leitura.
            uint cur, max, last;
            int idx = -1;
            if (lastSet.TryGetValue(m.Id, out last)) idx = cfgInputs.IndexOf(last);
            else if (GetVCPFeatureAndVCPFeatureReply(m.Handle, VCP_INPUT, IntPtr.Zero, out cur, out max)) idx = cfgInputs.IndexOf(cur & 0xFF);
            int next = idx < 0 ? 0 : ((idx + dir) % cfgInputs.Count + cfgInputs.Count) % cfgInputs.Count;
            uint v = cfgInputs[next];
            if (SetVCPFeature(m.Handle, VCP_INPUT, v)) { lastSet[m.Id] = v; lastAny = v; }
        });
        UpdateTrayIcon();
    }

    static void SetAll(uint v)
    {
        ForEachMonitor(m => { if (SetVCPFeature(m.Handle, VCP_INPUT, v)) { lastSet[m.Id] = v; lastAny = v; } });
        UpdateTrayIcon();
    }

    static string InputName(uint v)
    {
        int i = cfgInputs.IndexOf(v);
        if (i >= 0 && i < cfgNames.Count && cfgNames[i] != "") return cfgNames[i];
        switch (v)
        {
            case 0x0F: return "DisplayPort";
            case 0x10: return "DisplayPort 2";
            case 0x11: return "HDMI 1";
            case 0x12: return "HDMI 2";
            case 0x1B: return "USB-C";
            default: return "Entrada 0x" + v.ToString("X2");
        }
    }

    // ---------- Linha de comando ----------
    static int RunCli(string cmd, string[] args)
    {
        AttachConsole(-1);
        var w = new StreamWriter(Console.OpenStandardOutput()); w.AutoFlush = true; Console.SetOut(w);
        Console.WriteLine();
        if (cmd == "--listar") { List(); return 0; }
        if (cmd == "--parar")
        {
            EventWaitHandle ev;
            if (EventWaitHandle.TryOpenExisting(@"Local\TrocaEntrada_Parar", out ev)) { ev.Set(); Console.WriteLine("Encerrado."); }
            else
            {
                // plano B: encerra o processo diretamente
                int me = System.Diagnostics.Process.GetCurrentProcess().Id, n = 0;
                foreach (var p in System.Diagnostics.Process.GetProcessesByName(APP))
                    if (p.Id != me) { try { p.Kill(); n++; } catch { } }
                Console.WriteLine(n > 0 ? "Encerrado." : "Não está rodando.");
            }
            return 0;
        }
        if (cmd == "--set")
        {
            if (args.Length < 2) { Console.WriteLine("Uso: TrocaEntrada.exe --set 11"); return 1; }
            uint v = Convert.ToUInt32(args[1], 16);
            int n = 0;
            ForEachMonitor(m => { if (SetVCPFeature(m.Handle, VCP_INPUT, v)) { n++; Console.WriteLine("OK  " + m.Id + " -> 0x" + v.ToString("X2")); } else Console.WriteLine("ERRO " + m.Id); });
            return n > 0 ? 0 : 2;
        }
        if (cmd == "--iniciar-com-windows") { SetStartup(true); Console.WriteLine("Ativado."); return 0; }
        Console.WriteLine("TrocaEntrada [--listar | --set <hex> | --parar | --iniciar-com-windows]");
        return 0;
    }

    static void List()
    {
        int i = 0;
        ForEachMonitor(m =>
        {
            uint cur, max;
            bool ok = GetVCPFeatureAndVCPFeatureReply(m.Handle, VCP_INPUT, IntPtr.Zero, out cur, out max);
            Console.WriteLine("[" + i++ + "] " + m.Id);
            Console.WriteLine("    DDC/CI: " + (ok ? "OK — entrada atual 0x" + (cur & 0xFF).ToString("X2") : "sem resposta (ative DDC/CI no menu do monitor)"));
            uint len;
            if (ok && GetCapabilitiesStringLength(m.Handle, out len))
            {
                var sb = new StringBuilder((int)len);
                if (CapabilitiesRequestAndCapabilitiesReply(m.Handle, sb, len))
                {
                    string caps = sb.ToString();
                    int p = caps.IndexOf("60(");
                    if (p >= 0) { int e = caps.IndexOf(')', p); Console.WriteLine("    Entradas anunciadas: " + caps.Substring(p + 3, e - p - 3)); }
                }
            }
        }, true);
        if (i == 0) Console.WriteLine("Nenhum monitor encontrado.");
        Console.WriteLine("\nValores comuns: 0F=DisplayPort 10=DisplayPort2 11=HDMI1 12=HDMI2 1B=USB-C");
    }

    // ---------- Monitores ----------
    static void ForEachMonitor(Action<Mon> act, bool ignoreFilter = false)
    {
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (hMon, hdc, rc, data) =>
        {
            var mi = new MONITORINFOEX(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            string id = "?";
            if (GetMonitorInfo(hMon, ref mi))
            {
                var dd = new DISPLAY_DEVICE(); dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
                if (EnumDisplayDevices(mi.szDevice, 0, ref dd, 0)) id = dd.DeviceID + "  (" + mi.szDevice + ")";
            }
            if (!ignoreFilter && cfgMonitor != "" && id.IndexOf(cfgMonitor, StringComparison.OrdinalIgnoreCase) < 0) return true;
            uint n;
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out n) || n == 0) return true;
            var arr = new PHYSICAL_MONITOR[n];
            if (!GetPhysicalMonitorsFromHMONITOR(hMon, n, arr)) return true;
            try { foreach (var p in arr) act(new Mon { Handle = p.h, Id = id }); }
            finally { DestroyPhysicalMonitors(n, arr); }
            return true;
        }, IntPtr.Zero);
    }

    // ---------- Config ----------
    static void LoadConfig()
    {
        cfgMonitor = ""; cfgInputs.Clear(); cfgNames.Clear(); cfgDirect.Clear();
        cfgNext = "Ctrl+Alt+Right"; cfgPrev = "Ctrl+Alt+Left";
        if (File.Exists(iniPath))
        {
            foreach (var line in File.ReadAllLines(iniPath))
            {
                string l = line.Trim();
                if (l == "" || l.StartsWith("#") || l.StartsWith(";")) continue;
                int eq = l.IndexOf('=');
                if (eq < 0) continue;
                string k = l.Substring(0, eq).Trim().ToLowerInvariant(), v = l.Substring(eq + 1).Trim();
                try
                {
                    if (k == "monitor") cfgMonitor = v;
                    else if (k == "entradas") { foreach (var x in v.Split(',')) if (x.Trim() != "") cfgInputs.Add(Convert.ToUInt32(x.Trim(), 16)); }
                    else if (k == "nomes") { foreach (var x in v.Split(',')) cfgNames.Add(x.Trim()); }
                    else if (k == "proxima") cfgNext = v;
                    else if (k == "anterior") cfgPrev = v;
                    else if (k.StartsWith("direto.")) cfgDirect.Add(new KeyValuePair<uint, string>(Convert.ToUInt32(k.Substring(7), 16), v));
                }
                catch { } // linha inválida: ignora
            }
        }
        if (cfgInputs.Count == 0) cfgInputs.AddRange(new uint[] { 0x0F, 0x11, 0x12 });
    }
}
