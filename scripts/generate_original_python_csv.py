# -*- coding: utf-8 -*-
"""EZCS 原創 Python 基礎題庫產生器 (EZPY001..EZPY050)。
執行：PYTHONUTF8=1 python scripts/generate_original_python_csv.py
會執行每份參考解法產生 ExpectedOutput，輸出 CSV、每題 TXT 與驗證結果。"""
import csv, os, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "EZCS-Original-Python-problem-list")
PROBLEMS = []

def P(diff, title, story, inp, out, sol, tests):
    PROBLEMS.append(dict(diff=diff, title=title, story=story, inp=inp, out=out,
                         sol=sol.strip("\n") + "\n", tests=tests))

# ---------------- 難度 1 (20 題) ----------------
P(1, "攝氏轉華氏", "氣象站給你一個整數攝氏溫度 C，請依公式 F = C × 9 / 5 + 32 換算成華氏溫度。",
  "一行，一個整數 C（-300 ≤ C ≤ 300）。", "一行，華氏溫度 F，四捨五入顯示到小數點後 1 位（本題結果必為恰好 1 位小數，無進位爭議）。",
  r'''
c = int(input())
print(f"{c * 9 / 5 + 32:.1f}")
''', ["100", "37", "-40", "0", "25"])

P(1, "三數的極值與總和", "輸入三個整數，請找出其中最大值、最小值，並計算三者總和。",
  "一行，三個以空白分隔的整數（絕對值不超過 10000）。", "一行，依序輸出最大值、最小值、總和，以一個空白分隔。",
  r'''
a, b, c = map(int, input().split())
print(max(a, b, c), min(a, b, c), a + b + c)
''', ["3 9 5", "-4 -10 7", "5 5 5", "0 -1 1", "10000 -10000 123"])

P(1, "奇偶與個位數", "輸入一個整數 n，判斷它是奇數還是偶數，並輸出其個位數字（負數取絕對值的個位）。",
  "一行，一個整數 n（絕對值不超過 10^9）。", "第一行輸出「奇數」或「偶數」。\n第二行輸出 n 的個位數字。",
  r'''
n = int(input())
print("偶數" if n % 2 == 0 else "奇數")
print(abs(n) % 10)
''', ["27", "130", "-45", "0", "-8"])

P(1, "成績等級換算", "某社團依分數給等級：90 以上為 A，80~89 為 B，70~79 為 C，60~69 為 D，其餘為 F。請輸出等級。",
  "一行，一個整數分數（0 ≤ score ≤ 100）。", "一行，一個大寫英文字母等級。",
  r'''
s = int(input())
if s >= 90:
    print("A")
elif s >= 80:
    print("B")
elif s >= 70:
    print("C")
elif s >= 60:
    print("D")
else:
    print("F")
''', ["95", "80", "69", "70", "59", "100"])

P(1, "閏年判斷", "西元年份若能被 4 整除且不能被 100 整除，或能被 400 整除，即為閏年。請判斷輸入年份。",
  "一行，一個正整數年份。", "一行，閏年輸出「閏年」，否則輸出「平年」。",
  r'''
y = int(input())
print("閏年" if (y % 4 == 0 and y % 100 != 0) or y % 400 == 0 else "平年")
''', ["2024", "1900", "2000", "2023", "2100"])

P(1, "偶數累加", "給定正整數 n，請用迴圈計算 1 到 n 之間（含 n）所有偶數的總和。",
  "一行，一個正整數 n（n ≤ 100000）。", "一行，偶數總和。",
  r'''
n = int(input())
t = 0
for i in range(1, n + 1):
    if i % 2 == 0:
        t += i
print(t)
''', ["10", "1", "7", "100", "99999"])

P(1, "單列乘法表", "輸入整數 n（1~9），請輸出 n 乘以 1 到 9 的結果，全部排在同一行。",
  "一行，一個整數 n（1 ≤ n ≤ 9）。", "一行，共 9 個整數，以一個空白分隔。",
  r'''
n = int(input())
print(" ".join(str(n * i) for i in range(1, 10)))
''', ["3", "9", "1", "7", "5"])

P(1, "字串反轉與長度", "輸入一行字串（可含空白），請輸出反轉後的字串以及原字串的字元數（空白也算）。",
  "一行，長度 1~100 的字串，不含前後多餘空白。", "第一行為反轉後的字串。\n第二行為字元數。",
  r'''
s = input()
print(s[::-1])
print(len(s))
''', ["hello world", "Python", "a b c", "12345", "EZCS 2024"])

P(1, "母音計數", "輸入一行英文字串，計算其中母音字母（a, e, i, o, u，不分大小寫）出現的總次數。",
  "一行，長度 1~200 的字串。", "一行，母音個數。",
  r'''
s = input().lower()
print(sum(1 for ch in s if ch in "aeiou"))
''', ["Information Technology", "rhythm", "AEIOU aeiou", "Hello, World!", "xyz 123"])

