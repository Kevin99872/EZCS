<#
.SYNOPSIS
一鍵安裝 EZCS 支援的所有程式語言 (Windows)
Python / C / C++ / C# / Java / JavaScript / Go / Rust / Ruby / PHP

.DESCRIPTION
已經能用的語言會略過；裝完後以和 EZCS 判題相同的方式，實際編譯並執行一個小程式確認可用。
C / C++ 使用與 EZCS「自動安裝」相同的 WinLibs GCC 與安裝位置，其他語言透過 winget 安裝。

.PARAMETER Check
只檢查，不安裝

.PARAMETER DryRun
列出會做的事，不實際執行

.PARAMETER Yes
不詢問，直接安裝

.PARAMETER Only
只處理指定語言，以逗號分隔: python,c,cpp,csharp,java,javascript,go,rust,ruby,php

.EXAMPLE
.\install-languages.ps1 -Only go,rust
#>
param(
    [switch]$Check,
    [switch]$DryRun,
    [switch]$Yes,
    [string[]]$Only
)

# 相容 Windows 內建的 PowerShell 5.1；本檔需保留 UTF-8 BOM，否則 5.1 會把中文讀成亂碼
$ErrorActionPreference = 'Stop'

# 與 desktop/B3/Services/WinLibsInstaller.cs 的 PinnedUrl / PinnedSha256 相同，更新時要一起改 (scripts/setup/test_setup.py 會檢查)
$WinLibsUrl = 'https://github.com/brechtsanders/winlibs_mingw/releases/download/16.2.0posix-23.1.3-14.0.0-ucrt-r3/winlibs-x86_64-posix-seh-gcc-16.2.0-mingw-w64ucrt-14.0.0-r3.zip'
$WinLibsSha256 = '3c69305081e4a647144339a936244fcf7d3d9e558319e1ad7be2cd2886d4b6a1'
$WinLibsDir = Join-Path $env:LOCALAPPDATA 'B3ExamSystem\toolchains\winlibs'
$WinLibsFreeBytes = 2.5e9
$UserEnvKey = 'Environment'   # HKEY_CURRENT_USER 底下存放使用者 PATH 的機碼

$IsChinese = (Get-UICulture).Name -like 'zh*'
function T([string]$Zh, [string]$En) { if ($IsChinese) { $Zh } else { $En } }

$WinGetPackages = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages'
$GccDirs = @("$WinLibsDir\mingw64\bin", "$WinGetPackages\BrechtSanders.WinLibs*\mingw64\bin", 'C:\msys64\ucrt64\bin', 'C:\msys64\mingw64\bin')

