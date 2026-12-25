# EZCS 原創 Python 基礎題庫

本題庫為 EZCS 專案原創，共 50 題（EZPY001 ~ EZPY050），主題為 Python 基礎：變數、條件判斷、迴圈、串列、字典、函式觀念、字串格式化與簡單的標準輸入輸出，適合準備資訊類證照考試的初學至中階學習者。

## 內容

- `EZCS-Original-Python-problems.csv`：可匯入 EZCS 的題庫檔（UTF-8，每個測資一列，共 248 列）。
- `EZPYxxx.txt`：每題一份純文字檔（題目、參考解法、測資）。

## 難度統計

| 難度 | 題數 |
|---|---|
| 1（簡單） | 20 |
| 2（中等） | 20 |
| 3（困難） | 10 |

## 匯入方式

1. 開啟 EZCS，進入題庫匯入功能。
2. 選擇本資料夾的 `EZCS-Original-Python-problems.csv`。
3. 匯入後考試類別會顯示為「EZCS 原創」。

## 評分與測資說明

- 以標準輸入／輸出判題；比對時每行去除前後空白、行內連續空白視為一個、忽略結尾空行。
- 每題 4~6 筆測資，前 1~2 筆為範例（IsExample = True）；所有預期輸出皆由參考解法實際執行產生。
- 需要四捨五入的題目皆在題目中明確寫出規則。

## 重新產生

```
PYTHONUTF8=1 python scripts/generate_original_python_csv.py
```

## 著作權與授權

本題庫所有題目、範例與參考解法皆為 EZCS 專案原創作品，未抄錄或改寫任何既有考試或題庫。授權條款：MIT-NC，可自由使用、修改與分享，但不得作商業用途，詳見 [LICENSE-QUESTION-BANKS.md](../LICENSE-QUESTION-BANKS.md)。