P(1, "秒數轉時分秒", "輸入一個非負整數秒數，請轉換為「時:分:秒」格式，分與秒固定兩位數，小時不補零。",
  "一行，一個整數 s（0 ≤ s ≤ 1000000）。", "一行，格式為 H:MM:SS。",
  r'''
s = int(input())
print(f"{s // 3600}:{s // 60 % 60:02d}:{s % 60:02d}")
''', ["3661", "59", "0", "86399", "360000"])

P(1, "平均與總和", "第一行給整數個數 n，第二行給 n 個整數。請輸出總和與平均數。",
  "第一行為 n（n 只會是 3、4 或 5）。\n第二行為 n 個整數，以空白分隔。", "一行，總和與平均數以一個空白分隔，平均數四捨五入到小數點後 2 位（本題數據不會剛好落在 0.005 邊界）。",
  r'''
n = int(input())
a = list(map(int, input().split()))
print(sum(a), f"{sum(a) / n:.2f}")
''', ["3\n10 20 25", "4\n1 2 3 5", "5\n-3 4 8 0 11", "3\n7 7 8", "5\n100 99 98 97 96"])

P(1, "最大值的位置", "輸入一個整數序列，找出最大值，並輸出它第一次出現的位置（從 1 開始計數）。",
  "第一行為 n（1 ≤ n ≤ 100）。\n第二行為 n 個整數。", "一行，最大值與其第一次出現的位置，以空白分隔。",
  r'''
n = int(input())
a = list(map(int, input().split()))
m = max(a)
print(m, a.index(m) + 1)
''', ["5\n3 9 2 9 1", "1\n-5", "4\n-1 -2 -3 -1", "6\n1 2 3 4 5 6", "3\n8 8 8"])

P(1, "階乘計算", "輸入整數 n（0~12），請輸出 n!（n 的階乘；0! = 1）。",
  "一行，一個整數 n。", "一行，n! 的值。",
  r'''
n = int(input())
r = 1
for i in range(2, n + 1):
    r *= i
print(r)
''', ["5", "0", "1", "10", "12"])

P(1, "數字各位數和", "輸入一個非負整數，請輸出它的位數，以及各位數字的總和。",
  "一行，一個非負整數（不超過 10^18，無多餘前導零）。", "一行，位數與數字和，以空白分隔。",
  r'''
s = input().strip()
print(len(s), sum(int(c) for c in s))
''', ["12345", "0", "9090", "999999999999999999", "100200"])

P(1, "迴文檢查", "輸入一行英文字串，忽略大小寫與空白後，判斷是否為迴文（正讀反讀相同）。",
  "一行，長度 1~100 的字串，只含英文字母與空白。", "一行，是迴文輸出 YES，否則輸出 NO。",
  r'''
s = input().replace(" ", "").lower()
print("YES" if s == s[::-1] else "NO")
''', ["Never odd or even", "Python", "A", "Was it a car", "No lemon no melon"])

P(1, "計程車費用", "某地計程車前 1000 公尺收費 85 元；超過的部分每 200 公尺（不足 200 公尺以 200 公尺計）加收 5 元。請依行駛距離計算車資。",
  "一行，一個正整數距離 d（公尺，d ≤ 100000）。", "一行，車資整數。",
  r'''
d = int(input())
if d <= 1000:
    print(85)
else:
    extra = (d - 1000 + 199) // 200
    print(85 + 5 * extra)
''', ["800", "1000", "1001", "1400", "5230"])

P(1, "星號三角形", "輸入整數 n，請印出 n 列的直角三角形，第 i 列有 i 個星號。",
  "一行，一個整數 n（1 ≤ n ≤ 20）。", "n 行，第 i 行為 i 個連續的 *。",
  r'''
n = int(input())
for i in range(1, n + 1):
    print("*" * i)
''', ["3", "1", "5", "6"])

P(1, "大小寫互換", "輸入一行字串，請把大寫字母轉小寫、小寫轉大寫，其他字元不變，並輸出原字串中大寫字母的數量。",
  "一行，長度 1~100 的字串。", "第一行為互換後的字串。\n第二行為原字串的大寫字母個數。",
  r'''
s = input()
print(s.swapcase())
print(sum(1 for c in s if c.isupper()))
''', ["Hello World", "abc", "ABC def 123", "EZCS-Python", "x"])

P(1, "最大公因數與最小公倍數", "輸入兩個正整數，請用輾轉相除法（迴圈）求最大公因數與最小公倍數。",
  "一行，兩個正整數 a, b（≤ 100000）。", "一行，最大公因數與最小公倍數，以空白分隔。",
  r'''
a, b = map(int, input().split())
x, y = a, b
while y:
    x, y = y, x % y
print(x, a * b // x)
''', ["12 18", "7 13", "100 25", "1 1", "84 36"])

P(1, "滴答報數", "從 1 數到 n，每個數字印一行：若為 3 的倍數印 Tick，5 的倍數印 Tock，同時為 3 與 5 的倍數印 TickTock，否則印數字本身。",
  "一行，一個整數 n（1 ≤ n ≤ 100）。", "n 行，依序對應 1 到 n。",
  r'''
n = int(input())
for i in range(1, n + 1):
    if i % 15 == 0:
        print("TickTock")
    elif i % 3 == 0:
        print("Tick")
    elif i % 5 == 0:
        print("Tock")
    else:
        print(i)
''', ["5", "15", "2", "20"])

