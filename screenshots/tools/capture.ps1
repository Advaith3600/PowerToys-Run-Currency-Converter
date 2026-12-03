param(
    [string]$OutDir = "$PSScriptRoot\raw",
    [string[]]$Only
)
# Opens PowerToys Run over a black backdrop, types each query, waits for the delayed
# results and saves the launcher window to $OutDir\<name>.png.
$ErrorActionPreference = 'Stop'
$Only = @($Only | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
Add-Type -AssemblyName System.Windows.Forms, System.Drawing

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

public static class Shot
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)] struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public KEYBDINPUT ki; [FieldOffset(8)] public long pad1; [FieldOffset(16)] public long pad2; [FieldOffset(24)] public long pad3; [FieldOffset(32)] public long pad4; }

    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);

    const uint KEYUP = 0x2, UNICODE = 0x4;

    static INPUT Key(ushort vk, ushort scan, uint flags)
    {
        INPUT i = new INPUT(); i.type = 1; i.ki.wVk = vk; i.ki.wScan = scan; i.ki.dwFlags = flags; return i;
    }

    public static void Chord(params ushort[] vks)
    {
        INPUT[] list = new INPUT[vks.Length * 2];
        for (int i = 0; i < vks.Length; i++) { list[i] = Key(vks[i], 0, 0); list[vks.Length * 2 - 1 - i] = Key(vks[i], 0, KEYUP); }
        SendInput((uint)list.Length, list, Marshal.SizeOf(typeof(INPUT)));
    }

    public static void Type(string text)
    {
        foreach (char c in text)
        {
            INPUT[] list = { Key(0, c, UNICODE), Key(0, c, UNICODE | KEYUP) };
            SendInput(2, list, Marshal.SizeOf(typeof(INPUT)));
            System.Threading.Thread.Sleep(15);
        }
    }

    // Largest visible top-level window of the PowerToys Run process, in screen pixels.
    public static Rectangle LauncherBounds()
    {
        Process[] ps = Process.GetProcessesByName("PowerToys.PowerLauncher");
        if (ps.Length == 0) return Rectangle.Empty;
        uint target = (uint)ps[0].Id;
        Rectangle best = Rectangle.Empty;
        EnumWindows(delegate (IntPtr h, IntPtr l)
        {
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pid == target && IsWindowVisible(h))
            {
                RECT r; DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT)));
                Rectangle rc = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                if (rc.Width * rc.Height > best.Width * best.Height) best = rc;
            }
            return true;
        }, IntPtr.Zero);
        return best;
    }

    public static void Capture(Rectangle r, string path)
    {
        using (Bitmap b = new Bitmap(r.Width, r.Height))
        {
            using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(r.Location, Point.Empty, r.Size);
            b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
'@

[Shot]::SetProcessDPIAware() | Out-Null
New-Item -ItemType Directory -Force $OutDir | Out-Null

$shots = [ordered]@{
    'home'                = '$$ '
    'conversion'          = '$$ 100 usd to eur'
    'conversion-quick'    = '$$ 3600'
    'conversion-math'     = '$$ (2k aed + 500 usd) * 2 to eur'
    'conversion-crypto'   = '$$ 1 btc to usd'
    'languages'           = '$$ 100 долларов в рублях'
    'cjk-numerals'        = '$$ 5万円 to usd'
    'number-formats'      = '$$ 1,234 eur'
    'typo-guess'          = '$$ 1.234.56 usd to eur'
    'aliases'             = '$$ alias'
    'aliases-create'      = '$$ alias add holiday thb'
    'global'              = '10 eur to usd'
}

# Solid black backdrop on the primary screen, below the (topmost) launcher.
$form = New-Object Windows.Forms.Form
$form.FormBorderStyle = 'None'
$form.BackColor = [Drawing.Color]::Black
$form.StartPosition = 'Manual'
$form.Bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds
$form.ShowInTaskbar = $false
$form.Show()
[Windows.Forms.Application]::DoEvents()
Start-Sleep -Milliseconds 500

$VK_CTRL = 0x11; $VK_ALT = 0x12; $VK_SPACE = 0x20; $VK_ESC = 0x1B; $VK_A = 0x41

try {
    foreach ($name in $shots.Keys) {
        if ($Only -and $name -notin $Only) { continue }
        $form.Activate(); [Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 300

        [Shot]::Chord($VK_CTRL, $VK_ALT, $VK_SPACE)
        Start-Sleep -Milliseconds 900
        [Shot]::Chord($VK_CTRL, $VK_A)
        [Shot]::Type($shots[$name])
        Start-Sleep -Milliseconds 3500   # delayed results + rate fetch
        if ($name -eq 'global') {
            # The selection lands on web search before the delayed conversion arrives above it.
            [Shot]::Chord(0x26)   # Up
            Start-Sleep -Milliseconds 400
        }

        $r = [Shot]::LauncherBounds()
        if ($r.IsEmpty) { Write-Warning "$name : launcher window not found"; continue }
        [Shot]::Capture($r, (Join-Path $OutDir "$name.png"))
        "$name -> $($r.Width)x$($r.Height)"

        [Shot]::Chord($VK_ESC)
        Start-Sleep -Milliseconds 600
    }
}
finally {
    $form.Close()
}
