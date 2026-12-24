# 操作影片錄製工具

網站上的操作影片與截圖都由這個工具產生。它以無頭模式啟動真正的 EZCS 介面（`desktop/B3`），送出滑鼠與鍵盤操作，再把每一格畫面交給 ffmpeg。不需要螢幕錄影，也不會碰到你的桌面。

程式改版後，重錄一次就能更新網站素材。

## 會用到

- .NET 10 SDK
- Python 3（示範題目用 Python 作答）與 Pillow
- ffmpeg（需含 libx264）；沒有的話可用 `pip install imageio-ffmpeg` 取得
- 只有 `ai` 片段與 `localai` 截圖需要：執行中的 Ollama 與 `qwen2.5:7b` 模型
- 只有 `import` 片段需要網路：它會真的從 GitHub 下載題庫

## 重新錄製

在專案根目錄執行（PowerShell）。`$out` 請放在專案外面，避免建置產物與錄影原檔進到儲存庫：

```powershell
$out = "$env:TEMP\ezcs-media"
$env:FFMPEG = "ffmpeg"   # 或 ffmpeg.exe 的完整路徑
dotnet build website/recorder/Recorder.csproj -c Release --artifacts-path "$out\build"

foreach ($lang in "zh", "en") {
  foreach ($clip in "import", "exam", "ai", "themes", "hero", "shots") {
    & "$out\build\bin\Recorder\release\Recorder.exe" $clip $lang "$out\raw"
  }
}

python website/recorder/finish.py "$out\raw" $env:FFMPEG
```

請一次錄一支。同時錄多支時繪圖跟不上，影片會有較多重複格。

## 檔案

| 檔案 | 內容 |
| --- | --- |
| `Program.cs` | 每支影片的腳本、字幕與章節 |
| `Stage.cs` | 錄影、游標、滑鼠與鍵盤操作 |
| `finish.py` | 壓縮影片、轉 WebP、產生 `media.json` |

## 哪些部分不是原始畫面

- 游標與點擊波紋是疊上去的，因為無頭模式沒有系統游標。
- 模擬考的抽題會指定亂數種子，讓每次錄到的題目相同。
- `ai` 片段的回答由本機模型即時產生，先以真實速度錄製；電腦較慢時，久等的部分會快轉，字幕與 `media.json` 的 `spedUp` 會註明。

## 資料安全

工具啟動時會建立暫存資料夾，並用 `B3_DATA_DIR` 把資料庫與設定都導過去。若導向失敗會直接中止，不會讀寫你的題庫、作答紀錄或 API Key。
