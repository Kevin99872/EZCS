# 本機打包入口：全部交給 scripts/package/package.py (與 CI 相同)，輸出在 dist/<版本>/
# 用法: .\package.ps1            這台機器能做的全部
#       .\package.ps1 windows    只做指定平台 (windows / linux / macos)，其餘參數原樣轉交，例如 --no-publish
# 不在這裡自行 dotnet publish：那樣會略過打包前檢查 (題庫 / 資料庫 / 設定檔 / 金鑰)，
# 而且 Compress-Archive 不保留 Unix 執行權限，Linux / macOS 的 zip 解開後無法啟動
$ErrorActionPreference = "Stop"

$packageArgs = @(if ($args.Count -gt 0) { $args } else { "all" })   # 外層 @() 不可省：單一參數會被攤成字串再逐字展開
$python = Get-Command python, py -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $python) {
    Write-Host "找不到 Python 3，請先安裝: https://www.python.org/downloads/" -ForegroundColor Red
    exit 1
}

& $python.Source (Join-Path $PSScriptRoot "scripts\package\package.py") @packageArgs
exit $LASTEXITCODE
