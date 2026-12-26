# EZCS 官方網站

React + Vite 製作的單頁介紹網站，提供繁體中文 (`/`) 與英文 (`/en/`)。建置時會預先產生 HTML，由 GitHub Actions 部署到 GitHub Pages。

## 本機開發

需要 Node.js 24 以上。

```bash
cd website
npm ci
npm run dev       # 開發模式，英文版在 /en/
npm run build     # 產生 dist/
npm run preview   # 以 http://localhost:4173/EZCS/ 預覽 dist；加上 -- --root 模擬自訂網域
npm run check     # 型別檢查，並核對題數、下載檔、影片與字型
```

## 修改內容

| 要改什麼 | 位置 |
| --- | --- |
| 文案、題庫清單、問答、授權說明 | `src/content/site.ts` |
| 版本號與下載檔 | 部署時自動從 GitHub Releases 取得 (`npm run release-info`) |
| 影片、字幕、截圖 | `public/media/`，重錄方式見 `recorder/README.md` |
| 影片章節 | `src/content/media.json` |
| 社群預覽圖 | `public/og.*.png`，由 `scripts/make-og.py` 產生 |
| 顏色與版面 | `src/styles.css`；外框 (檔案樹、分頁、狀態列) 在 `src/App.tsx` |
| 動態效果 | `src/motion.css`；捲動進場與目前段落的偵測在 `src/motion.ts` |

要讓新的區塊捲動進場，在元素加上 `data-reveal`：`title` 標題、`block` 整塊、`scan` 截圖、`marks` 語言清單、`rows` 表格列。使用者的系統設定為「減少動態效果」時，全部直接顯示。

改了文案後若 `npm run check` 顯示標題字型缺字，下載 [NotoSansTC[wght].ttf](https://github.com/google/fonts/tree/main/ofl/notosanstc) 再執行：

```bash
npm run font -- <字型檔路徑>
```

## 部署到 GitHub Pages

第一次需要在 GitHub 開啟：**Settings → Pages → Build and deployment → Source 選 GitHub Actions**。

之後 `website/` 或題庫 CSV 有變動並推送到 `main`，或是新版本發布完成，`Website` 工作流程就會自動部署。也可以在 Actions 頁面手動執行。

## 使用自訂子網域 (Cloudflare)

以 `ezcs.example.com` 為例：

1. Cloudflare → DNS 新增記錄：類型 `CNAME`、名稱 `ezcs`、目標 `kevin99872.github.io`、Proxy 狀態先選 **DNS only** (灰色雲)。
2. GitHub → Settings → Pages → Custom domain 填入 `ezcs.example.com` 並儲存，等 DNS 檢查通過、憑證簽發完成。
3. 勾選 **Enforce HTTPS**。
4. 到 Actions 手動執行一次 `Website`，讓 canonical、社群預覽圖與 sitemap 改用新網域。

若之後要開啟 Cloudflare Proxy (橘色雲)，SSL/TLS 模式請用 **Full**；用 Flexible 會造成無限重新導向。

不需要在專案裡放 `CNAME` 檔：使用 GitHub Actions 部署時，網域以 Pages 設定為準。資源都用相對路徑，子路徑與網域根目錄都能直接使用。

## 字型授權

- 標題：Noto Sans TC (子集)，SIL OFL 1.1，見 `src/fonts/OFL-NotoSansTC.txt`
- 程式碼：Cascadia Code，SIL OFL 1.1，由 `@fontsource/cascadia-code` 提供
