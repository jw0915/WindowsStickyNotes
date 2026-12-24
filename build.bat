@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (
    echo 編譯失敗，請檢查上方錯誤訊息。
    pause
    exit /b 1
)
echo 完成！雙擊 StickyNotes.exe 即可啟動便利貼程式。
pause
