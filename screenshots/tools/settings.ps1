param([string]$Out = "$PSScriptRoot\raw\settings.png")
# Brings PowerToys Settings (PowerToys Run page) forward, scrolls until the Currency Converter
# plugin card exists, expands it, aligns it to the top and captures the window.
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Runtime.InteropServices;
public static class W {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int s);
    public static void CaptureRect(int x, int y, int w, int hgt, string path) {
        using (Bitmap b = new Bitmap(w, hgt)) {
            using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(x, y, 0, 0, new Size(w, hgt));
            b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    public static void Capture(IntPtr h, string path) {
        RECT r; DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT)));
        Rectangle rc = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
        using (Bitmap b = new Bitmap(rc.Width, rc.Height)) {
            using (Graphics g = Graphics.FromImage(b)) g.CopyFromScreen(rc.Location, Point.Empty, rc.Size);
            b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
'@
[W]::SetProcessDPIAware() | Out-Null
$A = [Windows.Automation.AutomationElement]
$TS = [Windows.Automation.TreeScope]

$h = (Get-Process PowerToys.Settings | Select-Object -First 1).MainWindowHandle
[W]::ShowWindow($h, 3) | Out-Null   # maximize
[W]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Milliseconds 800
$win = $A::FromHandle($h)

function Find-Card {
    $c = New-Object Windows.Automation.PropertyCondition($A::NameProperty, 'Currency Converter')
    $win.FindAll($TS::Descendants, $c)
}

# The page's main scroll viewer is the scrollable element with the largest vertical range.
$scrollCond = New-Object Windows.Automation.PropertyCondition($A::IsScrollPatternAvailableProperty, $true)
$scroller = $win.FindAll($TS::Descendants, $scrollCond) |
    Sort-Object { $_.Current.BoundingRectangle.Height } -Descending | Select-Object -First 1
$sp = $scroller.GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern)

$hits = Find-Card
for ($p = 0; $hits.Count -eq 0 -and $p -le 100; $p += 5) {
    $sp.SetScrollPercent(-1, $p)
    Start-Sleep -Milliseconds 250
    $hits = Find-Card
}
if ($hits.Count -eq 0) { throw 'Currency Converter card not found' }
foreach ($e in $hits) { "{0} | {1}" -f $e.Current.ControlType.ProgrammaticName, $e.Current.BoundingRectangle }

$card = $null
foreach ($e in $hits) {
    $pat = $null
    if ($e.TryGetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern, [ref]$pat)) { $card = $e; break }
    $walker = [Windows.Automation.TreeWalker]::ControlViewWalker
    $parent = $walker.GetParent($e)
    for ($i = 0; $parent -and $i -lt 4; $i++) {
        if ($parent.TryGetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern, [ref]$pat)) { $card = $parent; break }
        $parent = $walker.GetParent($parent)
    }
    if ($card) { break }
}
if (-not $card) { throw 'No expandable Currency Converter card' }
$ec = $card.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
if ($ec.Current.ExpandCollapseState -ne 'Expanded') { $ec.Expand() }
Start-Sleep -Milliseconds 1000

$sp.SetScrollPercent(-1, 100)
Start-Sleep -Milliseconds 1000
$b = $card.Current.BoundingRectangle
$v = $scroller.Current.BoundingRectangle
$top = [Math]::Max($b.Top, $v.Top); $bottom = [Math]::Min($b.Bottom, $v.Bottom)
"card {0}  view {1}" -f $b, $v
[W]::CaptureRect([int]$b.Left, [int]$top, [int]$b.Width, [int]($bottom - $top), $Out)
"saved $Out"
