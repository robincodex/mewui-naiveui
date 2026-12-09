# DPI-Aware Visual Verification Workflow

Visual inspection catches layout bugs that unit tests cannot see (clipped tags, stretched close buttons, retained-surface dark mode white strips, translucent popups, overflowed cover banners, and dimmed loading buttons).

## Key Rules

1. **Keep temporary harnesses and PNGs outside the Git repository** — put them in the conversation scratch folder (never inside `E:\github\native-ui-mewui`). Delete temporary `.csproj` build folders when done.
2. **Always enable Per-Monitor DPI Awareness v2 before calling `GetWindowRect` / `PrintWindow`**:
   - PowerShell defaults to DPI-unaware, which returns virtualized 96-DPI dimensions and crops captures on 125%/150% displays.
   - Call `[WinCap]::SetProcessDpiAwarenessContext([IntPtr](-4))` (`DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2`) once at the start of the script.
3. **Prefer deterministic programmatic harnesses over synthetic mouse clicks when testing specific states**:
   - Synthetic clicks/hover (`SetForegroundWindow` + `mouse_event` / background `PostMessage(WM_MOUSEMOVE/WM_LBUTTONDOWN)`) are blocked or ignored by Windows when another application holds foreground focus.
   - Multi-phase `DispatcherTimer` harnesses should use generous intervals (`~1000–1200ms`) so cold JIT startup does not skip Phase A before the capture loop attaches.
   - A tiny scratch `.csproj` referencing `src/MewUI.NaiveUI/MewUI.NaiveUI.csproj` (and linking `GallerySections.cs` when verifying Gallery pages) can open Light (`--light`) and Dark (`--dark`) windows, call `.FocusInput()` / `.Open()` / `.Close()`, advance states via `DispatcherTimer`, and exit cleanly for deterministic `PrintWindow(hwnd, hdc, 2)` inspection.
4. **Choose the right capture API for the window type**:
   - **Normal windows & native OS dialogs**: `PrintWindow(hwnd, hdc, 2)` (`PW_RENDERFULLCONTENT`) captures D2D content cleanly even if another window is in front.
   - **Layered/top-level OS popups** (such as `ComboBox` dropdowns, which MewUI hosts in a separate top-level HWND): use `Graphics.CopyFromScreen(rect.Left, rect.Top, 0, 0, size)` over the main window bounds so the composited popup is captured over the background controls.
5. **Verify mid-animation frames**:
   - For animated controls (`NaiveDrawer`, `NaiveMessage`, `NaiveNotification`, `NaiveSwitch`, `NaiveSpin`), trigger the transition via a short `DispatcherTimer` (e.g., `220ms`), capture a mid-flight frame (`~85–120ms` after trigger), then capture the settled frame (`+350ms` later), and inspect both PNGs with `read_file`.
6. **Verify live overlay button dismissal (crash regression check)**:
   - For overlay controls containing `NaiveButton` actions that dismiss their own overlay (`Now` / `OK` / `Cancel` / `×`), send real Win32 `PostMessage(hwnd, WM_LBUTTONDOWN/WM_LBUTTONUP, ...)` at `(Bounds.Center * window.DpiScale)` inside a scratch console harness to confirm zero detached-visual exceptions during `OnMouseUp`.

## Minimal Capture Snippet (PowerShell)

```powershell
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class WinCap {
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
}
"@
[void][WinCap]::SetProcessDpiAwarenessContext([IntPtr](-4))

# Capture after window handle appears and renders:
$r = New-Object WinCap+RECT
[void][WinCap]::GetWindowRect($hwnd, [ref]$r)
$bmp = New-Object System.Drawing.Bitmap(($r.Right - $r.Left), ($r.Bottom - $r.Top))
$g = [System.Drawing.Graphics]::FromImage($bmp)
$hdc = $g.GetHdc()
[void][WinCap]::PrintWindow($hwnd, $hdc, 2)
$g.ReleaseHdc($hdc); $g.Dispose()
$bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
```

## Visual Inspection Checklist

When reviewing captured PNGs (both Light and Dark modes):

- [ ] No stale Light/Dark background strips around margins, padding, dividers, or empty scroll areas.
- [ ] No unintended `...` text truncation on tags, buttons, or menu items.
- [ ] All top-right close (`×`) buttons and icon-only buttons render as crisp 1:1 squares.
- [ ] Size tiers (`Tiny`/`Small`/`Medium`/`Large`) render at distinct heights without vertical stretching.
- [ ] Inputs (especially pill-rounded `.NaiveRound()`) have generous horizontal padding clearing curved corners.
- [ ] Floating popups (`ComboBox`, `ContextMenu`, `Popover`, `AutoComplete`, `DatePicker`, `TimePicker`, `Cascader`) are 100% opaque in Dark Mode, show vertical scrollbars without clipping bottom items when overflowing, auto-scroll to active selections on open, and never overlap trailing tags/badges.
- [ ] Picker columns show at most one active highlight per column with zero stale focus/hover pills, date-range inputs center Start/End symmetrically around `ArrowRight` (`→`), and ISO week pickers render each week on one unbroken Monday–Sunday row.
- [ ] Structural 1px dividers (`NaiveCard` header/footer/action, `NaiveDrawer`, `NaiveCascader` columns, `NaiveSelect` `#header`/`#action`) sit flush with zero unintended gaps against tinted surfaces.
- [ ] Joined `NaiveInputGroup` and `NaiveButtonGroup` members show all four edges of focused, hovered, and error borders plus outward focus halos cleanly on top of `-1px` siblings, with zero stale halo pixels after focus moves away.
- [ ] `NaiveSelect` single, wrapping multiple, and responsive single-row `+N` tag layouts match calibrated control heights cleanly without colliding with trailing chevrons, and `#header`/`#action` popups survive `.Open(); .Close(); .Open()` cleanly.
- [ ] Inline icons and nested circular avatars (`NaiveTag`, `NaiveCascader`) have balanced visual proportion relative to text cap height and high-contrast foregrounds in both Light and Dark modes.
- [ ] Loading buttons remain vivid (not dimmed like disabled buttons) with smooth breathing-arc animation.
- [ ] Idle CPU stays near zero (no `OnRender` property mutation loops) and active animations run smoothly at VSync (~60/120 FPS).
