@echo off
setlocal

:: Консоль — в UTF-8 до чтения .env: файл в UTF-8 без BOM (см. .env.example), а кодовая страница консоли — не UTF-8
:: (на русской Windows — 866), и путь с кириллицей в DEST читался бы чужими знаками — папка мода не находилась.
:: Прежняя страница возвращается на выходе: на ошибке (:fail) и в конце скрипта.
set "CP="
for /f "tokens=2 delims=:." %%i in ('chcp') do set "CP=%%i"
set "CP=%CP: =%"
chcp 65001 >nul 2>&1

set "ENV_FILE=%~dp0.env"

:: Унаследованная из консоли DEST не должна решать, какую папку удалять: папку называет только .env
:: (прежние запуски оставляли переменные .env в консоли, и .env без DEST не останавливал скрипт).
set "DEST="

:: Чтение всех переменных из .env
for /f "usebackq delims=" %%i in (`type "%ENV_FILE%" 2^>nul`) do set "%%i"

if defined DEST goto :dest_set
set "MSG=DEST variable not found in %ENV_FILE%"
goto :fail
:dest_set

:: DLL не пересобираются и git не трогается: в игру уходят те DLL, что лежат в 1.6\Assemblies и 1.7\Assemblies.

:: Защита от удаления: rd /s /q ниже стирает DEST целиком, поэтому перед ним три проверки.
:: 1. В DEST лежит .git, .env или CopyToGame.bat — это папка репозитория (с .env и незакоммиченными правками).
:: 2. DEST существует, не пуст и в нём нет About\About.xml — это не папка мода (корень Mods):
::    папка мода всегда несёт About\About.xml; несуществующая и пустая папка не мешают.
:: 3. В About\About.xml другой packageId — это папка чужого мода или папка игры (у её Data\Core тоже есть
::    About\About.xml): папка этого мода узнаётся по packageId в About\About.xml — vesilya.animalslaughtermanager.
::    Файл разбирается как XML средствами PowerShell (есть в каждой Windows): наш packageId встречается и в чужих
::    файлах — в зависимостях аддона (modDependencies, loadAfter), — поэтому строка файла не годится, сверяется
::    сам элемент packageId. PowerShell недоступна или файл не разобрался — отказ. Путь уходит в PowerShell
::    через переменную среды, а не через командную строку: кавычки и спецсимволы в пути не ломают команду.
:: Все три останавливают скрипт с ошибкой, ничего не удаляя и не копируя (BuildAndCopyToGame.bat зовёт этот скрипт).
set "MSG="
if exist "%DEST%\.git" set "MSG=DEST points at a repository (.git inside), nothing is deleted"
if not defined MSG if exist "%DEST%\.env" set "MSG=DEST points at a repository (.env inside), nothing is deleted"
if not defined MSG if exist "%DEST%\CopyToGame.bat" set "MSG=DEST points at a repository (CopyToGame.bat inside), nothing is deleted"
if defined MSG goto :fail
if not exist "%DEST%" goto :dest_checked
if not exist "%DEST%\About\About.xml" goto :dest_no_about
set "OWN_ID=vesilya.animalslaughtermanager"
powershell -NoProfile -NonInteractive -Command "try{$x=[xml][IO.File]::ReadAllText((Join-Path $env:DEST 'About\About.xml'));$n=$x.SelectSingleNode('/ModMetaData/packageId');if($n -and $n.InnerText.Trim() -ieq $env:OWN_ID){exit 0}}catch{};exit 1" >nul 2>&1
if "%errorlevel%"=="0" goto :dest_checked
set "MSG=DEST is not this mod's folder (About\About.xml inside names another packageId or cannot be read as XML), nothing is deleted: DEST must be the folder of Animal Slaughter Manager itself, not another mod's or the game folder"
goto :fail
:dest_no_about
set "EMPTY=1"
for /f "delims=" %%i in ('dir /b /a "%DEST%" 2^>nul') do set "EMPTY="
if defined EMPTY goto :dest_checked
set "MSG=DEST is not a mod folder (no About\About.xml inside), nothing is deleted: DEST must be the mod folder, not the Mods root"
goto :fail
:dest_checked

:: Сохраняем PublishedFileId.txt (ID Workshop-предмета) из папки игры в репо,
:: иначе rd ниже полностью стирает папку мода и следующая публикация в Steam
:: создаёт НОВЫЙ предмет вместо обновления существующего.
if exist "%DEST%\About\PublishedFileId.txt" copy /y "%DEST%\About\PublishedFileId.txt" "%~dp0About\PublishedFileId.txt" >nul

:: rd — только существующей папки: на новой машине DEST ещё нет, и без проверки rd печатал бы «не найден файл».
if exist "%DEST%" rd /s /q "%DEST%"
set "SOURCE=%~dp0About"
xcopy "%SOURCE%" "%DEST%\About\" /e /i /h /k /y /r
set "SOURCE=%~dp01.6\Assemblies"
xcopy "%SOURCE%" "%DEST%\1.6\Assemblies\" /e /i /h /k /y /r
set "SOURCE=%~dp01.7\Assemblies"
xcopy "%SOURCE%" "%DEST%\1.7\Assemblies\" /e /i /h /k /y /r
set "SOURCE=%~dp0Defs"
xcopy "%SOURCE%" "%DEST%\Defs\" /e /i /h /k /y /r
set "SOURCE=%~dp0Patches"
xcopy "%SOURCE%" "%DEST%\Patches\" /e /i /h /k /y /r
set "SOURCE=%~dp0Languages"
xcopy "%SOURCE%" "%DEST%\Languages\" /e /i /h /k /y /r
set "SOURCE=%~dp0Textures"
xcopy "%SOURCE%" "%DEST%\Textures\" /e /i /h /k /y /r

start steam://rungameid/294100

:: Выход: кодовая страница консоли — назад; дальше обработчик ошибки :fail, в него не проваливаемся.
chcp %CP% >nul 2>&1
exit /b 0

:fail
echo ERROR: %MSG%
if defined DEST echo DEST="%DEST%"
pause
chcp %CP% >nul 2>&1
exit /b 1