# ---------------- 難度 2 (20 題) ----------------
P(2, "單字頻率統計", "輸入一行以空白分隔的英文單字，請不分大小寫（一律轉成小寫）統計每個單字出現次數。",
  "一行，1~100 個單字，只含英文字母。", "每個相異單字一行，格式「單字 次數」。依次數由大到小排序，次數相同者依單字字典序由小到大。",
  r'''
words = input().lower().split()
d = {}
for w in words:
    d[w] = d.get(w, 0) + 1
for w, c in sorted(d.items(), key=lambda x: (-x[1], x[0])):
    print(w, c)
''', ["the cat and The dog and the bird", "a b c", "Go go GO", "to be or not to be", "x"])

P(2, "字母出現次數", "輸入一行字串，請統計英文字母（不分大小寫，一律視為小寫）各出現幾次，非字母字元忽略。",
  "一行，長度 1~200 的字串，至少含一個英文字母。", "出現過的字母各一行，格式「字母:次數」，依字母順序 a~z 排列。",
  r'''
s = input().lower()
d = {}
for ch in s:
    if "a" <= ch <= "z":
        d[ch] = d.get(ch, 0) + 1
for k in sorted(d):
    print(f"{k}:{d[k]}")
''', ["Banana", "Hello, World!", "aAaA 11", "zebra"])

P(2, "成績查詢", "先輸入 n 位學生的姓名與成績，再輸入 q 筆查詢姓名。找得到就輸出成績，找不到輸出 NOT FOUND。若同名重複出現，以最後一次輸入的成績為準。",
  "第一行為 n。\n接著 n 行，每行「姓名 成績」（姓名無空白，成績為整數）。\n再一行為 q。\n接著 q 行，每行一個姓名。", "q 行，依序對應每筆查詢的結果。",
  r'''
n = int(input())
d = {}
for _ in range(n):
    name, sc = input().split()
    d[name] = int(sc)
q = int(input())
for _ in range(q):
    name = input().strip()
    print(d[name] if name in d else "NOT FOUND")
''', ["3\nAmy 90\nBob 75\nCindy 88\n2\nBob\nDavid", "2\nAmy 60\nAmy 85\n1\nAmy", "1\nZed 100\n3\nzed\nZed\nAmy", "4\nA 1\nB 2\nC 3\nD 4\n4\nD\nC\nB\nA"])

P(2, "去除重複保留順序", "給定一個整數序列，請刪除重複的元素，只保留每個數字第一次出現的位置，其餘順序不變。",
  "第一行為 n（1 ≤ n ≤ 100）。\n第二行為 n 個整數。", "一行，處理後的序列，以空白分隔。",
  r'''
n = int(input())
a = input().split()
seen = set()
res = []
for x in a:
    v = int(x)
    if v not in seen:
        seen.add(v)
        res.append(v)
print(*res)
''', ["7\n3 1 3 2 1 5 2", "3\n4 4 4", "4\n1 2 3 4", "5\n-1 -1 0 0 -1", "1\n9"])

P(2, "序列右旋", "將整數序列向右旋轉 k 次：每次把最後一個元素移到最前面。k 可能大於序列長度。",
  "第一行為 n（1 ≤ n ≤ 50）。\n第二行為 n 個整數。\n第三行為 k（0 ≤ k ≤ 1000）。", "一行，旋轉後的序列，以空白分隔。",
  r'''
n = int(input())
a = input().split()
k = int(input()) % n
print(*(a[n - k:] + a[:n - k]))
''', ["5\n1 2 3 4 5\n2", "4\n10 20 30 40\n0", "3\n7 8 9\n4", "1\n5\n100", "6\n1 2 3 4 5 6\n6"])

P(2, "質數列表", "請列出 2 到 n（含）之間所有質數。若沒有任何質數，輸出 NONE。",
  "一行，一個整數 n（1 ≤ n ≤ 1000）。", "一行，所有質數由小到大，以空白分隔；或 NONE。",
  r'''
n = int(input())
ps = []
for x in range(2, n + 1):
    ok = True
    d = 2
    while d * d <= x:
        if x % d == 0:
            ok = False
            break
        d += 1
    if ok:
        ps.append(x)
print(*ps) if ps else print("NONE")
''', ["20", "1", "2", "50", "100"])

P(2, "費氏數列", "費氏數列定義為 F1 = 1，F2 = 1，之後每項為前兩項之和。請輸出前 n 項，以及這 n 項的總和。",
  "一行，一個整數 n（1 ≤ n ≤ 40）。", "第一行為前 n 項，以空白分隔。\n第二行為總和。",
  r'''
n = int(input())
f = []
a, b = 1, 1
for _ in range(n):
    f.append(a)
    a, b = b, a + b
print(*f)
print(sum(f))
''', ["7", "1", "2", "10", "30"])

