@echo off
rem Lägger Elddopet i git och committar på master.
rem Kör den här filen från C:\git\elddopet (dubbelklicka).
chcp 65001 >nul
cd /d "%~dp0"

where git >nul 2>nul
if errorlevel 1 (
  echo Git hittades inte. Installera Git for Windows: https://git-scm.com/download/win
  pause
  exit /b 1
)

rem Fler saker som inte ska in i git (Unity-krasch-backup, temporära mappar)
findstr /x /c:"Assets/_Recovery/" .gitignore >nul 2>nul || echo Assets/_Recovery/>>.gitignore
findstr /x /c:"Assets/_Recovery.meta" .gitignore >nul 2>nul || echo Assets/_Recovery.meta>>.gitignore
findstr /x /c:".utmp/" .gitignore >nul 2>nul || echo .utmp/>>.gitignore

if not exist ".git" (
  git init -b master
  if errorlevel 1 (
    rem äldre git utan -b
    git init
    git symbolic-ref HEAD refs/heads/master
  )
)

git checkout -B master >nul 2>nul

rem Namn och e-post behövs för att kunna committa
git config user.name >nul 2>nul || git config user.name "Gublijare Production"
git config user.email >nul 2>nul || git config user.email "mikaelberglund175@gmail.com"

git add -A
git commit -m "Elddopet: bana 7 Chefens prov (segelbåt, mås, vågor, grillchefens mössa) och appikon"
if errorlevel 1 (
  echo.
  echo Inget nytt att committa, eller så gick något fel ovan.
)

echo.
git log --oneline -5
echo.
set /p PUSH=Vill du också pusha till GitHub (mikaelberglund175-commits/elddopet)? [j/n] 
if /i not "%PUSH%"=="j" goto done

git remote get-url origin >nul 2>nul
if errorlevel 1 (
  where gh >nul 2>nul
  if not errorlevel 1 (
    gh repo create mikaelberglund175-commits/elddopet --private --source=. --remote=origin
  ) else (
    git remote add origin https://github.com/mikaelberglund175-commits/elddopet.git
    echo Om pushen misslyckas: skapa först ett tomt repo som heter elddopet på github.com.
  )
)
git push -u origin master

:done
echo.
echo Klart!
pause
