$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"
$fxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

if (-not (Test-Path $csc)) {
    throw "找不到 .NET Framework C# 編譯器: $csc"
}

$outExe = Join-Path $scriptDir "StickyNotes.exe"
$oldExe = Join-Path $scriptDir "StickyNotes.old.exe"

if (Test-Path $oldExe) {
    try { Remove-Item $oldExe -Force -ErrorAction Stop } catch { }
}
if (Test-Path $outExe) {
    try {
        $fs = [System.IO.File]::Open($outExe, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
        $fs.Close()
    } catch {
        Write-Host "偵測到 StickyNotes.exe 正在執行中，將自動替換新版本（請於關閉舊視窗後重新啟動）..." -ForegroundColor Yellow
        if (Test-Path $oldExe) {
            $oldExe = Join-Path $scriptDir ("StickyNotes.old_" + [DateTime]::Now.ToString("HHmmss") + ".exe")
        }
        Move-Item -Path $outExe -Destination $oldExe -Force
    }
}
$sources = @(
    (Join-Path $scriptDir "src\Models.cs"),
    (Join-Path $scriptDir "src\Icons.cs"),
    (Join-Path $scriptDir "src\StickyNoteWindow.cs"),
    (Join-Path $scriptDir "src\ManagerWindow.cs"),
    (Join-Path $scriptDir "src\App.cs")
)

$iconPath = Join-Path $scriptDir "assets\app.ico"

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/utf8output",
    "/codepage:65001",
    "/out:$outExe",
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\WindowsBase.dll",
    "/r:$fxDir\System.Xaml.dll",
    "/r:$fxDir\System.Runtime.Serialization.dll",
    "/r:$fxDir\System.Windows.Forms.dll",
    "/r:$fxDir\System.Drawing.dll"
)

if (Test-Path $iconPath) {
    $argsList += "/win32icon:$iconPath"
}

$argsList += $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "編譯失敗，exit code: $LASTEXITCODE"
}

Write-Host "編譯成功！輸出檔案：$outExe" -ForegroundColor Green

# 同時打包成 ZIP 供 GitHub Releases 上傳（降低瀏覽器直接下載 .exe 的攔截機率）
$outZip = Join-Path $scriptDir "WindowsStickyNotes.zip"
if (Test-Path $outZip) {
    Remove-Item $outZip -Force
}
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($outZip, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $outExe, "StickyNotes.exe", [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
} finally {
    $zip.Dispose()
}
Write-Host "已打包 Release 壓縮檔：$outZip" -ForegroundColor Cyan