# Command: EZCS 預設使用的指令    Package: winget 套件 (winlibs 為直接下載)
# Dirs: 不在 PATH 時會去找的資料夾  Steps: 確認可用的指令，{0} 為執行檔；最後一步要印出 EZCS-OK
$Languages = @(
    @{ Key = 'python'; Name = 'Python'; Command = 'python'; Package = 'Python.Python.3.13'
       Dirs = @("$env:LOCALAPPDATA\Programs\Python\Python3*", "$env:ProgramFiles\Python3*")
       Files = @{ 'main.py' = 'print(f"EZCS-OK")' }
       Steps = @(, @('{0}', 'main.py')) }
    @{ Key = 'c'; Name = 'C'; Command = 'gcc'; Package = 'winlibs'; Dirs = $GccDirs
       Files = @{ 'main.c' = "#include <stdio.h>`nint main(void){puts(`"EZCS-OK`");return 0;}" }
       Steps = @(@('{0}', 'main.c -std=gnu11 -O2 -static -o main.exe -lm'), @('.\main.exe', '')) }
    @{ Key = 'cpp'; Name = 'C++'; Command = 'g++'; Package = 'winlibs'; Dirs = $GccDirs
       Files = @{ 'main.cpp' = "#include <iostream>`nint main(){std::cout<<`"EZCS-OK\n`";}" }
       Steps = @(@('{0}', 'main.cpp -std=c++17 -O2 -static -o main.exe'), @('.\main.exe', '')) }
    @{ Key = 'csharp'; Name = 'C#'; Command = 'dotnet'; Package = 'Microsoft.DotNet.SDK.10'
       Dirs = @("$env:ProgramFiles\dotnet", "$env:USERPROFILE\.dotnet")
       Files = @{ 'Program.cs' = 'System.Console.WriteLine("EZCS-OK");'
                  'Test.csproj' = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>' }
       Steps = @(@('{0}', 'build Test.csproj -o bin --nologo -v q'), @('{0}', 'bin\Test.dll')) }
    @{ Key = 'java'; Name = 'Java'; Command = 'java'; Package = 'EclipseAdoptium.Temurin.21.JDK'
       Dirs = @("$env:ProgramFiles\Eclipse Adoptium\jdk-*\bin", "$env:ProgramFiles\Microsoft\jdk-*\bin", "$env:ProgramFiles\Java\jdk*\bin")
       Files = @{ 'Main.java' = 'public class Main { public static void main(String[] a) { System.out.println("EZCS-OK"); } }' }
       Steps = @(@('{0}', '-m jdk.compiler/com.sun.tools.javac.Main -d out Main.java'), @('{0}', '-cp out Main')) }
    @{ Key = 'javascript'; Name = 'JavaScript'; Command = 'node'; Package = 'OpenJS.NodeJS.LTS'
       Dirs = @("$env:ProgramFiles\nodejs")
       Files = @{ 'main.js' = 'console.log("EZCS-OK");' }
       Steps = @(, @('{0}', 'main.js')) }
    @{ Key = 'go'; Name = 'Go'; Command = 'go'; Package = 'GoLang.Go'
       Dirs = @("$env:ProgramFiles\Go\bin")
       Files = @{ 'main.go' = "package main`nimport `"fmt`"`nfunc main() { fmt.Println(`"EZCS-OK`") }" }
       Steps = @(@('{0}', 'build -o main.exe main.go'), @('.\main.exe', '')) }
    # GNU 版自帶連結器；MSVC 版需要另外安裝 Visual Studio Build Tools
    @{ Key = 'rust'; Name = 'Rust'; Command = 'rustc'; Package = 'Rustlang.Rust.GNU'
       Dirs = @("$env:ProgramFiles\Rust*\bin", "$env:USERPROFILE\.cargo\bin")
       Files = @{ 'main.rs' = 'fn main() { println!("EZCS-OK"); }' }
       Steps = @(@('{0}', 'main.rs -O --edition 2021 -o main.exe'), @('.\main.exe', '')) }
    @{ Key = 'ruby'; Name = 'Ruby'; Command = 'ruby'; Package = 'RubyInstallerTeam.Ruby.3.4'
       Dirs = @("$env:SystemDrive\Ruby3*\bin", "$env:LOCALAPPDATA\Programs\Ruby3*\bin")
       Files = @{ 'main.rb' = 'puts "EZCS-OK"' }
       Steps = @(, @('{0}', 'main.rb')) }
    @{ Key = 'php'; Name = 'PHP'; Command = 'php'; Package = 'PHP.PHP.8.4'
       Dirs = @("$WinGetPackages\PHP.PHP.*")
       Files = @{ 'main.php' = '<?php echo "EZCS-OK";' }
       Steps = @(, @('{0}', '-f main.php')) }
)

# 執行程式並收集輸出；不用 & 執行，因為 PowerShell 5.1 會把 stderr 的內容當成錯誤而中斷
function Invoke-Tool([string]$File, [string]$Arguments, [string]$WorkDir, [int]$TimeoutSec = 120) {
    $info = New-Object System.Diagnostics.ProcessStartInfo
    $info.FileName = $File
    $info.Arguments = $Arguments
    $info.WorkingDirectory = $WorkDir
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.EnvironmentVariables['MSBUILDDISABLENODEREUSE'] = '1'
    $process = [System.Diagnostics.Process]::Start($info)
    try {
        $process.StandardInput.Close()
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit($TimeoutSec * 1000)) {
            $process.Kill()
            return @{ ExitCode = -1; Output = "timeout ($TimeoutSec s)" }
        }
        return @{ ExitCode = $process.ExitCode; Output = ($stdout.Result + $stderr.Result).Trim() }
    }
    finally { $process.Dispose() }
}

# 以指定的執行檔實際編譯並執行小程式；成功回傳 $null，失敗回傳原因
function Test-Language($Language, [string]$Exe) {
    $dir = Join-Path ([System.IO.Path]::GetTempPath()) ('ezcs-setup-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $dir | Out-Null
    try {
        foreach ($name in $Language.Files.Keys) {
            [System.IO.File]::WriteAllText((Join-Path $dir $name), $Language.Files[$name])
        }
        $result = $null
        foreach ($step in $Language.Steps) {
            $file = $step[0].Replace('{0}', $Exe)
            if ($file.StartsWith('.\')) { $file = Join-Path $dir $file.Substring(2) }
            $result = Invoke-Tool $file $step[1] $dir
            if ($result.ExitCode -ne 0) { return "exit $($result.ExitCode): $(($result.Output -split "`r?`n")[0])" }
        }
        if ($result.Output -notmatch 'EZCS-OK') { return "unexpected output: $(($result.Output -split "`r?`n")[0])" }
        return $null
    }
    catch { return $_.Exception.Message }
    finally { Remove-Item -LiteralPath $dir -Recurse -Force -ErrorAction SilentlyContinue }
}

# PATH 上第一個符合的執行檔，也就是 EZCS 使用預設設定時會執行的那一個
# WindowsApps 內的 python.exe 是 Microsoft Store 捷徑，不是真正的程式
# 呼叫端要用 @() 包起來：只有一筆時 PowerShell 會回傳字串而不是陣列，[0] 會變成第一個字元
function Get-OnPath([string]$Command) {
    @(Get-Command $Command -CommandType Application -All -ErrorAction SilentlyContinue |
        ForEach-Object { $_.Path } | Where-Object { $_ -and $_ -notlike '*\WindowsApps\*' })
}

# 找出可用的執行檔。OnPath 表示 EZCS 不必另外設定路徑就能使用
function Find-Language($Language) {
    $onPath = @(Get-OnPath $Language.Command)
    $known = foreach ($pattern in $Language.Dirs) {
        Get-Item -Path (Join-Path $pattern ($Language.Command + '.exe')) -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending | ForEach-Object { $_.FullName }
    }
    $problem = $null
    foreach ($exe in @($onPath) + @($known) | Where-Object { $_ } | Select-Object -Unique) {
        $problem = Test-Language $Language $exe
        if (-not $problem) {
            return @{ Exe = $exe; OnPath = ($onPath.Count -gt 0 -and $onPath[0] -eq $exe); Problem = $null }
        }
    }
    return @{ Exe = $null; OnPath = $false; Problem = $problem }
}

# 安裝程式更新的是登錄檔裡的 PATH，這個視窗要自己重新讀取
function Update-SessionPath {
    $parts = @([Environment]::GetEnvironmentVariable('Path', 'Machine'), [Environment]::GetEnvironmentVariable('Path', 'User'), $env:Path)
    $env:Path = (($parts -join ';') -split ';' | Where-Object { $_ } | Select-Object -Unique) -join ';'
}

# 把資料夾加入使用者 PATH。直接讀寫登錄檔，保留原本的 %變數% 寫法 (SetEnvironmentVariable 會把它們展開)
function Add-UserPath([string]$Dir, [switch]$First) {
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($UserEnvKey)
    try {
        $current = [string]$key.GetValue('Path', '', [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        $entries = @($current -split ';' | Where-Object { $_ })
        $expanded = @($entries | ForEach-Object { [Environment]::ExpandEnvironmentVariables($_).TrimEnd('\') })
        if ($expanded -contains $Dir.TrimEnd('\')) { return }
        $entries = if ($First) { @($Dir) + $entries } else { $entries + @($Dir) }
        $key.SetValue('Path', ($entries -join ';'), [Microsoft.Win32.RegistryValueKind]::ExpandString)
    }
    finally { $key.Dispose() }
    # 刪除一個不存在的變數，藉此通知檔案總管重新讀取環境變數
    [Environment]::SetEnvironmentVariable('EZCS_SETUP_REFRESH', $null, 'User')
}

# 不用 Get-FileHash：從 PowerShell 7 啟動 5.1 時會繼承 7 的模組路徑，5.1 因此載入不到這個指令
function Get-Sha256([string]$Path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $stream = [System.IO.File]::OpenRead($Path)
    try { return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-', '') }
    finally { $stream.Dispose(); $sha.Dispose() }
}

# 下載 WinLibs、驗證雜湊、解壓縮到暫存資料夾，全部成功後才換到正式位置
function Install-WinLibs([string]$Url, [string]$Sha256, [string]$Target) {
    $parent = Split-Path $Target
    New-Item -ItemType Directory -Path $parent -Force | Out-Null
    $free = (New-Object System.IO.DriveInfo ([System.IO.Path]::GetPathRoot($parent))).AvailableFreeSpace
    if ($free -lt $WinLibsFreeBytes) {
        throw (T "磁碟空間不足，安裝 C/C++ 編譯器需要 $($WinLibsFreeBytes / 1e9) GB" "Not enough disk space: the C/C++ compiler needs $($WinLibsFreeBytes / 1e9) GB")
    }

    $id = [guid]::NewGuid().ToString('N').Substring(0, 8)
    $zip = Join-Path ([System.IO.Path]::GetTempPath()) "ezcs-winlibs-$id.zip"
    $staging = "$Target.tmp-$id"
    try {
        # 指定系統內建的版本，避免用到 PATH 上其他工具附的 curl / tar (後者可能不支援 zip)
        & "$env:SystemRoot\System32\curl.exe" --fail --location --progress-bar --connect-timeout 60 --speed-limit 1 --speed-time 60 --output $zip $Url
        if ($LASTEXITCODE -ne 0) { throw (T "下載失敗 (curl $LASTEXITCODE)" "Download failed (curl $LASTEXITCODE)") }
        if ((Get-Sha256 $zip) -ne $Sha256) {
            throw (T '下載的檔案雜湊值不符，已停止安裝' 'The downloaded file has the wrong hash; installation stopped')
        }
        Write-Host (T '解壓縮中，需要幾分鐘...' 'Extracting, this takes a few minutes...')
        New-Item -ItemType Directory -Path $staging | Out-Null
        & "$env:SystemRoot\System32\tar.exe" -xf $zip -C $staging
        if ($LASTEXITCODE -ne 0) { throw (T "解壓縮失敗 (tar $LASTEXITCODE)" "Extraction failed (tar $LASTEXITCODE)") }

        # 走到這裡代表既有的安裝不能用。先改名保留，新版本就位後才刪除
        $old = $null
        if (Test-Path -LiteralPath $Target) { $old = "$Target.old-$id"; Move-Item -LiteralPath $Target -Destination $old }
        try { Move-Item -LiteralPath $staging -Destination $Target }
        catch { if ($old) { Move-Item -LiteralPath $old -Destination $Target }; throw }
        if ($old) { Remove-Item -LiteralPath $old -Recurse -Force -ErrorAction SilentlyContinue }
    }
    finally {
        Remove-Item -LiteralPath $zip -Force -ErrorAction SilentlyContinue
        if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue }
    }
}

function Install-Package([string]$Package) {
    if ($Package -eq 'winlibs') { Install-WinLibs $WinLibsUrl $WinLibsSha256 $WinLibsDir; return }
    if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
        throw (T '找不到 winget，請先從 Microsoft Store 安裝「應用程式安裝程式」' 'winget not found: install "App Installer" from the Microsoft Store first')
    }
    # 不接 Out-Host 等管線：winget 輸出 UTF-8，經過 PowerShell 5.1 轉碼會變亂碼，直接輸出到主控台才正常
    & winget install --id $Package -e --source winget --silent --disable-interactivity --accept-source-agreements --accept-package-agreements
    # 是否成功以之後的實際測試為準：已安裝、需重新開機等情況也會回傳非 0
    if ($LASTEXITCODE -ne 0) { Write-Host (T "winget 結束代碼 $LASTEXITCODE" "winget exit code $LASTEXITCODE") -ForegroundColor Yellow }
}

function Write-Status($Language, $State) {
    $name = $Language.Name.PadRight(11)
    if (-not $State.Exe) {
        $why = if ($State.Problem) { T "無法使用：$($State.Problem)" "not working: $($State.Problem)" } else { T '未安裝' 'not installed' }
        Write-Host "  [--] $name $why" -ForegroundColor Yellow
    }
    elseif ($State.OnPath) { Write-Host "  [OK] $name $($State.Exe)" -ForegroundColor Green }
    else { Write-Host "  [OK] $name $($State.Exe) $(T '(不在 PATH 最前面)' '(not first on PATH)')" -ForegroundColor Cyan }
}

# ---- 主流程 ----

$wanted = @($Only | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
$unknown = @($wanted | Where-Object { $_ -notin $Languages.Key })
if ($unknown.Count -gt 0) {
    Write-Host (T "不認得的語言：$($unknown -join ', ')。可用：$($Languages.Key -join ', ')" "Unknown language: $($unknown -join ', '). Available: $($Languages.Key -join ', ')") -ForegroundColor Red
    exit 2
}
$selected = @($Languages | Where-Object { $wanted.Count -eq 0 -or $_.Key -in $wanted })

Write-Host (T "`n檢查 $($selected.Count) 種語言 (會實際編譯執行小程式，請稍候)" "`nChecking $($selected.Count) language(s) by compiling and running a small program")
Update-SessionPath
$state = @{}
foreach ($language in $selected) {
    $state[$language.Key] = Find-Language $language
    Write-Status $language $state[$language.Key]
}

$missing = @($selected | Where-Object { -not $state[$_.Key].Exe })
$offPath = @($selected | Where-Object { $state[$_.Key].Exe -and -not $state[$_.Key].OnPath })
if ($missing.Count -eq 0 -and $offPath.Count -eq 0) {
    Write-Host (T "`n全部可用，不需要安裝。" "`nEverything works; nothing to install.") -ForegroundColor Green
    exit 0
}
if ($Check) { exit $(if ($missing.Count -gt 0) { 1 } else { 0 }) }

$packages = @($missing | ForEach-Object { $_.Package } | Select-Object -Unique)
Write-Host (T "`n將會進行：" "`nThis will:")
foreach ($package in $packages) {
    if ($package -eq 'winlibs') { Write-Host (T "  - 下載 WinLibs GCC 到 $WinLibsDir (安裝時需要 2.5 GB 空間)" "  - Download WinLibs GCC to $WinLibsDir (needs 2.5 GB free)") }
    else { Write-Host (T "  - 以 winget 安裝 $package" "  - Install $package with winget") }
}
Write-Host (T '  - 把不在 PATH 上的執行檔所在資料夾加入你的使用者 PATH' '  - Add tool folders that are not on PATH to your user PATH')
if ($DryRun) { exit 0 }
Write-Host (T '部分安裝程式會要求系統管理員權限；繼續代表你同意各套件的授權條款。' 'Some installers ask for administrator rights. Continuing means you accept the license terms of each package.')
# [string] 不可省：沒有輸入來源時 Read-Host 不回傳任何東西，-notmatch 會得到空集合而被當成同意
if (-not $Yes -and [string](Read-Host (T '要繼續嗎？[y/N]' 'Continue? [y/N]')) -notmatch '^\s*(y|yes)\s*$') { exit 1 }

foreach ($package in $packages) {
    Write-Host "`n>>> $package" -ForegroundColor Cyan
    # 單一套件失敗時繼續裝其他的，最後一起回報
    try { Install-Package $package } catch { Write-Host $_.Exception.Message -ForegroundColor Red }
}

Write-Host (T "`n確認安裝結果" "`nVerifying")
Update-SessionPath
$failed = 0
$manual = @()
foreach ($language in $missing + $offPath) {
    $result = Find-Language $language
    if ($result.Exe -and -not $result.OnPath) {
        # Python 要放最前面，否則會先找到 WindowsApps 的 Microsoft Store 捷徑
        Add-UserPath (Split-Path $result.Exe) -First:($language.Key -eq 'python')
        Update-SessionPath
        $first = @(Get-OnPath $language.Command)
        $result.OnPath = $first.Count -gt 0 -and $first[0] -eq $result.Exe
        if (-not $result.OnPath) { $manual += "  $($language.Name): $($result.Exe)" }
    }
    if (-not $result.Exe) { $failed++ }
    Write-Status $language $result
}

if ($manual.Count -gt 0) {
    Write-Host (T "`nPATH 上有另一個無法使用的版本排在前面，請到 EZCS「設定 → 資料管理 → 執行環境」填入：" "`nAnother version that does not work comes first on PATH. Enter these in EZCS under Settings > Data Management > Runtime Environment:")
    $manual | ForEach-Object { Write-Host $_ }
}
if ($failed -gt 0) {
    Write-Host (T "`n$failed 種語言仍無法使用。可以重新執行一次，或參考上方訊息手動安裝。" "`n$failed language(s) still do not work. Run this again, or install them manually using the messages above.") -ForegroundColor Red
    exit 1
}
Write-Host (T "`n完成。如果 EZCS 正在執行，請重新啟動它。" "`nDone. If EZCS is running, restart it.") -ForegroundColor Green
exit 0