P(2, "凱薩密碼", "凱薩密碼把每個英文字母往後位移 k 位（z 後接 a，Z 後接 A），大小寫保持不變，非字母字元不變。k 可為負數，表示往前位移。",
  "第一行為整數 k（-1000 ≤ k ≤ 1000）。\n第二行為要加密的字串。", "一行，加密後的字串。",
  r'''
k = int(input())
s = input()
r = []
for ch in s:
    if "a" <= ch <= "z":
        r.append(chr((ord(ch) - 97 + k) % 26 + 97))
    elif "A" <= ch <= "Z":
        r.append(chr((ord(ch) - 65 + k) % 26 + 65))
    else:
        r.append(ch)
print("".join(r))
''', ["3\nHello, World!", "-3\nKhoor, Zruog!", "26\nNo change", "29\nxyz XYZ", "-1\nabc"])

P(2, "進位轉換", "請把非負十進位整數 n 轉換成 b 進位（2 ≤ b ≤ 16）。大於 9 的位數用大寫 A~F 表示。請勿直接使用 bin / hex 等內建轉換函式。",
  "一行，兩個整數 n 與 b（0 ≤ n ≤ 10^9）。", "一行，轉換後的字串。",
  r'''
n, b = map(int, input().split())
digits = "0123456789ABCDEF"
if n == 0:
    print("0")
else:
    r = ""
    while n > 0:
        r = digits[n % b] + r
        n //= b
    print(r)
''', ["10 2", "255 16", "0 7", "100 8", "123456789 16", "31 5"])

P(2, "連續字元壓縮", "請將字串中連續相同的字元壓縮成「字元+次數」。例如 aaabcc 變成 a3b1c2。",
  "一行，長度 1~100 的字串，不含空白。", "一行，壓縮後的結果。",
  r'''
s = input().strip()
res = []
i = 0
while i < len(s):
    j = i
    while j < len(s) and s[j] == s[i]:
        j += 1
    res.append(f"{s[i]}{j - i}")
    i = j
print("".join(res))
''', ["aaabcc", "z", "abc", "xxxxxxxxxxxx", "aabbaa"])

P(2, "第二大的相異數", "給定整數序列，請找出「第二大的相異數值」（重複的數值只算一個）。若相異數值不足兩個，輸出 NONE。",
  "第一行為 n（1 ≤ n ≤ 100）。\n第二行為 n 個整數。", "一行，第二大的相異數值或 NONE。",
  r'''
n = int(input())
a = sorted(set(map(int, input().split())), reverse=True)
print(a[1] if len(a) >= 2 else "NONE")
''', ["5\n3 9 9 7 1", "3\n5 5 5", "2\n-1 -5", "1\n8", "6\n10 10 9 9 8 8"])

P(2, "矩陣轉置", "給定 r 列 c 行的整數矩陣，請輸出它的轉置矩陣（c 列 r 行）。",
  "第一行為 r 與 c（1 ≤ r, c ≤ 10）。\n接著 r 行，每行 c 個整數。", "c 行，每行 r 個整數，以空白分隔。",
  r'''
r, c = map(int, input().split())
m = [input().split() for _ in range(r)]
for j in range(c):
    print(*(m[i][j] for i in range(r)))
''', ["2 3\n1 2 3\n4 5 6", "1 1\n7", "3 2\n1 2\n3 4\n5 6", "1 4\n9 8 7 6"])

P(2, "迷你電話簿", "請實作電話簿，支援三種指令：ADD 姓名 號碼（新增或覆蓋）、DEL 姓名（刪除，若不存在則忽略）、FIND 姓名（輸出號碼，不存在輸出 NONE）。",
  "第一行為指令數 q。\n接著 q 行，每行一個指令（姓名與號碼皆不含空白）。", "每個 FIND 指令輸出一行結果，依指令順序。",
  r'''
q = int(input())
book = {}
for _ in range(q):
    p = input().split()
    if p[0] == "ADD":
        book[p[1]] = p[2]
    elif p[0] == "DEL":
        book.pop(p[1], None)
    else:
        print(book.get(p[1], "NONE"))
''', ["5\nADD amy 0911\nFIND amy\nDEL amy\nFIND amy\nFIND bob", "3\nADD x 1\nADD x 2\nFIND x", "4\nDEL a\nADD a 5\nFIND a\nFIND b", "2\nADD k 000\nFIND k"])

P(2, "括號配對", "字串只含 ( ) [ ] { } 六種括號。請判斷括號是否正確配對且巢狀合法。",
  "一行，長度 1~100 的括號字串。", "一行，合法輸出 YES，否則輸出 NO。",
  r'''
s = input().strip()
pair = {")": "(", "]": "[", "}": "{"}
st = []
ok = True
for ch in s:
    if ch in "([{":
        st.append(ch)
    else:
        if not st or st.pop() != pair[ch]:
            ok = False
            break
print("YES" if ok and not st else "NO")
''', ["([]{})", "([)]", "((", ")(", "{[()()]}", "]"])

