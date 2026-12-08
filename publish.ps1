[CmdletBinding()]
param(
    [switch]$Run
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Get-Process -Name "Likej.Hub" -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "Closing running Likej.Hub (PID $($_.Id))..."
    $_.CloseMainWindow() | Out-Null
    if (-not $_.WaitForExit(3000)) {
        $_.Kill()
        $_.WaitForExit(2000) | Out-Null
    }
}

if (Test-Path "bin") { Remove-Item "bin" -Recurse -Force }
New-Item -ItemType Directory "bin" | Out-Null

dotnet publish "src\Likej.Hub\Likej.Hub.csproj" `
    -c Release `
    -r win-x64 `
    --self-contained false `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o "bin"

if ($LASTEXITCODE -ne 0) { throw "Publish failed (exit $LASTEXITCODE)" }

# 單一檔案發佈不會把 Content 裡的 DLL 放到輸出，HCNetSDK 原生檔另外複製。
if (Test-Path "bin\HCNetSDK") { Remove-Item "bin\HCNetSDK" -Recurse -Force }
New-Item -ItemType Directory "bin\HCNetSDK" -Force | Out-Null
Copy-Item "native\HCNetSDK\*" "bin\HCNetSDK" -Recurse -Force

Write-Host "Published: $root\bin\Likej.Hub.exe"
if ($Run) { Start-Process (Join-Path $root "bin\Likej.Hub.exe") }
