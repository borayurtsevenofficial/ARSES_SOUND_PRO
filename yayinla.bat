@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo ============================================================
echo   ARSES SOUND PRO - TEK TIKLA GITHUB YAYINLAMA ARACI
echo ============================================================
echo.

for /f "usebackq delims=" %%v in (`powershell -NoProfile -Command "(Get-Content version.json | ConvertFrom-Json).version"`) do set "CUR_VER=%%v"
echo Mevcut surum: %CUR_VER%
echo.

set /p "NEW_VER=Yeni surum numarasini girin (ornek: 1.0.1): "
if "%NEW_VER%"=="" (
    echo Surum numarasi bos birakilamaz!
    pause
    exit /b 1
)

set "NEW_VER=%NEW_VER:v=%"
set "NEW_VER=%NEW_VER:V=%"

echo.
echo [1/4] version.json guncelleniyor (%NEW_VER%)...
powershell -NoProfile -Command "$obj = @{ version = '%NEW_VER%' }; $obj | ConvertTo-Json | Set-Content -Encoding UTF8 version.json"

echo [2/4] guncelleme.zip paketleniyor...
if exist guncelleme.zip del /f /q guncelleme.zip
powershell -NoProfile -Command "Compress-Archive -Path server.py, desktop_app.py, updater.py, app_icon.ico, version.json, ARSES_SOUND_PRO.exe, static -DestinationPath guncelleme.zip -Force"
if errorlevel 1 (
    echo HATA: guncelleme.zip olusturulamadi!
    pause
    exit /b 1
)

echo [3/4] GitHub'a kodlar gonderiliyor (git push)...
git add .
git commit -m "Release v%NEW_VER%"
git push

echo [4/4] GitHub Release yayinlaniyor (v%NEW_VER%)...
set "GH_CMD=gh"
where gh >nul 2>&1
if errorlevel 1 (
    set "GH_CMD=C:\Program Files\GitHub CLI\gh.exe"
)

"%GH_CMD%" release create "v%NEW_VER%" guncelleme.zip ARSES_SOUND_PRO.exe --title "ARSES SOUND PRO v%NEW_VER%" --generate-notes
if errorlevel 1 (
    echo HATA: GitHub Release olusturulamadi!
    pause
    exit /b 1
)

if exist guncelleme.zip del /f /q guncelleme.zip

echo.
echo ============================================================
echo   BASARILI! v%NEW_VER% surumu GitHub'da yayinlandi.
echo ============================================================
pause
