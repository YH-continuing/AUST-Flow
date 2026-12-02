$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$distDir = Join-Path $root "dist"
$appExe = Join-Path $distDir "AUSTFlow.exe"
$setupExe = Join-Path $distDir "AUST-Flow-Setup.exe"
$icoPath = Join-Path $root "assets\austflow.ico"
$manifestPath = Join-Path $root "src\app.manifest"

if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework 4 编译器: $csc"
}

New-Item -ItemType Directory -Force -Path $distDir | Out-Null

Write-Host "[1/2] 正在编译全适配主程序 AUSTFlow.exe..." -ForegroundColor Cyan
$appArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/win32manifest:$manifestPath",
    "/win32icon:$icoPath",
    "/out:$appExe",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Security.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Xml.dll",
    "/r:System.Xml.Linq.dll",
    "$root\src\Program.cs",
    "$root\src\CarrierProfile.cs",
    "$root\src\ConfigManager.cs",
    "$root\src\GatewayClient.cs",
    "$root\src\NetworkMonitor.cs",
    "$root\src\MainForm.cs"
)
& $csc @appArgs
if ($LASTEXITCODE -ne 0) { throw "主程序编译失败" }

Write-Host "[2/2] 正在打包图形化安装程序 AUST-Flow-Setup.exe..." -ForegroundColor Cyan
$setupArgs = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/win32manifest:$manifestPath",
    "/win32icon:$icoPath",
    "/out:$setupExe",
    "/resource:$appExe,AUSTFlow.exe",
    "/resource:$icoPath,austflow.ico",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "$root\installer\Installer.cs"
)
& $csc @setupArgs
if ($LASTEXITCODE -ne 0) { throw "安装程序编译失败" }

Write-Host "构建全部完成！" -ForegroundColor Green
Get-Item $appExe, $setupExe | Select-Object Name, Length, LastWriteTime
