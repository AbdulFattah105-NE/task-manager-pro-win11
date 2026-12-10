$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host "1. Generating crisp Windows 11 Task Manager style icon (TaskManagerPro.ico)..."
Add-Type -AssemblyName System.Drawing

function New-TaskMgrPngBytes([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [Math]::Max(1, [int]($size * 0.08))
    $rectW = $size - ($pad * 2)
    $rectH = [int]($size * 0.72)
    $rectY = [int]($size * 0.10)
    $rad = [Math]::Max(2, [int]($size * 0.12))

    # Rounded monitor screen gradient
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($pad, $rectY, $rad, $rad, 180, 90)
    $path.AddArc($pad + $rectW - $rad, $rectY, $rad, $rad, 270, 90)
    $path.AddArc($pad + $rectW - $rad, $rectY + $rectH - $rad, $rad, $rad, 0, 90)
    $path.AddArc($pad, $rectY + $rectH - $rad, $rad, $rad, 90, 90)
    $path.CloseFigure()

    $p1 = New-Object System.Drawing.Point($pad, $rectY)
    $p2 = New-Object System.Drawing.Point($pad, ($rectY + $rectH))
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $p1,
        $p2,
        [System.Drawing.Color]::FromArgb(255, 18, 128, 200),
        [System.Drawing.Color]::FromArgb(255, 8, 66, 118)
    )
    $g.FillPath($grad, $path)

    # Subtle cyan border
    $bPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 96, 205, 255), [Math]::Max(1.0, $size * 0.035))
    $g.DrawPath($bPen, $path)

    # Stand bar at bottom
    $standW = [int]($size * 0.42)
    $standH = [Math]::Max(2, [int]($size * 0.08))
    $standX = [int](($size - $standW) / 2)
    $standY = $rectY + $rectH + [Math]::Max(1, [int]($size * 0.04))
    $standBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 76, 178, 232))
    $g.FillRectangle($standBrush, $standX, $standY, $standW, $standH)

    # Heartbeat / telemetry waveform line
    $midY = $rectY + ($rectH * 0.58)
    $pts = @(
        (New-Object System.Drawing.PointF(($pad + $rectW * 0.08), $midY)),
        (New-Object System.Drawing.PointF(($pad + $rectW * 0.28), $midY)),
        (New-Object System.Drawing.PointF(($pad + $rectW * 0.40), ($rectY + $rectH * 0.22))),
        (New-Object System.Drawing.PointF(($pad + $rectW * 0.54), ($rectY + $rectH * 0.80))),
        (New-Object System.Drawing.PointF(($pad + $rectW * 0.67), ($rectY + $rectH * 0.36))),
        (New-Object System.Drawing.PointF(($pad + $rectW * 0.77), $midY)),
        (New-Object System.Drawing.PointF(($pad + $rectW * 0.92), $midY))
    )
    $wPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 240, 250, 255), [Math]::Max(1.4, $size * 0.065))
    $wPen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Round
    $wPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $wPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLines($wPen, $pts)

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $ms.ToArray()
    $ms.Dispose(); $wPen.Dispose(); $standBrush.Dispose(); $bPen.Dispose(); $grad.Dispose(); $path.Dispose(); $g.Dispose(); $bmp.Dispose()
    return ,$bytes
}

$sizes = @(16, 32, 48, 256)
$pngs = @()
foreach ($s in $sizes) { $pngs += ,(New-TaskMgrPngBytes $s) }

$icoPath = Join-Path $root "TaskManagerPro.ico"
$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
# ICONDIR header
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $data = $pngs[$i]
    $dim = if ($sz -eq 256) { [byte]0 } else { [byte]$sz }
    $bw.Write($dim)
    $bw.Write($dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
for ($i = 0; $i -lt $pngs.Count; $i++) {
    $bw.Write($pngs[$i])
}
$bw.Close(); $fs.Close()

Write-Host "2. Validating C# sources via csc.exe (syntax & type check)..."
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$tmpDll = Join-Path $env:TEMP "TaskManagerPro_check.dll"

$srcFiles = @(
    "src\NativeApi.cs",
    "src\PowerManager.cs",
    "src\TelemetryEngine.cs",
    "src\FluentStyles.cs",
    "src\LiveGraph.cs",
    "src\PerformanceView.cs",
    "src\ProcessesView.cs",
    "src\PowerView.cs",
    "src\ExtraViews.cs",
    "src\MainWindow.cs",
    "src\Program.cs"
)

$argsList = @(
    "/nologo",
    "/target:library",
    "/platform:x64",
    "/optimize+",
    "/out:$tmpDll",
    "/reference:$wpf\PresentationCore.dll",
    "/reference:$wpf\PresentationFramework.dll",
    "/reference:$wpf\WindowsBase.dll",
    "/reference:System.Xaml.dll",
    "/reference:System.Core.dll",
    "/reference:System.Management.dll",
    "/reference:System.ServiceProcess.dll",
    "/reference:System.Drawing.dll"
) + $srcFiles

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation check failed with exit code $LASTEXITCODE"
}
Remove-Item $tmpDll -Force -ErrorAction SilentlyContinue

Write-Host "3. Creating Smart-App-Control-safe launcher .bat and shortcut .lnk..."
$ps1Path = Join-Path $root "TaskManagerPro.ps1"
$batPath = Join-Path $root "Buka-TaskManager-Pro.bat"
"@echo off`r`ncd /d `"%~dp0`"`r`nstart `"`" /MIN powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"%~dp0TaskManagerPro.ps1`"`r`n" | Set-Content -Path $batPath -Encoding ASCII

$lnkPath = Join-Path $root "Task Manager Pro.lnk"
$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($lnkPath)
$sc.TargetPath = "C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"
$sc.Arguments = "-STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$ps1Path`""
$sc.WorkingDirectory = $root
$sc.IconLocation = "$icoPath,0"
$sc.WindowStyle = 7
$sc.Description = "Task Manager Pro - Windows 11 Clone + Real GHz + Power Change"
$sc.Save()

Write-Host "SUCCESS! Ready to launch via: $lnkPath or $batPath"