P(2, "兩數和配對", "給定整數序列與目標值 t，請計算有多少組位置 i < j 滿足 a[i] + a[j] = t。",
  "第一行為 n（2 ≤ n ≤ 100）。\n第二行為 n 個整數。\n第三行為 t。", "一行，配對組數。",
  r'''
n = int(input())
a = list(map(int, input().split()))
t = int(input())
c = 0
for i in range(n):
    for j in range(i + 1, n):
        if a[i] + a[j] == t:
            c += 1
print(c)
''', ["5\n1 2 3 4 5\n6", "4\n2 2 2 2\n4", "3\n1 1 1\n5", "6\n-1 1 0 0 2 -2\n0", "2\n10 20\n30"])

P(2, "一年中的第幾天", "輸入西元年月日（保證為合法日期），請計算它是該年的第幾天。閏年規則：能被 4 整除且不能被 100 整除，或能被 400 整除。",
  "一行，三個整數 y m d。", "一行，第幾天。",
  r'''
y, m, d = map(int, input().split())
days = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
if (y % 4 == 0 and y % 100 != 0) or y % 400 == 0:
    days[1] = 29
print(sum(days[:m - 1]) + d)
''', ["2024 3 1", "2023 3 1", "2023 12 31", "2000 12 31", "1900 1 1", "2100 3 1"])

P(2, "購物車結帳", "購物車有 n 項商品，每項有名稱、單價（整數）、數量。小計滿 1000 元打 9 折（90%），滿 5000 元打 8 折（80%），其餘不打折。應付金額 = 小計 × 折扣百分比 ÷ 100，並無條件捨去到整數。",
  "第一行為 n。\n接著 n 行，每行「名稱 單價 數量」。", "第一行「小計：X」。\n第二行「折扣：Y%」（Y 為 100、90 或 80）。\n第三行「應付：Z」。",
  r'''
n = int(input())
total = 0
for _ in range(n):
    name, price, qty = input().split()
    total += int(price) * int(qty)
pct = 80 if total >= 5000 else 90 if total >= 1000 else 100
print(f"小計：{total}")
print(f"折扣：{pct}%")
print(f"應付：{total * pct // 100}")
''', ["2\npen 15 10\nbook 120 3", "1\nlaptop 25000 1", "3\na 333 1\nb 333 1\nc 333 1", "2\ngum 7 3\nmug 99 1", "1\nbox 1000 1"])

P(2, "對齊成績表", "輸入 n 位學生的英文姓名與分數，請輸出對齊的成績表：姓名靠左、佔 8 格，接著「|」，分數靠右、佔 5 格。最後多一列 Total，顯示分數總和，格式相同。",
  "第一行為 n。\n接著 n 行，每行「姓名 分數」（姓名僅含英文字母，不超過 8 字）。", "n + 1 行，格式為 f\"{姓名:<8}|{分數:>5}\"。",
  r'''
n = int(input())
t = 0
for _ in range(n):
    name, sc = input().split()
    t += int(sc)
    print(f"{name:<8}|{int(sc):>5}")
print(f"{'Total':<8}|{t:>5}")
''', ["2\nAmy 90\nBob 7", "1\nChristop 100", "3\nA 1\nB 22\nC 333", "2\nZed 0\nYan 45"])

P(2, "眾數", "給定整數序列，請找出出現次數最多的數值（眾數）。若有多個，輸出其中最小的。",
  "第一行為 n（1 ≤ n ≤ 100）。\n第二行為 n 個整數。", "一行，眾數與其出現次數，以空白分隔。",
  r'''
n = int(input())
a = list(map(int, input().split()))
cnt = {}
for x in a:
    cnt[x] = cnt.get(x, 0) + 1
best = max(cnt.values())
print(min(k for k, v in cnt.items() if v == best), best)
''', ["6\n1 2 2 3 3 4", "4\n5 5 5 1", "3\n-1 -2 -3", "7\n9 9 8 8 7 7 7", "1\n42"])

P(2, "羅馬數字轉換", "請把羅馬數字（I=1, V=5, X=10, L=50, C=100, D=500, M=1000）轉成整數。若小符號在大符號左邊，則為減法，例如 IV = 4、XC = 90。",
  "一行，一個合法的羅馬數字（對應 1~3999）。", "一行，對應的整數。",
  r'''
v = {"I": 1, "V": 5, "X": 10, "L": 50, "C": 100, "D": 500, "M": 1000}
s = input().strip()
t = 0
for i, ch in enumerate(s):
    if i + 1 < len(s) and v[ch] < v[s[i + 1]]:
        t -= v[ch]
    else:
        t += v[ch]
print(t)
''', ["III", "IV", "LVIII", "MCMXCIV", "MMMCMXCIX", "XL"])

