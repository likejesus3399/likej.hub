@echo off
chcp 65001 >nul 2>nul
setlocal
title likej.hub
cd /d "%~dp0"

set "EXE=%~dp0bin\Likej.Hub.exe"
set "LOG=%LOCALAPPDATA%\Likej\Hub\errors.log"

if not exist "%EXE%" (
    echo [likej.hub] 找不到執行檔：
    echo     %EXE%
    echo.
    echo 請先在專案目錄執行 publish.cmd 產生執行檔。
    echo.
    pause
    exit /b 1
)

rem 檢查 .NET 10 桌面執行階段（WPF 需要 WindowsDesktop.App）
set "DOTNET="
where dotnet >nul 2>nul && set "DOTNET=dotnet"
if not defined DOTNET if exist "%ProgramFiles%\dotnet\dotnet.exe" set "DOTNET=%ProgramFiles%\dotnet\dotnet.exe"
if not defined DOTNET goto noruntime
"%DOTNET%" --list-runtimes 2>nul | findstr /c:"Microsoft.WindowsDesktop.App 10." >nul
if errorlevel 1 goto noruntime

rem 卡住的舊行程會讓單一實例直接結束，先清掉
tasklist /fi "imagename eq Likej.Hub.exe" /fi "status eq not responding" 2>nul | find /i "Likej.Hub.exe" >nul
if not errorlevel 1 (
    echo [likej.hub] 偵測到沒有回應的舊行程，先結束它。
    taskkill /f /im Likej.Hub.exe >nul 2>nul
)

echo 啟動 likej.hub…
start "" "%EXE%"
call :waitalive
if errorlevel 1 goto failed
exit /b 0

:waitalive
ping -n 4 127.0.0.1 >nul
tasklist /fi "imagename eq Likej.Hub.exe" 2>nul | find /i "Likej.Hub.exe" >nul
exit /b %errorlevel%

:noruntime
echo [likej.hub] 找不到 .NET 10 桌面執行階段（Windows Desktop Runtime）。
echo.
echo 請安裝「.NET Desktop Runtime 10.x」後再執行本檔：
echo     https://dotnet.microsoft.com/download/dotnet/10.0
echo.
pause
exit /b 1

:failed
echo.
echo [likej.hub] 程式沒有啟動。
if exist "%LOG%" (
    echo.
    echo ---- 最近的錯誤記錄 ----
    powershell -NoProfile -Command "Get-Content -LiteralPath '%LOG%' -Tail 15" 2>nul
)
echo.
echo 也可以直接執行 bin\Likej.Hub.exe，Windows 會顯示更詳細的錯誤。
pause
exit /b 1