# ---------------- 難度 3 (10 題) ----------------
P(3, "簡易銀行帳戶", "模擬一個帳戶。第一行給初始餘額。指令有：DEPOSIT x（存入 x）、WITHDRAW x（提領 x，每次成功提領另收手續費 1 元；若餘額 < x + 1 則輸出 INSUFFICIENT 且餘額不變）、QUERY（輸出目前餘額）、END（結束，輸出「FINAL 餘額」）。",
  "第一行為初始餘額（非負整數）。\n之後每行一個指令，直到 END。", "QUERY 與提領失敗時各輸出一行；結束時輸出 FINAL 後接一個空白與最終餘額。",
  r'''
bal = int(input())
while True:
    p = input().split()
    if p[0] == "END":
        print("FINAL", bal)
        break
    elif p[0] == "DEPOSIT":
        bal += int(p[1])
    elif p[0] == "WITHDRAW":
        x = int(p[1])
        if bal >= x + 1:
            bal -= x + 1
        else:
            print("INSUFFICIENT")
    else:
        print(bal)
''', ["100\nDEPOSIT 50\nQUERY\nWITHDRAW 100\nQUERY\nEND", "10\nWITHDRAW 10\nWITHDRAW 9\nQUERY\nEND", "0\nEND", "500\nWITHDRAW 100\nWITHDRAW 100\nWITHDRAW 300\nDEPOSIT 1\nWITHDRAW 300\nEND"])

P(3, "整數算式求值", "輸入一個只含非負整數、+、-、* 與空白的算式，請依「先乘後加減、同級由左而右」的規則計算結果。請勿使用 eval。",
  "一行，算式長度不超過 100，整數不超過 10000，保證合法。", "一行，計算結果（整數，可能為負）。",
  r'''
toks = input().split()
terms = []
sign = 1
i = 0
cur = int(toks[0])
i = 1
while i < len(toks):
    op = toks[i]
    nxt = int(toks[i + 1])
    if op == "*":
        cur *= nxt
    else:
        terms.append(sign * cur)
        sign = 1 if op == "+" else -1
        cur = nxt
    i += 2
terms.append(sign * cur)
print(sum(terms))
''', ["2 + 3 * 4", "10 - 2 * 3 - 1", "5", "2 * 3 * 4 - 5 * 6", "1 - 10 * 10", "7 * 0 + 9"])

P(3, "最長不重複子字串", "給定字串，請找出其中不含重複字元的最長連續子字串的長度。",
  "一行，長度 1~200 的字串，不含空白。", "一行，最長長度。",
  r'''
s = input().strip()
last = {}
start = 0
best = 0
for i, ch in enumerate(s):
    if ch in last and last[ch] >= start:
        start = last[ch] + 1
    last[ch] = i
    best = max(best, i - start + 1)
print(best)
''', ["abcabcbb", "bbbbb", "pwwkew", "a", "abcdef", "abba"])

P(3, "字母異位詞分組", "若兩個單字的字母組成相同（僅順序不同），稱為異位詞。請把輸入單字分組。每組內單字由小到大排序（字典序），各組之間依組內第一個單字由小到大排序。重複的單字視為不同個體，皆保留。",
  "第一行為 n（1 ≤ n ≤ 50）。\n第二行為 n 個小寫英文單字，以空白分隔。", "每組一行，單字以空白分隔。",
  r'''
n = int(input())
words = input().split()
g = {}
for w in words:
    g.setdefault("".join(sorted(w)), []).append(w)
groups = [sorted(v) for v in g.values()]
groups.sort(key=lambda x: x[0])
for x in groups:
    print(*x)
''', ["6\neat tea tan ate nat bat", "3\nabc abc cba", "1\nz", "5\nlisten silent enlist google gogole"])

P(3, "螺旋矩陣", "輸入 n，請產生 n × n 矩陣，從左上角開始以順時針螺旋方式依序填入 1, 2, ..., n²，並輸出矩陣。",
  "一行，一個整數 n（1 ≤ n ≤ 10）。", "n 行，每行 n 個整數，以一個空白分隔。",
  r'''
n = int(input())
m = [[0] * n for _ in range(n)]
dr = [0, 1, 0, -1]
dc = [1, 0, -1, 0]
r = c = d = 0
for v in range(1, n * n + 1):
    m[r][c] = v
    nr, nc = r + dr[d], c + dc[d]
    if not (0 <= nr < n and 0 <= nc < n and m[nr][nc] == 0):
        d = (d + 1) % 4
        nr, nc = r + dr[d], c + dc[d]
    r, c = nr, nc
for row in m:
    print(*row)
''', ["3", "1", "4", "2", "5"])

P(3, "時段合併", "有 n 個會議時段，每個為 [a, b]（a < b）。若兩個時段重疊或首尾相接（一個的結束等於另一個的開始），就必須合併。請輸出合併後的時段，依開始時間由小到大排序。",
  "第一行為 n（1 ≤ n ≤ 50）。\n接著 n 行，每行兩個整數 a b。", "每個合併後時段一行，格式「a b」。",
  r'''
n = int(input())
iv = sorted(tuple(map(int, input().split())) for _ in range(n))
res = []
for a, b in iv:
    if res and a <= res[-1][1]:
        res[-1][1] = max(res[-1][1], b)
    else:
        res.append([a, b])
for a, b in res:
    print(a, b)
''', ["4\n1 3\n2 6\n8 10\n15 18", "2\n1 4\n4 5", "1\n3 9", "5\n10 12\n1 2\n3 4\n2 3\n11 20", "3\n1 10\n2 3\n4 5"])

P(3, "魔方陣檢查", "n × n 方陣若同時滿足：包含 1 到 n² 各一次，且每一列、每一行與兩條對角線的總和都相同，則稱為魔方陣。請判斷輸入方陣是否為魔方陣。",
  "第一行為 n（1 ≤ n ≤ 9）。\n接著 n 行，每行 n 個整數。", "一行，是魔方陣輸出 YES，否則輸出 NO。",
  r'''
n = int(input())
m = [list(map(int, input().split())) for _ in range(n)]
flat = sorted(x for row in m for x in row)
ok = flat == list(range(1, n * n + 1))
if ok:
    t = sum(m[0])
    sums = [sum(r) for r in m]
    sums += [sum(m[i][j] for i in range(n)) for j in range(n)]
    sums.append(sum(m[i][i] for i in range(n)))
    sums.append(sum(m[i][n - 1 - i] for i in range(n)))
    ok = all(s == t for s in sums)
print("YES" if ok else "NO")
''', ["3\n2 7 6\n9 5 1\n4 3 8", "3\n1 2 3\n4 5 6\n7 8 9", "1\n1", "4\n16 2 3 13\n5 11 10 8\n9 7 6 12\n4 14 15 1", "3\n2 7 6\n9 5 1\n4 3 7"])

P(3, "逐位大數加法", "兩個非負整數可能有上百位。請模擬直式加法，由個位開始逐位相加並處理進位，輸出總和。請勿把整個字串直接轉成 int 後相加。",
  "兩行，每行一個非負整數字串（長度 1~200，除 0 外無前導零）。", "一行，總和。",
  r'''
a = input().strip()
b = input().strip()
i, j, carry = len(a) - 1, len(b) - 1, 0
res = []
while i >= 0 or j >= 0 or carry:
    s = carry
    if i >= 0:
        s += ord(a[i]) - 48
        i -= 1
    if j >= 0:
        s += ord(b[j]) - 48
        j -= 1
    res.append(str(s % 10))
    carry = s // 10
print("".join(reversed(res)))
''', ["123\n456", "999\n1", "0\n0", "99999999999999999999\n1", "12345678901234567890\n98765432109876543210", "5\n95"])

P(3, "倉庫進出貨管理", "模擬倉庫庫存。指令：IN 品名 數量（入庫）、OUT 品名 數量（出貨；若庫存不足或品項不存在，輸出 ERROR 品名，庫存不變）、REPORT（依品名字典序列出庫存大於 0 的品項「品名 數量」；若無任何品項輸出 EMPTY）、END（結束）。",
  "每行一個指令，直到 END 為止。品名不含空白，數量為正整數。", "ERROR 與 REPORT 的輸出依指令順序逐行輸出。",
  r'''
stock = {}
while True:
    p = input().split()
    if p[0] == "END":
        break
    if p[0] == "IN":
        stock[p[1]] = stock.get(p[1], 0) + int(p[2])
    elif p[0] == "OUT":
        if stock.get(p[1], 0) >= int(p[2]):
            stock[p[1]] -= int(p[2])
        else:
            print("ERROR", p[1])
    else:
        items = sorted((k, v) for k, v in stock.items() if v > 0)
        if not items:
            print("EMPTY")
        for k, v in items:
            print(k, v)
''', ["IN apple 10\nIN pear 5\nOUT apple 3\nREPORT\nEND", "REPORT\nOUT x 1\nEND", "IN a 2\nOUT a 2\nREPORT\nIN b 1\nOUT b 5\nREPORT\nEND", "IN z 1\nIN y 2\nIN x 3\nREPORT\nEND"])

P(3, "約瑟夫問題", "n 個人編號 1 到 n 圍成一圈，從 1 號開始報數，數到 k 的人出列，然後從下一位重新從 1 報數，直到所有人都出列。請輸出出列順序與最後一位出列者的編號。",
  "一行，兩個整數 n 與 k（1 ≤ n ≤ 100，1 ≤ k ≤ 100）。", "第一行為出列順序，以空白分隔。\n第二行為最後一位出列者的編號。",
  r'''
n, k = map(int, input().split())
people = list(range(1, n + 1))
idx = 0
order = []
while people:
    idx = (idx + k - 1) % len(people)
    order.append(people.pop(idx))
print(*order)
print(order[-1])
''', ["5 2", "7 3", "1 5", "4 1", "10 4"])

assert len(PROBLEMS) == 50, len(PROBLEMS)
assert [p["diff"] for p in PROBLEMS].count(1) == 20
assert [p["diff"] for p in PROBLEMS].count(2) == 20
assert [p["diff"] for p in PROBLEMS].count(3) == 10

HEADER = ["ProblemCode", "ExamType", "Title", "Description", "Difficulty", "Status",
          "SolutionLanguage", "SolutionCode", "OrderIndex", "IsExample", "TestInput", "ExpectedOutput"]
DIFFNAME = {1: "簡單", 2: "中等", 3: "困難"}

def run(code, inp):
    r = subprocess.run([sys.executable, "-X", "utf8", "-I", "-c", code], input=inp + "\n", capture_output=True,
                       text=True, encoding="utf-8", timeout=10, env={**os.environ, "PYTHONUTF8": "1"})
    if r.returncode != 0:
        raise RuntimeError(r.stderr)
    return "\n".join(l.rstrip() for l in r.stdout.rstrip("\n").split("\n"))

def norm(s):
    lines = [" ".join(l.split()) for l in s.replace("\r\n", "\n").split("\n")]
    while lines and lines[-1] == "":
        lines.pop()
    return "\n".join(lines)

def main():
    os.makedirs(OUT, exist_ok=True)
    rows = []
    for idx, p in enumerate(PROBLEMS, 1):
        code = f"EZPY{idx:03d}"
        assert 4 <= len(p["tests"]) <= 6, code
        results = [(t, run(p["sol"], t)) for t in p["tests"]]
        for t, o in results:
            assert t.strip() and o.strip() and "\n\n" not in o, (code, t, o)
        ex_in, ex_out = results[0]
        desc = (f"{p['story']}\n輸入格式：\n{p['inp']}\n輸出格式：\n{p['out']}\n"
                f"範例輸入：\n{ex_in}\n範例輸出：\n{ex_out}")
        p["code"], p["desc"], p["results"] = code, desc, results
        for oi, (t, o) in enumerate(results, 1):
            rows.append([code, "EZCS 原創", p["title"], desc, p["diff"], "Active", "Python",
                         p["sol"], oi, "True" if oi <= 2 else "False", t, o])
        with open(os.path.join(OUT, f"{code}.txt"), "w", encoding="utf-8", newline="\n") as f:
            f.write(f"EZCS 原創 {code}  {p['title']}\n\n難度：{DIFFNAME[p['diff']]}\n\n== 題目 ==\n{desc}\n\n")
            f.write(f"== 參考解法 (Python) ==\n{p['sol']}\n")
            for oi, (t, o) in enumerate(results, 1):
                f.write(f"== 範例 {oi} 輸入 ==\n{t}\n== 範例 {oi} 輸出 ==\n{o}\n\n")
    csv_path = os.path.join(OUT, "EZCS-Original-Python-problems.csv")
    with open(csv_path, "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f, lineterminator="\n")
        w.writerow(HEADER)
        w.writerows(rows)
    # 驗證：重讀 CSV，重跑每列解法並以空白正規化比對
    fail = 0
    with open(csv_path, encoding="utf-8-sig", newline="") as f:
        rd = list(csv.DictReader(f))
    assert list(rd[0].keys()) == HEADER
    for r in rd:
        assert r["TestInput"].strip() and r["ExpectedOutput"].strip()
        if norm(run(r["SolutionCode"], r["TestInput"])) != norm(r["ExpectedOutput"]):
            fail += 1
            print("FAIL", r["ProblemCode"], r["OrderIndex"])
    codes = {r["ProblemCode"] for r in rd}
    print(f"題數={len(codes)} 列數={len(rd)} 失敗={fail}")
    readme(len(rd))
    if fail:
        sys.exit(1)

def readme(nrows):
    cnt = {d: sum(1 for p in PROBLEMS if p["diff"] == d) for d in (1, 2, 3)}
    lines = ["# EZCS 原創 Python 基礎題庫", "",
             "本題庫為 EZCS 專案原創，共 50 題（EZPY001 ~ EZPY050），主題為 Python 基礎：變數、條件判斷、迴圈、串列、字典、函式觀念、字串格式化與簡單的標準輸入輸出，適合準備資訊類證照考試的初學至中階學習者。", "",
             "## 內容", "",
             "- `EZCS-Original-Python-problems.csv`：可匯入 EZCS 的題庫檔（UTF-8，每個測資一列，共 %d 列）。" % nrows,
             "- `EZPYxxx.txt`：每題一份純文字檔（題目、參考解法、測資）。", "",
             "## 難度統計", "",
             f"| 難度 | 題數 |\n|---|---|\n| 1（簡單） | {cnt[1]} |\n| 2（中等） | {cnt[2]} |\n| 3（困難） | {cnt[3]} |", "",
             "## 匯入方式", "",
             "1. 開啟 EZCS，進入題庫匯入功能。",
             "2. 選擇本資料夾的 `EZCS-Original-Python-problems.csv`。",
             "3. 匯入後考試類別會顯示為「EZCS 原創」。", "",
             "## 評分與測資說明", "",
             "- 以標準輸入／輸出判題；比對時每行去除前後空白、行內連續空白視為一個、忽略結尾空行。",
             "- 每題 4~6 筆測資，前 1~2 筆為範例（IsExample = True）；所有預期輸出皆由參考解法實際執行產生。",
             "- 需要四捨五入的題目皆在題目中明確寫出規則。", "",
             "## 重新產生", "",
             "```",
             "PYTHONUTF8=1 python scripts/generate_original_python_csv.py",
             "```", "",
             "## 著作權與授權", "",
             "本題庫所有題目、範例與參考解法皆為 EZCS 專案原創作品，未抄錄或改寫任何既有考試或題庫。授權條款：MIT-NC，可自由使用、修改與分享，但不得作商業用途，詳見 [LICENSE-QUESTION-BANKS.md](../LICENSE-QUESTION-BANKS.md)。", ""]
    with open(os.path.join(OUT, "README.md"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))

if __name__ == "__main__":
    main()
