#!/usr/bin/env python3
"""EZCS 原創題庫「字串處理與數學邏輯」(EZSM001..EZSM050) 產生器。

執行方式 (PowerShell):  $env:PYTHONUTF8=1; python scripts/generate_original_stringsmath_csv.py
功能：
  1. 以子行程實際執行每題參考解法，產生 ExpectedOutput；
  2. 對標示 alt 的題目，以獨立的第二套實作交叉驗證 (含隨機測資)；
  3. 寫出 CSV / 每題 TXT / README.md；
  4. 重新讀回 CSV，逐列重跑解法並以「逐行 strip、行內空白合併、忽略結尾空行」比對。
全部題目皆為 EZCS 專案原創。
"""
import contextlib
import csv
import io
import os
import random
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT_DIR = ROOT / "EZCS-Original-StringsMath-problem-list"
CSV_PATH = OUT_DIR / "EZCS-Original-StringsMath-problems.csv"
EXAM_TYPE = "EZCS 原創"
HEADER = ["ProblemCode", "ExamType", "Title", "Description", "Difficulty", "Status",
          "SolutionLanguage", "SolutionCode", "OrderIndex", "IsExample", "TestInput", "ExpectedOutput"]
DIFF_NAME = {1: "簡單", 2: "中等", 3: "困難"}

PROBLEMS = []


def P(title, diff, desc, sol, tests, alt=None, fuzz=None):
    PROBLEMS.append(dict(title=title, diff=diff, desc=desc.strip("\n"), sol=sol.strip("\n") + "\n",
                         tests=tests, alt=alt, fuzz=fuzz))


def normalize(text):
    lines = [" ".join(l.split()) for l in text.replace("\r\n", "\n").split("\n")]
    while lines and lines[-1] == "":
        lines.pop()
    return "\n".join(lines)


def run_sub(code, stdin):
    env = dict(os.environ, PYTHONUTF8="1")
    r = subprocess.run([sys.executable, "-X", "utf8", "-I", "-c", code], input=stdin.encode("utf-8"),
                       capture_output=True, env=env, timeout=30)
    if r.returncode != 0:
        raise RuntimeError("solution failed: " + r.stderr.decode("utf-8", "replace") + "\nINPUT=" + repr(stdin))
    return r.stdout.decode("utf-8").replace("\r\n", "\n")


_compiled = {}


def run_fast(code, stdin):
    """in-process 執行 (只用於模糊測試交叉驗證)。"""
    if code not in _compiled:
        _compiled[code] = compile(code, "<sol>", "exec")
    out = io.StringIO()
    old = sys.stdin
    sys.stdin = io.StringIO(stdin)
    try:
        with contextlib.redirect_stdout(out):
            exec(_compiled[code], {"__name__": "__main__", "input": lambda: sys.stdin.readline().rstrip("\n")})
    finally:
        sys.stdin = old
    return out.getvalue()


# ===================================================================
# 題目定義
# ===================================================================
# ---------------------------------------------------------------- 難度 1 (001-020)
P("回文偵測器", 1, """
給定一行文字，只考慮其中的英文字母與數字（其餘字元如空白、標點一律忽略），且不分大小寫，判斷它是否為回文（正讀與反讀相同）。

【輸入格式】
一行 ASCII 字串 S。

【輸出格式】
是回文輸出 YES，否則輸出 NO。

【限制】
1 ≤ |S| ≤ 200，S 至少含一個英文字母或數字。""",
r'''
s = input()
t = [c.lower() for c in s if c.isalnum()]
print("YES" if t == t[::-1] else "NO")
''', ["A man, a plan: a canal... Panama!", "Hello, World", "12321", "No lemon, no melon", "ab"])

P("母音與子音計數", 1, """
給定一行由英文字母與空白組成的文字，計算母音字母（a、e、i、o、u，不分大小寫）與子音字母（其餘英文字母）各有幾個。空白不計。

【輸入格式】
一行字串 S。

【輸出格式】
一行兩個整數：母音個數與子音個數，以一個空白分隔。

【限制】
1 ≤ |S| ≤ 200，S 只含英文字母與空白，且至少含一個字母。""",
r'''
s = input()
v = sum(ch in "aeiouAEIOU" for ch in s)
c = sum(ch.isalpha() for ch in s) - v
print(v, c)
''', ["Education is Fun", "rhythm", "AEIOU aeiou", "Python Programming Contest", "x"])

P("連續字元壓縮", 1, """
將字串中連續相同的字元壓縮成「字元＋連續次數」。例如 aaab 壓縮為 a3b1。次數一律以十進位寫出（含次數 1）。大小寫視為不同字元。

【輸入格式】
一行字串 S（不含空白）。

【輸出格式】
壓縮後的字串。

【限制】
1 ≤ |S| ≤ 1000，S 僅含英文字母（大小寫）。""",
r'''
s = input().strip()
out = []
i = 0
while i < len(s):
    j = i
    while j < len(s) and s[j] == s[i]:
        j += 1
    out.append(s[i] + str(j - i))
    i = j
print("".join(out))
''', ["aaabccdddd", "abc", "zzzzzzzzzzzz", "aAaA", "bbBBbb"])

P("字母位移加密", 1, """
對文字做位移加密：每個英文字母往字母表後方移動 K 格（超過 z 或 Z 就回到 a 或 A），大小寫維持不變；非英文字母的字元（空白、數字、標點）原樣保留。

【輸入格式】
第一行整數 K；第二行為要加密的文字（可含空白與標點）。

【輸出格式】
加密後的一行文字。

【限制】
0 ≤ K ≤ 25；文字長度 1 到 200，皆為可見 ASCII 字元或空白。""",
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
''', ["3\nHello, World!", "13\nabc XYZ 123", "0\nNothing changes.", "25\nZebra-zone", "1\nxyz XYZ"])

P("單字順序倒轉", 1, """
給定一行以空白分隔的英文單字，將單字的順序顛倒輸出（單字本身不變）。輸出時單字之間只留一個空白，行首行尾無空白。

【輸入格式】
一行文字，單字之間可能有多個空白，行首行尾也可能有空白。

【輸出格式】
單字順序顛倒後的一行。

【限制】
至少有一個單字；總長度不超過 300。""",
r'''
w = input().split()
print(" ".join(reversed(w)))
''', ["one two three", "  hello    brave   new world  ", "single", "a b a b c"])

P("變位詞判定", 1, """
兩個字串若在忽略大小寫與空白之後，所含的字母種類與各自出現次數完全相同，就稱為變位詞（例如 "Dormitory" 與 "dirty room"）。請判斷兩行輸入是否互為變位詞。

【輸入格式】
兩行，各為一個字串（僅含英文字母與空白）。

【輸出格式】
是輸出 YES，否則輸出 NO。

【限制】
每行長度 1 到 200，且各至少含一個字母。""",
r'''
a = input()
b = input()
f = lambda s: sorted(c.lower() for c in s if c.isalpha())
print("YES" if f(a) == f(b) else "NO")
''', ["Dormitory\ndirty room", "listen\nsilent ", "Hello\nWorld", "aab\nabb", "Astronomer\nMoon starer"])

P("補零二進位", 1, """
將非負整數 N 轉為二進位字串（不含前綴），若長度不足 W 位，在左側補 0 到恰好 W 位；若已達或超過 W 位則不補。

【輸入格式】
一行兩個整數 N 與 W，以空白分隔。

【輸出格式】
二進位字串。

【限制】
0 ≤ N ≤ 10^18；1 ≤ W ≤ 70。N=0 的二進位為 0。""",
r'''
n, w = map(int, input().split())
print(bin(n)[2:].zfill(w))
''', ["5 8", "255 4", "0 3", "1000000000000000000 10", "1 1"])

P("最大公因數與最小公倍數", 1, """
給定兩個正整數 A、B，輸出它們的最大公因數與最小公倍數。

【輸入格式】
一行兩個正整數 A 與 B。

【輸出格式】
一行兩個整數：最大公因數、最小公倍數，以一個空白分隔。

【限制】
1 ≤ A, B ≤ 10^9（最小公倍數可能超過 32 位元整數範圍）。""",
r'''
a, b = map(int, input().split())
x, y = a, b
while y:
    x, y = y, x % y
print(x, a // x * b)
''', ["12 18", "17 5", "1000000000 999999999", "36 36", "1 1000000000"])

P("質數判斷", 1, """
判斷一個正整數是否為質數（大於 1 且只有 1 與自身兩個正因數）。

【輸入格式】
一行一個整數 N。

【輸出格式】
是質數輸出 PRIME，否則輸出 NOT PRIME（1 也輸出 NOT PRIME）。

【限制】
1 ≤ N ≤ 10^9。逐一試除到 √N 即可在時限內完成。""",
r'''
n = int(input())
if n < 2:
    print("NOT PRIME")
else:
    i = 2
    ok = True
    while i * i <= n:
        if n % i == 0:
            ok = False
            break
        i += 1
    print("PRIME" if ok else "NOT PRIME")
''', ["97", "1", "1000000000", "999999937", "91", "2"])

P("當月天數查詢", 1, """
給定西元年份與月份，輸出該月共有幾天。閏年規則：能被 4 整除但不能被 100 整除，或能被 400 整除。

【輸入格式】
一行兩個整數 Y 與 M。

【輸出格式】
一個整數：該月天數。

【限制】
1 ≤ Y ≤ 9999；1 ≤ M ≤ 12。""",
r'''
y, m = map(int, input().split())
leap = (y % 4 == 0 and y % 100 != 0) or y % 400 == 0
d = [31, 29 if leap else 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
print(d[m - 1])
''', ["2024 2", "1900 2", "2000 2", "2023 11", "2023 12"])

P("秒數轉時分秒", 1, """
將總秒數 S 轉換為「HH:MM:SS」格式。分與秒固定兩位數（不足補 0）；小時不設上限，至少兩位數（不足補 0，超過兩位就照實際位數輸出）。

【輸入格式】
一行一個非負整數 S。

【輸出格式】
格式化後的時間字串。

【限制】
0 ≤ S ≤ 10^9。""",
r'''
s = int(input())
print("%02d:%02d:%02d" % (s // 3600, s // 60 % 60, s % 60))
''', ["3661", "59", "360000", "0", "1000000000"])

P("小數四捨五入至兩位", 1, """
將一個十進位小數四捨五入到小數點後第 2 位，規則為「五入」（half up，以絕對值判斷：第 3 位小數 ≥ 5 就進位，負數亦同，即遠離 0 的方向）。輸出一律保留恰好兩位小數；若結果為零，輸出 0.00（不帶負號）。請避免使用浮點數運算，以免不同語言結果不一。

【輸入格式】
一行一個十進位數，格式為可選的正負號、整數部分、可選的小數點與小數部分（例如 -3.14159、7、0.005）。

【輸出格式】
四捨五入後的結果，小數點後恰兩位。

【限制】
整數部分最多 15 位，小數部分最多 15 位。""",
r'''
from decimal import Decimal, ROUND_HALF_UP
x = Decimal(input().strip())
r = x.quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)
if r == 0:
    r = abs(r)
print(format(r, "f"))
''', ["3.14159", "2.675", "-1.005", "-0.004", "0.995", "123456789012345.999999999999999"])

P("數字和與反轉", 1, """
給定非負整數 N，輸出各位數字之和，以及將 N 的十進位數字順序反轉後所得的整數（反轉後的前導 0 省略，例如 1200 反轉得 21）。

【輸入格式】
一行一個非負整數 N（不含前導 0，N=0 時為 0）。

【輸出格式】
一行兩個整數：數字和、反轉後的數，以一個空白分隔。

【限制】
0 ≤ N ≤ 10^18。""",
r'''
n = input().strip()
print(sum(int(c) for c in n), int(n[::-1]))
''', ["12345", "1200", "0", "1000000000000000000", "909"])

P("單字首字母大寫", 1, """
將每個英文單字轉成「首字母大寫、其餘字母小寫」的格式。單字之間以空白分隔，輸出時單字間只留一個空白。

【輸入格式】
一行文字，由英文字母組成的單字以空白分隔（空白數量可能不只一個）。

【輸出格式】
轉換後的一行。

【限制】
至少一個單字，總長度不超過 300。""",
r'''
w = input().split()
print(" ".join(x[0].upper() + x[1:].lower() for x in w))
''', ["hello wORLD", "  tHE   quick  bROWN fox ", "a", "ALL CAPS HERE"])

P("最長單字", 1, """
找出一行文字中最長的單字（長度相同時取最先出現者），輸出該單字與它的長度。

【輸入格式】
一行以空白分隔的單字，每個單字只含英文字母。

【輸出格式】
一行：單字、長度，以一個空白分隔。

【限制】
至少一個單字，總長度不超過 300。""",
r'''
w = input().split()
best = w[0]
for x in w:
    if len(x) > len(best):
        best = x
print(best, len(best))
''', ["I love programming contests", "cat dog bird", "a", "abc xyz pqr ab"])

P("出現最多的字母", 1, """
給定一行小寫英文字母字串，找出出現次數最多的字母；若有多個字母並列最多，取字母序最小者。輸出該字母與其出現次數。

【輸入格式】
一行僅含小寫英文字母的字串。

【輸出格式】
一行：字母、次數，以一個空白分隔。

【限制】
1 ≤ 長度 ≤ 1000。""",
r'''
s = input().strip()
best = None
for ch in sorted(set(s)):
    if best is None or s.count(ch) > s.count(best):
        best = ch
print(best, s.count(best))
''', ["mississippi", "abcabc", "z", "banana", "zzyyxx"])

P("帳號格式檢查", 1, """
某系統的帳號規則如下（全部都符合才算合法）：
1. 長度 6 到 12 個字元；
2. 第一個字元必須是英文字母；
3. 只能包含英文字母（A-Z、a-z）與數字（0-9）；
4. 至少含一個數字；
5. 至少含一個大寫英文字母。
請逐一檢查每個帳號（不得使用正規表示式函式庫也可完成）。

【輸入格式】
第一行整數 N；接下來 N 行，每行一個不含空白的字串。

【輸出格式】
N 行，依序輸出 VALID 或 INVALID。

【限制】
1 ≤ N ≤ 50；每個字串長度 1 到 30，皆為可見 ASCII 字元。""",
r'''
n = int(input())
for _ in range(n):
    s = input().strip()
    up = lambda c: "A" <= c <= "Z"
    lo = lambda c: "a" <= c <= "z"
    dg = lambda c: "0" <= c <= "9"
    ok = 6 <= len(s) <= 12
    ok = ok and (up(s[0]) or lo(s[0]))
    ok = ok and all(up(c) or lo(c) or dg(c) for c in s)
    ok = ok and any(dg(c) for c in s)
    ok = ok and any(up(c) for c in s)
    print("VALID" if ok else "INVALID")
''', ["6\nAbc123\nabc123\n1Abcdef\nAbcdefgh\nAb_1234\nAbcdefghij123", "3\nShort1\nA12345678901\nA123456789012", "4\nZz9999\nAAAAAA\nabcdefg1\nXy1", "2\nQwerty7\nA1b2C3d4E5f6"])

P("千分位金額格式", 1, """
將整數 N 以千分位格式輸出：從個位數起每三位插入一個半形逗號；負數的負號置於最前面，正數不加正號。

【輸入格式】
一行一個整數 N。

【輸出格式】
格式化後的字串。

【限制】
-10^18 ≤ N ≤ 10^18。""",
r'''
n = int(input())
s = str(abs(n))
parts = []
while len(s) > 3:
    parts.append(s[-3:])
    s = s[:-3]
parts.append(s)
print(("-" if n < 0 else "") + ",".join(reversed(parts)))
''', ["1234567", "999", "-1000", "0", "-1000000000000000000", "100000"])

P("因數個數與總和", 1, """
給定正整數 N，輸出 N 的正因數個數，以及所有正因數的總和（包含 1 與 N 本身）。

【輸入格式】
一行一個正整數 N。

【輸出格式】
一行兩個整數：因數個數、因數總和，以一個空白分隔。

【限制】
1 ≤ N ≤ 10^6。""",
r'''
n = int(input())
cnt = 0
tot = 0
for d in range(1, n + 1):
    if n % d == 0:
        cnt += 1
        tot += d
print(cnt, tot)
''', ["12", "1", "97", "720720", "1000000"])

P("十六進位轉十進位", 1, """
將不帶前綴的十六進位數（數字 0-9，字母 A-F 或 a-f 皆可）轉換為十進位整數。

【輸入格式】
一行十六進位字串。

【輸出格式】
對應的十進位整數。

【限制】
長度 1 到 12，皆為合法十六進位字元。""",
r'''
s = input().strip()
v = 0
for c in s:
    v = v * 16 + "0123456789abcdef".index(c.lower())
print(v)
''', ["FF", "1a2B", "0", "ffffffffffff", "10"])

# ---------------------------------------------------------------- 難度 2 (021-040)
def _alt_rle_decode(inp):
    return "".join(c * int(n) for c, n in re.findall(r"([A-Za-z])([0-9]+)", inp.strip()))


def _fz_rle_decode(r):
    return "".join(r.choice("abcXYZ") + str(r.randint(1, 99)) for _ in range(r.randint(1, 8)))


P("連續字元還原", 2, """
上一類「連續字元壓縮」的反向操作：輸入的壓縮字串由「一個英文字母＋一個十進位正整數」重複組成，請還原成原字串。例如 a3b2 還原為 aaabb。

【輸入格式】
一行壓縮字串。每個區段為單一英文字母後接 1 到 99 的整數（可能是一位或兩位數，不含前導 0）。

【輸出格式】
還原後的字串。

【限制】
區段數 1 到 100；還原後長度不超過 10000。""",
r'''
s = input().strip()
i = 0
out = []
while i < len(s):
    ch = s[i]
    j = i + 1
    while j < len(s) and s[j].isdigit():
        j += 1
    out.append(ch * int(s[i + 1:j]))
    i = j
print("".join(out))
''', ["a3b2c1", "x12y1Z10", "q1", "a99", "A2a2B1b11"], alt=_alt_rle_decode, fuzz=_fz_rle_decode)


def _alt_vig(inp):
    lines = inp.split("\n")
    key = [ord(c.lower()) - 97 for c in lines[0].strip()]
    text = lines[1]
    letters = [c for c in text if c.isalpha()]
    shifted = iter(letters)
    out = []
    n = 0
    for c in text:
        if c.isalpha():
            base = 65 if c.isupper() else 97
            k = key[n % len(key)]
            n += 1
            out.append(chr((ord(c) - base + k) % 26 + base))
        else:
            out.append(c)
    return "".join(out)


def _fz_vig(r):
    key = "".join(r.choice("abcxyzABC") for _ in range(r.randint(1, 5)))
    text = "".join(r.choice("abcxyzXYZ ,.1") for _ in range(r.randint(1, 20)))
    return key + "\n" + text


P("維吉尼亞加密", 2, """
維吉尼亞加密使用一組關鍵字：明文中的第 1 個英文字母依關鍵字第 1 個字母位移，第 2 個英文字母依關鍵字第 2 個字母位移，依此類推，關鍵字用完後從頭循環。關鍵字字母 a/A 代表位移 0，b/B 代表 1，……，z/Z 代表 25（不分大小寫）。明文字母往後位移對應格數（超過字母表尾端則循環），大小寫維持不變。非英文字母的字元原樣保留，且不消耗關鍵字。

【輸入格式】
第一行關鍵字（只含英文字母）；第二行明文。

【輸出格式】
密文一行。

【限制】
關鍵字長 1 到 20；明文長度 1 到 300，為可見 ASCII 字元與空白。""",
r'''
key = input().strip()
text = input()
ks = [ord(c.lower()) - 97 for c in key]
n = 0
out = []
for ch in text:
    if ch.isascii() and ch.isalpha():
        base = 65 if ch.isupper() else 97
        out.append(chr((ord(ch) - base + ks[n % len(ks)]) % 26 + base))
        n += 1
    else:
        out.append(ch)
print("".join(out))
''', ["key\nHello, World!", "a\nunchanged", "Zz\nattack at dawn", "lemon\nATTACKATDAWN", "b\nxyz-XYZ 123"], alt=_alt_vig, fuzz=_fz_vig)


def _alt_base(inp):
    b1, b2, s = inp.split()
    b1, b2 = int(b1), int(b2)
    D = "0123456789ABCDEF GHIJKLMNOPQRSTUVWXYZ".replace(" ", "")
    digs = [D.index(c) for c in s]
    res = []
    while digs and any(digs):          # 對 b1 進位的數字陣列做長除法，除以 b2
        q, rem, started = [], 0, False
        for d in digs:
            cur = rem * b1 + d
            qd, rem = divmod(cur, b2)
            if qd or started:
                q.append(qd)
                started = True
        res.append(D[rem])
        digs = q
    return "".join(reversed(res)) or "0"


def _fz_base(r):
    b1, b2 = r.randint(2, 36), r.randint(2, 36)
    D = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ"[:b1]
    s = "".join(r.choice(D) for _ in range(r.randint(1, 25)))
    s = s.lstrip("0") or "0"
    return "%d %d %s" % (b1, b2, s)


P("任意進位轉換", 2, """
將以 B1 進位表示的非負整數轉換成 B2 進位表示。數字符號依序為 0-9、A-Z（A 代表 10，Z 代表 35），輸出一律使用大寫，且不得有前導 0（數值為 0 時輸出單一字元 0）。

【輸入格式】
一行三個以空白分隔的項目：B1、B2 與數字字串 S（S 只使用大寫字母與數字，且每個符號的值都小於 B1，不含前導 0，除非 S 就是 0）。

【輸出格式】
S 轉成 B2 進位後的字串。

【限制】
2 ≤ B1, B2 ≤ 36；S 長度 1 到 40。""",
r'''
b1, b2, s = input().split()
b1, b2 = int(b1), int(b2)
D = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ"
v = 0
for c in s:
    v = v * b1 + D.index(c)
if v == 0:
    print("0")
else:
    r = []
    while v:
        v, m = divmod(v, b2)
        r.append(D[m])
    print("".join(reversed(r)))
''', ["10 2 255", "2 16 1111111100000001", "16 10 FFFF", "36 10 ZZ", "10 36 123456789012345678901234567890", "7 7 0"], alt=_alt_base, fuzz=_fz_base)


def _alt_addday(inp):
    y, m, d, k = map(int, inp.split())
    # Hinnant days_from_civil / civil_from_days
    def dfc(y, m, d):
        y -= m <= 2
        era = y // 400
        yoe = y - era * 400
        doy = (153 * (m + (-3 if m > 2 else 9)) + 2) // 5 + d - 1
        doe = yoe * 365 + yoe // 4 - yoe // 100 + doy
        return era * 146097 + doe - 719468

    def cfd(z):
        z += 719468
        era = z // 146097
        doe = z - era * 146097
        yoe = (doe - doe // 1460 + doe // 36524 - doe // 146096) // 365
        yy = yoe + era * 400
        doy = doe - (365 * yoe + yoe // 4 - yoe // 100)
        mp = (5 * doy + 2) // 153
        dd = doy - (153 * mp + 2) // 5 + 1
        mm = mp + (3 if mp < 10 else -9)
        return yy + (mm <= 2), mm, dd
    return "%04d-%02d-%02d" % cfd(dfc(y, m, d) + k)


def _fz_addday(r):
    y = r.randint(1800, 2200)
    m = r.randint(1, 12)
    d = r.randint(1, 28)
    return "%d %d %d %d" % (y, m, d, r.randint(-200000, 200000))


P("日期加減天數", 2, """
給定一個合法的西元日期與整數 K，輸出該日期再過 K 天後的日期（K 為負數表示往前推）。輸出格式為 YYYY-MM-DD，年份補滿 4 位、月日補滿 2 位。使用格里曆（閏年規則：能被 4 整除但不能被 100 整除，或能被 400 整除）。

【輸入格式】
一行四個整數：Y M D K。

【輸出格式】
結果日期。

【限制】
輸入日期合法；|K| ≤ 3000000；結果年份保證落在 1 到 9999 之間。""",
r'''
from datetime import date, timedelta
y, m, d, k = map(int, input().split())
r = date(y, m, d) + timedelta(days=k)
print("%04d-%02d-%02d" % (r.year, r.month, r.day))
''', ["2024 2 28 2", "2023 12 31 1", "2000 3 1 -1", "1999 1 1 365", "2024 1 1 -100000", "1 1 1 3000000"], alt=_alt_addday, fuzz=_fz_addday)


def _alt_between(inp):
    a = list(map(int, inp.split()))
    def days(y, m, d):
        t = 0
        for yy in range(1, y):
            t += 366 if (yy % 4 == 0 and yy % 100 != 0) or yy % 400 == 0 else 365
        ml = [31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
        for mm in range(1, m):
            t += ml[mm - 1] + (1 if mm == 2 and ((y % 4 == 0 and y % 100 != 0) or y % 400 == 0) else 0)
        return t + d - 1   # 0001-01-01 為星期一
    n1, n2 = days(*a[:3]), days(*a[3:])
    W = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]
    return "%d %s %s" % (abs(n1 - n2), W[n1 % 7], W[n2 % 7])


def _fz_between(r):
    return "%d %d %d %d %d %d" % (r.randint(1, 3000), r.randint(1, 12), r.randint(1, 28), r.randint(1, 3000), r.randint(1, 12), r.randint(1, 28))


P("日期間隔與星期", 2, """
給定兩個合法日期，輸出兩日期相差的天數（取絕對值），以及這兩個日期各自是星期幾（依輸入順序），星期以英文三字母縮寫表示：Mon、Tue、Wed、Thu、Fri、Sat、Sun。使用格里曆；2000-01-01 是星期六。

【輸入格式】
一行六個整數：Y1 M1 D1 Y2 M2 D2。

【輸出格式】
一行：天數差、第一個日期的星期、第二個日期的星期，以空白分隔。

【限制】
年份在 1 到 9999 之間，兩個日期皆合法。""",
r'''
from datetime import date
a = list(map(int, input().split()))
d1, d2 = date(*a[:3]), date(*a[3:])
W = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]
print(abs((d2 - d1).days), W[d1.weekday()], W[d2.weekday()])
''', ["2000 1 1 2000 12 31", "2024 2 29 2023 2 28", "1970 1 1 1970 1 1", "1 1 1 9999 12 31", "2023 12 25 2024 1 1"], alt=_alt_between, fuzz=_fz_between)


def _alt_dur(inp):
    a, b = [sum(int(x) * m for x, m in zip(l.strip().split(":"), (3600, 60, 1))) for l in inp.strip().split("\n")]
    t = a
    n = 0
    while True:
        t = (t + 1) % 86400
        n += 1
        if t == b:
            break
    return "%02d:%02d:%02d" % (n // 3600, n // 60 % 60, n % 60)


def _fz_dur(r):
    return "\n".join("%02d:%02d:%02d" % (r.randint(0, 23), r.randint(0, 59), r.randint(0, 59)) for _ in range(2))


P("跨日工時計算", 2, """
輸入上班與下班的時間（24 小時制，格式 HH:MM:SS）。若下班時間的時刻「不晚於」上班時間（相同或較小），視為下班發生在隔天；因此相同時刻代表剛好工作 24 小時。輸出工作時間，格式 HH:MM:SS（每段兩位數）。

【輸入格式】
兩行，第一行上班時間，第二行下班時間。

【輸出格式】
一行工作時間。

【限制】
時間皆合法（00:00:00 到 23:59:59）。""",
r'''
def sec(t):
    h, m, s = map(int, t.strip().split(":"))
    return h * 3600 + m * 60 + s
a = sec(input())
b = sec(input())
d = (b - a) % 86400
if d == 0:
    d = 86400
print("%02d:%02d:%02d" % (d // 3600, d // 60 % 60, d % 60))
''', ["09:00:00\n17:30:15", "22:00:00\n06:00:00", "08:15:00\n08:15:00", "23:59:59\n00:00:00", "00:00:00\n23:59:59"], alt=_alt_dur, fuzz=_fz_dur)


def _alt_bigadd(inp):
    a, b = inp.split()
    a, b = a[::-1], b[::-1]
    n = max(len(a), len(b))
    c, out = 0, []
    for i in range(n):
        x = (ord(a[i]) - 48 if i < len(a) else 0) + (ord(b[i]) - 48 if i < len(b) else 0) + c
        out.append(chr(x % 10 + 48))
        c = x // 10
    if c:
        out.append(str(c))
    return "".join(reversed(out))


def _rand_big(r, maxlen):
    n = r.randint(1, maxlen)
    s = str(r.randint(1, 9)) + "".join(r.choice("0123456789") for _ in range(n - 1))
    return s if r.random() > 0.05 else "0"


P("超大整數加法", 2, """
計算兩個非負整數的和。整數可能長達 300 位，超過一般 64 位元整數範圍。

【輸入格式】
兩行，各為一個非負十進位整數（無前導 0，數值為 0 時寫成 0）。

【輸出格式】
兩數之和（無前導 0）。

【限制】
每個整數的位數 1 到 300。""",
r'''
a = input().strip()
b = input().strip()
print(int(a) + int(b))
''', ["123456789012345678901234567890\n987654321098765432109876543210", "0\n0", "99999999999999999999999999999999999999999999999999\n1",
      "1" + "0" * 299 + "\n" + "9" * 300, "5\n5"],
  alt=lambda s: _alt_bigadd(s.replace("\n", " ")), fuzz=lambda r: _rand_big(r, 60) + "\n" + _rand_big(r, 60))


def _alt_bigmul(inp):
    a, b = inp.split()
    x = [int(c) for c in reversed(a)]
    y = [int(c) for c in reversed(b)]
    z = [0] * (len(x) + len(y))
    for i, p in enumerate(x):
        for j, q in enumerate(y):
            z[i + j] += p * q
    c = 0
    for i in range(len(z)):
        z[i] += c
        c, z[i] = divmod(z[i], 10)
    while len(z) > 1 and z[-1] == 0:
        z.pop()
    return "".join(map(str, reversed(z)))


P("超大整數乘法", 2, """
計算兩個非負整數的乘積。整數可能長達 100 位。

【輸入格式】
兩行，各為一個非負十進位整數（無前導 0，數值為 0 時寫成 0）。

【輸出格式】
乘積（無前導 0）。

【限制】
每個整數的位數 1 到 100。""",
r'''
a = int(input())
b = int(input())
print(a * b)
''', ["12345678901234567890\n98765432109876543210", "0\n123456789", "99999999999999999999\n99999999999999999999", "1" + "0" * 99 + "\n" + "9" * 100, "7\n8"],
  alt=lambda s: _alt_bigmul(s.replace("\n", " ")), fuzz=lambda r: _rand_big(r, 30) + "\n" + _rand_big(r, 30))


def _alt_fact(inp):
    n = int(inp)
    d = [1]
    for k in range(2, n + 1):
        c = 0
        for i in range(len(d)):
            x = d[i] * k + c
            d[i] = x % 10
            c = x // 10
        while c:
            d.append(c % 10)
            c //= 10
    return "".join(map(str, reversed(d)))


P("階乘位數展開", 2, """
給定 N，輸出 N!（N 的階乘，0! = 1）的完整十進位數值，以及該數值的數字總和。

【輸入格式】
一行一個整數 N。

【輸出格式】
兩行：第一行 N! 的完整數值；第二行為其各位數字之和。

【限制】
0 ≤ N ≤ 300。""",
r'''
n = int(input())
f = 1
for i in range(2, n + 1):
    f *= i
print(f)
print(sum(int(c) for c in str(f)))
''', ["5", "0", "20", "100", "300"],
  alt=lambda s: _alt_fact(s) + "\n" + str(sum(map(int, _alt_fact(s)))), fuzz=lambda r: str(r.randint(0, 120)))


def _alt_pf(inp):
    n = int(inp)
    if n == 1:
        return "1"
    parts = []
    def cand():
        yield 2
        yield 3
        k = 1
        while True:
            yield 6 * k - 1
            yield 6 * k + 1
            k += 1
    for p in cand():
        if p * p > n:
            break
        e = 0
        while n % p == 0:
            n //= p
            e += 1
        if e:
            parts.append(str(p) + ("^%d" % e if e > 1 else ""))
    if n > 1:
        parts.append(str(n))
    return " * ".join(parts)


P("質因數分解", 2, """
將整數 N 分解為質因數乘積，由小到大輸出，格式為「質數^指數」，以 " * " 連接；指數為 1 時省略「^1」。N = 1 時輸出 1。例如 360 輸出 2^3 * 3^2 * 5。

【輸入格式】
一行一個正整數 N。

【輸出格式】
分解式，單行。

【限制】
1 ≤ N ≤ 10^12。""",
r'''
n = int(input())
if n == 1:
    print(1)
else:
    parts = []
    p = 2
    while p * p <= n:
        if n % p == 0:
            e = 0
            while n % p == 0:
                n //= p
                e += 1
            parts.append(str(p) if e == 1 else "%d^%d" % (p, e))
        p += 1
    if n > 1:
        parts.append(str(n))
    print(" * ".join(parts))
''', ["360", "1", "97", "1000000000000", "999999999989", "600851475143"], alt=_alt_pf, fuzz=lambda r: str(r.randint(1, 10**9)))


def _alt_primes(inp):
    a, b = map(int, inp.split())
    ps = [n for n in range(max(a, 2), b + 1) if all(n % d for d in range(2, int(n ** 0.5) + 1))]
    return "%d %d" % (len(ps), sum(ps))


def _fz_primes(r):
    a = r.randint(1, 3000)
    return "%d %d" % (a, r.randint(a, 3000))


P("區間質數統計", 2, """
給定區間 [A, B]（含兩端），輸出區間內質數的個數與這些質數的總和。若區間內沒有質數，輸出 0 0。

【輸入格式】
一行兩個整數 A、B。

【輸出格式】
一行：質數個數、質數總和，以一個空白分隔。

【限制】
1 ≤ A ≤ B ≤ 1000000。""",
r'''
a, b = map(int, input().split())
sieve = bytearray([1]) * (b + 1)
sieve[0] = 0
if b >= 1:
    sieve[1] = 0
for i in range(2, int(b ** 0.5) + 1):
    if sieve[i]:
        sieve[i * i::i] = bytearray(len(range(i * i, b + 1, i)))
cnt = tot = 0
for n in range(a, b + 1):
    if sieve[n]:
        cnt += 1
        tot += n
print(cnt, tot)
''', ["1 10", "14 16", "1 1000000", "999900 1000000", "2 2"], alt=_alt_primes, fuzz=_fz_primes)


def _alt_lps(inp):
    s = inp.strip()
    best = ""
    n = len(s)
    for i in range(n):
        for j in range(i + 1, n + 1):
            t = s[i:j]
            if t == t[::-1] and len(t) > len(best):
                best = t
    return best


P("最長迴文子字串", 2, """
給定字串 S，找出 S 中最長的迴文子字串（連續片段，正讀反讀相同，區分大小寫）。若有多個長度相同者，輸出起始位置最前面的那一個。

【輸入格式】
一行字串 S（不含空白）。

【輸出格式】
最長的迴文子字串。

【限制】
1 ≤ |S| ≤ 1000，S 由英文字母與數字組成。""",
r'''
s = input().strip()
n = len(s)
best_l, best_r = 0, 0
for c in range(n):
    for l, r in ((c, c), (c, c + 1)):
        while l >= 0 and r < n and s[l] == s[r]:
            l -= 1
            r += 1
        if r - l - 1 > best_r - best_l:
            best_l, best_r = l + 1, r
print(s[best_l:best_r])
''', ["babad", "forgeeksskeegfor", "abcd", "Aa", "xyzzyabcba12321", "a" * 10 + "b" + "a" * 10 + "c"],
  alt=_alt_lps, fuzz=lambda r: "".join(r.choice("abA1") for _ in range(r.randint(1, 18))))


def _alt_groups(inp):
    ls = inp.split("\n")
    n = int(ls[0])
    ws = ls[1:1 + n]
    used = [False] * n
    groups = []
    for i in range(n):
        if used[i]:
            continue
        g = []
        for j in range(i, n):
            if not used[j] and sorted(ws[j]) == sorted(ws[i]):
                used[j] = True
                g.append(ws[j])
        groups.append(sorted(g))
    groups.sort(key=lambda g: g[0])
    return "\n".join(" ".join(g) for g in groups)


def _fz_groups(r):
    n = r.randint(1, 10)
    return str(n) + "\n" + "\n".join("".join(r.choice("abc") for _ in range(r.randint(1, 3))) for _ in range(n))


P("變位詞分組", 2, """
將一組小寫單字依「是否互為變位詞」分組（字母種類與次數完全相同者為同一組，重複出現的單字各自保留）。輸出時：每組一行，組內單字依字典序遞增排列、以空白分隔；各行依該組「字典序最小的單字」遞增排列（不同組的最小單字必不相同）。

【輸入格式】
第一行整數 N；接下來 N 行，各一個單字。

【輸出格式】
分組結果，每組一行。

【限制】
1 ≤ N ≤ 100；每個單字為 1 到 20 個小寫英文字母。""",
r'''
n = int(input())
groups = {}
for _ in range(n):
    w = input().strip()
    groups.setdefault("".join(sorted(w)), []).append(w)
rows = [sorted(g) for g in groups.values()]
rows.sort(key=lambda g: g[0])
for g in rows:
    print(" ".join(g))
''', ["6\neat\ntea\ntan\nate\nnat\nbat", "3\nabc\ncba\nabc", "1\nz", "7\nlisten\nsilent\nenlist\ngoogle\ngoogle\nelgoog\ncat", "4\nab\nba\naab\nbaa"], alt=_alt_groups, fuzz=_fz_groups)


def _alt_brackets(inp):
    out = []
    for s in inp.split("\n")[1:]:
        s = "".join(c for c in s.strip() if c in "()[]{}")
        while True:
            t = s.replace("()", "").replace("[]", "").replace("{}", "")
            if t == s:
                break
            s = t
        out.append("YES" if s == "" else "NO")
    return "\n".join(out)


def _fz_brackets(r):
    n = r.randint(1, 5)
    return str(n) + "\n" + "\n".join("".join(r.choice("([{)]}ab") for _ in range(r.randint(1, 10))) for _ in range(n))


P("括號配對檢查", 2, """
檢查字串中的三種括號 ()、[]、{} 是否正確配對：每個左括號都要由同種右括號、以正確的巢狀順序關閉。字串中的其他字元一律忽略。沒有任何括號的字串（或空括號序列）視為配對成功。

【輸入格式】
第一行整數 N；接下來 N 行，每行一個不含空白的字串。

【輸出格式】
N 行，配對成功輸出 YES，否則輸出 NO。

【限制】
1 ≤ N ≤ 30；每個字串長度 1 到 200。""",
r'''
n = int(input())
pair = {")": "(", "]": "[", "}": "{"}
for _ in range(n):
    s = input().strip()
    st = []
    ok = True
    for c in s:
        if c in "([{":
            st.append(c)
        elif c in pair:
            if not st or st.pop() != pair[c]:
                ok = False
                break
    print("YES" if ok and not st else "NO")
''', ["5\n(a[b]{c})\n([)]\n((\nabc\n{[()()]}", "3\n)(\n[]{}()\n{[}]", "2\n(((())))\n(()", "4\nx\n}\n[](){}\n(a)(b)]"], alt=_alt_brackets, fuzz=_fz_brackets)


def _alt_numfmt(inp):
    ls = inp.split("\n")[1:]
    return "\n".join("VALID" if re.fullmatch(r"[+-]?[0-9]+(\.[0-9]+)?", s.strip()) else "INVALID" for s in ls)


def _fz_numfmt(r):
    n = r.randint(1, 6)
    return str(n) + "\n" + "\n".join("".join(r.choice("+-.0123a") for _ in range(r.randint(1, 6))) for _ in range(n))


P("數字格式驗證", 2, """
判斷字串是否為合法的十進位數字表示法（不得使用正規表示式也能完成）。合法格式：
1. 開頭可有一個 + 或 -；
2. 接著至少一位數字（可有前導 0）；
3. 之後可以有一個小數點，若有小數點則其後必須至少有一位數字；
4. 其餘字元都不允許（包含空白、字母、多餘的符號、指數表示法）。
例如 -12.50、+007 合法；.5、5.、1e3、--1 不合法。

【輸入格式】
第一行整數 N；接下來 N 行，每行一個不含空白的字串。

【輸出格式】
N 行，合法輸出 VALID，否則輸出 INVALID。

【限制】
1 ≤ N ≤ 30；每個字串長度 1 到 30，皆為可見 ASCII 字元。""",
r'''
n = int(input())
for _ in range(n):
    s = input().strip()
    i = 0
    if i < len(s) and s[i] in "+-":
        i += 1
    j = i
    while j < len(s) and "0" <= s[j] <= "9":
        j += 1
    ok = j > i
    if ok and j < len(s):
        if s[j] == ".":
            k = j + 1
            while k < len(s) and "0" <= s[k] <= "9":
                k += 1
            ok = k > j + 1 and k == len(s)
        else:
            ok = False
    print("VALID" if ok else "INVALID")
''', ["8\n-12.50\n+007\n.5\n5.\n1e3\n--1\n42\n3.14.15", "4\n+\n-0\n0.0\n1,5", "5\n0\n-.5\n+3.\n12a\n007.700", "3\n9.99\n+-1\n1.0.0"], alt=_alt_numfmt, fuzz=_fz_numfmt)


def _alt_dec2frac(inp):
    from fractions import Fraction
    f = Fraction(inp.strip())
    return "%d/%d" % (f.numerator, f.denominator)


def _fz_dec2frac(r):
    s = r.choice(["", "-", "+"]) + str(r.randint(0, 999))
    if r.random() < 0.8:
        s += "." + "".join(r.choice("0123456789") for _ in range(r.randint(1, 8)))
    return s


P("小數化最簡分數", 2, """
將有限小數轉換為最簡分數 p/q（q > 0，p 與 q 互質，負號放在分子）。整數也要輸出成分數，如 5 輸出 5/1；零輸出 0/1。

【輸入格式】
一行一個十進位數：可選的 + 或 -，整數部分（至少一位數字），可選的小數點與至少一位的小數部分（小數部分可能以 0 結尾，如 2.50）。

【輸出格式】
最簡分數，格式 p/q。

【限制】
整數部分最多 12 位，小數部分最多 12 位。""",
r'''
from math import gcd
s = input().strip()
neg = s.startswith("-")
s = s.lstrip("+-")
if "." in s:
    a, b = s.split(".")
else:
    a, b = s, ""
p = int(a + b)
q = 10 ** len(b)
g = gcd(p, q)
p //= g
q //= g
if neg and p:
    p = -p
print("%d/%d" % (p, q))
''', ["0.375", "-2.50", "7", "-0.000", "+12.125", "0.000000000001"], alt=_alt_dec2frac, fuzz=_fz_dec2frac)


def _alt_sumfrac(inp):
    from fractions import Fraction
    ls = inp.split("\n")
    t = sum(Fraction(int(x.split("/")[0]), int(x.split("/")[1])) for x in ls[1:1 + int(ls[0])])
    return str(t.numerator) if t.denominator == 1 else "%d/%d" % (t.numerator, t.denominator)


def _fz_sumfrac(r):
    n = r.randint(1, 6)
    return str(n) + "\n" + "\n".join("%d/%d" % (r.randint(-50, 50), r.randint(1, 30)) for _ in range(n))


P("分數連加", 2, """
計算 N 個分數的總和並化為最簡分數。結果的分母若為 1，只輸出分子整數；否則輸出 p/q，其中 q > 0、p 與 q 互質，負號放在分子；結果為 0 時輸出 0。

【輸入格式】
第一行整數 N；接下來 N 行，每行一個分數，格式 a/b（a 為整數，可為負；b 為正整數）。

【輸出格式】
總和。

【限制】
1 ≤ N ≤ 50；|a| ≤ 10^6，1 ≤ b ≤ 10^6。（中間結果請用能容納大整數的型別，或每次相加後立即約分並使用 64 位元以上整數。）""",
r'''
from math import gcd
n = int(input())
p, q = 0, 1
for _ in range(n):
    a, b = input().strip().split("/")
    a, b = int(a), int(b)
    p, q = p * b + a * q, q * b
    g = gcd(abs(p), q)
    p //= g
    q //= g
print(p if q == 1 else "%d/%d" % (p, q))
''', ["3\n1/2\n1/3\n1/6", "2\n-1/4\n1/4", "4\n1/2\n1/3\n1/4\n1/5", "1\n-7/21", "3\n999999/1000000\n1/1000000\n-3/7"], alt=_alt_sumfrac, fuzz=_fz_sumfrac)


def _alt_invoice(inp):
    from decimal import Decimal, ROUND_HALF_UP
    ls = inp.split("\n")
    r = int(ls[0])
    n = int(ls[1])
    sub = sum(Decimal(l.split()[0]) * int(l.split()[1]) for l in ls[2:2 + n])
    tax = (sub * r / 100).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)
    return "Subtotal: %s\nTax: %s\nTotal: %s" % (sub.quantize(Decimal("0.01")), tax, (sub + tax).quantize(Decimal("0.01")))


def _fz_invoice(r):
    n = r.randint(1, 5)
    ls = [str(r.randint(0, 30)), str(n)]
    for _ in range(n):
        p = r.choice(["%d", "%d.%d", "%d.%02d"])
        ls.append((p % (r.randint(0, 500), r.randint(0, 9)) if p == "%d.%d" else (p % (r.randint(0, 500), r.randint(0, 99)) if p == "%d.%02d" else p % r.randint(0, 500))) + " " + str(r.randint(1, 20)))
    return "\n".join(ls)


P("含稅帳單計算", 2, """
計算購物帳單。每個品項有單價（美元，最多兩位小數）與數量。小計為所有「單價×數量」之和；稅額 = 小計 × 稅率% ，結果「四捨五入到分」（half up：不足一分的部分若 ≥ 0.5 分則進位）；總額 = 小計 + 稅額。所有金額輸出皆保留恰好兩位小數。建議以「分」為單位的整數運算，避免浮點誤差。

【輸入格式】
第一行整數 R（稅率百分比）；第二行整數 N（品項數）；接下來 N 行，每行「單價 數量」。單價為不含符號的十進位數，如 19.99、5、0.5。

【輸出格式】
三行：
Subtotal: 小計
Tax: 稅額
Total: 總額

【限制】
0 ≤ R ≤ 100；1 ≤ N ≤ 50；單價 0 到 10000 且最多兩位小數；1 ≤ 數量 ≤ 1000。""",
r'''
r = int(input())
n = int(input())
cents = 0
for _ in range(n):
    price, qty = input().split()
    if "." in price:
        a, b = price.split(".")
    else:
        a, b = price, ""
    c = int(a) * 100 + int((b + "00")[:2])
    cents += c * int(qty)
tax = (cents * r * 2 + 100) // 200
def f(c):
    return "%d.%02d" % (c // 100, c % 100)
print("Subtotal: " + f(cents))
print("Tax: " + f(tax))
print("Total: " + f(cents + tax))
''', ["8\n3\n19.99 2\n5 1\n0.5 3", "5\n1\n0.10 1", "0\n2\n100 1\n0.01 1", "13\n4\n9.99 3\n24.50 2\n0.35 10\n1200 1", "7\n1\n0.07 1"], alt=_alt_invoice, fuzz=_fz_invoice)


def _alt_wrap(inp):
    ls = inp.split("\n")
    w = int(ls[0])
    words = ls[1].split()
    lines = []
    i = 0
    while i < len(words):
        j = i + 1
        total = len(words[i])
        while j < len(words) and total + 1 + len(words[j]) <= w:
            total += 1 + len(words[j])
            j += 1
        lines.append(" ".join(words[i:j]))
        i = j
    return "\n".join(lines)


def _fz_wrap(r):
    return str(r.randint(1, 15)) + "\n" + " ".join("x" * r.randint(1, 8) for _ in range(r.randint(1, 12)))


P("自動換行排版", 2, """
將一段文字依指定寬度 W 自動換行。採貪婪法：依序放入單字，若放入目前這一行後長度（單字間以一個空白相隔）會超過 W，就另起新行。單字不可切開；長度本身超過 W 的單字獨佔一行。每行行尾不留空白。

【輸入格式】
第一行整數 W；第二行為文字，單字以空白分隔（空白數量不定）。

【輸出格式】
排版後的各行。

【限制】
1 ≤ W ≤ 80；單字數 1 到 200；每個單字長 1 到 30，不含空白。""",
r'''
w = int(input())
words = input().split()
lines = []
cur = ""
for x in words:
    if cur == "":
        cur = x
    elif len(cur) + 1 + len(x) <= w:
        cur += " " + x
    else:
        lines.append(cur)
        cur = x
lines.append(cur)
print("\n".join(lines))
''', ["20\nThe quick brown fox jumps over the lazy dog", "5\na bb ccc dddd eeeee ffffff g", "10\nsingle", "7\nab  cd ef gh ij kl", "30\nWrapping text neatly is an old and humble art"], alt=_alt_wrap, fuzz=_fz_wrap)


def _alt_datefmt(inp):
    import datetime
    out = []
    for s in inp.split("\n")[1:]:
        s = s.strip()
        if re.fullmatch(r"[0-9]{2}/[0-9]{2}/[0-9]{4}", s):
            try:
                d = datetime.date(int(s[6:]), int(s[3:5]), int(s[:2]))
                out.append(d.isoformat())
                continue
            except ValueError:
                pass
        out.append("INVALID")
    return "\n".join(out)


def _fz_datefmt(r):
    n = r.randint(1, 6)
    ls = []
    for _ in range(n):
        if r.random() < 0.2:
            ls.append("".join(r.choice("0123/-a") for _ in range(r.randint(1, 10))))
        else:
            ls.append("%02d/%02d/%04d" % (r.randint(0, 33), r.randint(0, 13), r.randint(0, 2100)))
    return str(n) + "\n" + "\n".join(ls)


P("日期格式轉換與驗證", 2, """
將「DD/MM/YYYY」格式的日期轉為「YYYY-MM-DD」。必須同時滿足：字串剛好是 2 位數字、斜線、2 位數字、斜線、4 位數字；年份 0001 到 9999；月份與日期在該月（含閏年二月）的合法範圍內。任一不符就輸出 INVALID。閏年規則：能被 4 整除但不能被 100 整除，或能被 400 整除。

【輸入格式】
第一行整數 N；接下來 N 行，每行一個不含空白的字串。

【輸出格式】
N 行，轉換後的日期或 INVALID。

【限制】
1 ≤ N ≤ 30；每個字串長度 1 到 20，皆為可見 ASCII 字元。""",
r'''
n = int(input())
for _ in range(n):
    s = input().strip()
    ok = len(s) == 10 and s[2] == "/" and s[5] == "/"
    ok = ok and (s[:2] + s[3:5] + s[6:]).isdigit() and (s[:2] + s[3:5] + s[6:]).isascii()
    if ok:
        d, m, y = int(s[:2]), int(s[3:5]), int(s[6:])
        leap = (y % 4 == 0 and y % 100 != 0) or y % 400 == 0
        ml = [31, 29 if leap else 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31]
        ok = 1 <= y <= 9999 and 1 <= m <= 12 and 1 <= d <= ml[m - 1]
    print("%04d-%02d-%02d" % (y, m, d) if ok else "INVALID")
''', ["6\n29/02/2024\n29/02/2023\n31/04/2020\n05/11/0999\n1/1/2020\n15/13/2000", "4\n31/12/9999\n01/01/0000\n29/02/1900\n29/02/2000", "3\n28/02/2100\n29/02/2400\n00/01/2020", "3\n12/12/2012\nab/cd/efgh\n12-12-2012"], alt=_alt_datefmt, fuzz=_fz_datefmt)

# ---------------------------------------------------------------- 難度 3 (041-050)
def _alt_bigdiv(inp):
    a, b = inp.split()
    b = int(b)
    q, rem = [], 0
    for d in a:
        rem = rem * 10 + int(d)
        c = 0
        while rem >= b:        # 只用減法：每位商數最多 9
            rem -= b
            c += 1
        q.append(str(c))
    return ("".join(q).lstrip("0") or "0") + "\n" + str(rem)


def _fz_bigdiv(r):
    return _rand_big(r, 40) + "\n" + (_rand_big(r, 20).lstrip("0") or "1")


P("超大整數除法", 3, """
給定非負整數 A 與正整數 B（皆可能長達 100 位），輸出整數除法的商與餘數（A = 商 × B + 餘數，0 ≤ 餘數 < B）。

【輸入格式】
兩行：第一行 A，第二行 B（皆為十進位整數，無前導 0，A 可為 0，B 至少為 1）。

【輸出格式】
兩行：第一行商，第二行餘數。

【限制】
A、B 的位數皆為 1 到 100。""",
r'''
a = int(input())
b = int(input())
q, r = divmod(a, b)
print(q)
print(r)
''', ["1000000000000000000000000000000\n7", "123456789\n123456789", "5\n99999999999999999999", "0\n13",
      "9" * 100 + "\n" + "1" + "0" * 49 + "7"], alt=lambda s: _alt_bigdiv(s.replace("\n", " ")), fuzz=_fz_bigdiv)


def _alt_powdig(inp):
    a, b = map(int, inp.split())
    d = [1]
    for _ in range(b):
        c = 0
        for i in range(len(d)):
            x = d[i] * a + c
            d[i] = x % 10
            c = x // 10
        while c:
            d.append(c % 10)
            c //= 10
    while len(d) > 1 and d[-1] == 0:
        d.pop()
    s = "".join(map(str, reversed(d)))
    return "%d %d %s" % (len(s), sum(d), s[-6:].rjust(6, "0"))


P("次方的位數與尾數", 3, """
計算 A 的 B 次方（A^B，約定 A^0 = 1）的完整十進位值，輸出：它的位數、各位數字之和，以及最後 6 位數字（不足 6 位時左側補 0 到恰好 6 位）。

【輸入格式】
一行兩個整數 A 與 B。

【輸出格式】
一行三個項目，以一個空白分隔：位數、數字和、末六位字串。

【限制】
1 ≤ A ≤ 999；0 ≤ B ≤ 500。""",
r'''
a, b = map(int, input().split())
x = a ** b
s = str(x)
print(len(s), sum(int(c) for c in s), s[-6:].rjust(6, "0"))
''', ["2 10", "7 0", "999 500", "10 6", "3 100", "1 500"], alt=_alt_powdig, fuzz=lambda r: "%d %d" % (r.randint(1, 999), r.randint(0, 60)))


def _alt_modinv(inp):
    ls = inp.split("\n")
    out = []
    for l in ls[1:1 + int(ls[0])]:
        a, m = map(int, l.split())
        try:
            out.append(str(pow(a, -1, m)))
        except ValueError:
            out.append("NONE")
    return "\n".join(out)


P("模反元素", 3, """
對每筆詢問 (A, M)，求最小的非負整數 X 使得 (A × X) mod M = 1；若不存在輸出 NONE。（M ≥ 2；當 A 與 M 不互質時不存在。）數值可能很大，請小心中間乘法溢位，可使用擴展歐幾里得演算法。

【輸入格式】
第一行整數 T；接下來 T 行，每行兩個整數 A 與 M。

【輸出格式】
T 行，各為 X 或 NONE。

【限制】
1 ≤ T ≤ 20；1 ≤ A ≤ 10^18；2 ≤ M ≤ 10^18。""",
r'''
def egcd(a, b):
    if b == 0:
        return a, 1, 0
    g, x, y = egcd(b, a % b)
    return g, y, x - (a // b) * y

t = int(input())
for _ in range(t):
    a, m = map(int, input().split())
    g, x, _y = egcd(a % m, m)
    print(x % m if g == 1 else "NONE")
''', ["4\n3 7\n2 4\n10 17\n1 2", "3\n1000000007 998244353\n999999999999999989 1000000000000000000\n6 9", "2\n5 1000000000000000000\n123456789 1000000007", "2\n17 3120\n600 1000"],
  alt=_alt_modinv, fuzz=lambda r: "3\n" + "\n".join("%d %d" % (r.randint(1, 10**r.randint(1, 18)), r.randint(2, 10**r.randint(1, 18))) for _ in range(3)))


def _alt_crt(inp):
    ls = inp.split("\n")
    eqs = [tuple(map(int, l.split())) for l in ls[1:1 + int(ls[0])]]
    from math import lcm
    L = 1
    for _, m in eqs:
        L = lcm(L, m)
    if L <= 10 ** 6:
        for x in range(L):
            if all(x % m == r for r, m in eqs):
                return str(x)
        return "NONE"
    x, step = 0, 1                      # 大範圍：逐條合併，以窮舉 k 取代擴展歐幾里得
    for r, m in eqs:
        for k in range(m):
            if (x + k * step) % m == r:
                x += k * step
                step = lcm(step, m)
                break
        else:
            return "NONE"
    return str(x)


def _fz_crt(r):
    n = r.randint(1, 4)
    eqs = []
    for _ in range(n):
        m = r.randint(1, 12)
        eqs.append("%d %d" % (r.randint(0, m - 1), m))
    return str(n) + "\n" + "\n".join(eqs)


P("同餘方程組", 3, """
給定 N 條同餘式 X ≡ R_i (mod M_i)，求最小的非負整數 X 同時滿足全部條件；若無解輸出 NONE。注意各 M_i 不一定兩兩互質。

【輸入格式】
第一行整數 N；接下來 N 行，每行兩個整數 R_i 與 M_i（0 ≤ R_i < M_i）。

【輸出格式】
最小非負解 X，或 NONE。

【限制】
1 ≤ N ≤ 6；1 ≤ M_i ≤ 1000，因此所有 M_i 的最小公倍數可達 10^18 以上量級，答案需要大整數運算，不可逐一嘗試。""",
r'''
from math import gcd
def egcd(a, b):
    if b == 0:
        return a, 1, 0
    g, x, y = egcd(b, a % b)
    return g, y, x - (a // b) * y

n = int(input())
r0, m0 = 0, 1
ok = True
for _ in range(n):
    r, m = map(int, input().split())
    g, p, _q = egcd(m0, m)
    if (r - r0) % g != 0:
        ok = False
        break
    l = m0 // g * m
    t = ((r - r0) // g * p) % (m // g)
    r0 = (r0 + m0 * t) % l
    m0 = l
print(r0 if ok else "NONE")
''', ["3\n2 3\n3 5\n2 7", "2\n1 4\n2 6", "2\n1 6\n4 9", "3\n0 1\n5 8\n7 15", "6\n1 997\n2 991\n3 983\n4 977\n5 971\n6 967", "2\n3 10\n3 15"],
  alt=_alt_crt, fuzz=_fz_crt)


def _alt_basefrac(inp):
    p, q, b = map(int, inp.split())
    D = "0123456789ABCDEF"
    ip, rem = divmod(p, q)
    s = ""
    if ip == 0:
        s = "0"
    else:
        while ip:
            ip, d = divmod(ip, b)
            s = D[d] + s
    rems, digs = [rem], []
    while rems[-1] != 0:
        d, nr = divmod(rems[-1] * b, q)
        digs.append(D[d])
        if nr in rems:
            k = rems.index(nr)
            return s + "." + "".join(digs[:k]) + "(" + "".join(digs[k:]) + ")"
        rems.append(nr)
    return s + ("." + "".join(digs) if digs else "")


P("分數的小數展開（含循環節）", 3, """
將分數 P/Q 轉為 B 進位的小數表示。整數部分以一般 B 進位整數表示（0 時寫成 0；數字符號 0-9、A-F 大寫）。若小數部分為 0，只輸出整數部分（不輸出小數點）；若小數部分有限位，輸出「整數部分.小數位」；若為無限循環小數，將循環節以括號標示，括號前是不循環的部分，例如十進位 1/6 為 0.1(6)、1/3 為 0.(3)。循環節必須取最短者，且括號內從「第一個進入循環的位置」開始（不循環部分與循環節都取最短，例如 1/6 寫成 0.1(6)，而非 0.1(66)）。

【輸入格式】
一行三個整數：P、Q、B。

【輸出格式】
展開結果。

【限制】
0 ≤ P ≤ 10^9；1 ≤ Q ≤ 2000；2 ≤ B ≤ 16。""",
r'''
p, q, b = map(int, input().split())
D = "0123456789ABCDEF"
ip, rem = divmod(p, q)
s = ""
if ip == 0:
    s = "0"
while ip:
    ip, d = divmod(ip, b)
    s = D[d] + s
digs = []
seen = {}
while rem != 0 and rem not in seen:
    seen[rem] = len(digs)
    d, rem = divmod(rem * b, q)
    digs.append(D[d])
if rem == 0:
    print(s + ("." + "".join(digs) if digs else ""))
else:
    k = seen[rem]
    print(s + "." + "".join(digs[:k]) + "(" + "".join(digs[k:]) + ")")
''', ["1 6 10", "22 7 10", "7 8 10", "5 12 16", "10 1 2", "1 1999 10"],
  alt=_alt_basefrac, fuzz=lambda r: "%d %d %d" % (r.randint(0, 200), r.randint(1, 60), r.randint(2, 16)))

_R = [(1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"), (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")]


def _alt_roman(inp):
    out = []
    pat = re.compile(r"M{0,3}(CM|CD|D?C{0,3})(XC|XL|L?X{0,3})(IX|IV|V?I{0,3})")
    vals = {"M": 1000, "CM": 900, "D": 500, "CD": 400, "C": 100, "XC": 90, "L": 50, "XL": 40, "X": 10, "IX": 9, "V": 5, "IV": 4, "I": 1}
    for s in inp.split("\n")[1:]:
        s = s.strip()
        if s.isdigit():
            n = int(s)
            if 1 <= n <= 3999:
                r = ""
                for v, t in _R:
                    r += t * (n // v)
                    n %= v
                out.append(r)
            else:
                out.append("INVALID")
        elif s and pat.fullmatch(s):
            out.append(str(sum(vals[t] for t in re.findall(r"CM|CD|XC|XL|IX|IV|[MDCLXVI]", s))))
        else:
            out.append("INVALID")
    return "\n".join(out)


def _fz_roman(r):
    n = r.randint(1, 8)
    ls = []
    for _ in range(n):
        k = r.random()
        if k < 0.4:
            ls.append(str(r.randint(0, 4200)))
        else:
            ls.append("".join(r.choice("IVXLCDM") for _ in range(r.randint(1, 7))))
    return str(n) + "\n" + "\n".join(ls)


P("羅馬數字雙向轉換", 3, """
羅馬數字符號：I=1、V=5、X=10、L=50、C=100、D=500、M=1000。標準寫法使用減法規則 IV=4、IX=9、XL=40、XC=90、CD=400、CM=900，並且寫成「最短、唯一」的標準形（例如 4 只能寫 IV，不可寫 IIII；MMMCMXCIX=3999）。
對每一筆輸入：
‧ 若是純阿拉伯數字，且值介於 1 到 3999，輸出標準羅馬數字；
‧ 若是由 I V X L C D M 組成的字串且恰為某個 1 到 3999 的標準羅馬數字，輸出對應的整數值；
‧ 其他情況（如 0、4000、IIII、VX、IC、含其他字元）一律輸出 INVALID。

【輸入格式】
第一行整數 N；接下來 N 行，每行一個不含空白的字串。

【輸出格式】
N 行，轉換結果或 INVALID。

【限制】
1 ≤ N ≤ 40；每個字串長度 1 到 12。""",
r'''
T = [(1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
     (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")]

def to_roman(n):
    r = []
    for v, t in T:
        while n >= v:
            r.append(t)
            n -= v
    return "".join(r)

def from_roman(s):
    val = {"I": 1, "V": 5, "X": 10, "L": 50, "C": 100, "D": 500, "M": 1000}
    tot = 0
    for i, c in enumerate(s):
        v = val[c]
        if i + 1 < len(s) and val[s[i + 1]] > v:
            tot -= v
        else:
            tot += v
    return tot

n = int(input())
for _ in range(n):
    s = input().strip()
    if s.isdigit() and s.isascii():
        v = int(s)
        print(to_roman(v) if 1 <= v <= 3999 else "INVALID")
    elif s and all(c in "IVXLCDM" for c in s):
        v = from_roman(s)
        print(v if 1 <= v <= 3999 and to_roman(v) == s else "INVALID")
    else:
        print("INVALID")
''', ["8\n1994\nMCMXCIV\n4\nIIII\nVX\n3999\n0\nIC", "4\nMMMM\n4000\n444\nXLII", "5\nXIV\n2024\nMMXXIV\nCCCC\nLXXXIX", "3\nIL\n1\nI"], alt=_alt_roman, fuzz=_fz_roman)


def _dfc(y, m, d):
    y -= m <= 2
    era = y // 400
    yoe = y - era * 400
    doy = (153 * (m + (-3 if m > 2 else 9)) + 2) // 5 + d - 1
    doe = yoe * 365 + yoe // 4 - yoe // 100 + doy
    return era * 146097 + doe - 719468


def _cfd(z):
    z += 719468
    era = z // 146097
    doe = z - era * 146097
    yoe = (doe - doe // 1460 + doe // 36524 - doe // 146096) // 365
    yy = yoe + era * 400
    doy = doe - (365 * yoe + yoe // 4 - yoe // 100)
    mp = (5 * doy + 2) // 153
    dd = doy - (153 * mp + 2) // 5 + 1
    mm = mp + (3 if mp < 10 else -9)
    return yy + (mm <= 2), mm, dd


def _alt_tz(inp):
    t, a, b = inp.split("\n")
    dpart, tpart = t.split()
    y, mo, d = map(int, dpart.split("-"))
    hh, mi = map(int, tpart.split(":"))
    off = lambda s: (-1 if s[0] == "-" else 1) * (int(s[1:3]) * 60 + int(s[4:6]))
    total = _dfc(y, mo, d) * 1440 + hh * 60 + mi - off(a) + off(b)
    days, mins = divmod(total, 1440)
    y, mo, d = _cfd(days)
    return "%04d-%02d-%02d %02d:%02d" % (y, mo, d, mins // 60, mins % 60)


def _fz_tz(r):
    off = lambda: r.choice("+-") + "%02d:%02d" % (r.randint(0, 12), r.choice([0, 30, 45]))
    return "%04d-%02d-%02d %02d:%02d\n%s\n%s" % (r.randint(1900, 2100), r.randint(1, 12), r.randint(1, 28), r.randint(0, 23), r.randint(0, 59), off(), off())


P("跨時區時間換算", 3, """
給定某個時區的當地日期時間，以及來源與目標時區相對於 UTC 的位移，輸出目標時區的當地日期時間。時區位移格式為 ±HH:MM（例如 +08:00、-05:30、+05:45），表示當地時間 = UTC + 位移。換算後可能跨日、跨月、跨年（含閏年的 2 月 29 日）。忽略夏令時間與秒。

【輸入格式】
三行：第一行「YYYY-MM-DD HH:MM」；第二行來源時區位移；第三行目標時區位移。

【輸出格式】
一行「YYYY-MM-DD HH:MM」，各欄位補零到固定寬度。

【限制】
輸入日期時間合法；年份在 1900 到 2100 之間；位移的範圍為 -12:00 到 +14:00。""",
r'''
from datetime import datetime, timedelta
t = datetime.strptime(input().strip(), "%Y-%m-%d %H:%M")
def off(s):
    s = s.strip()
    m = int(s[1:3]) * 60 + int(s[4:6])
    return -m if s[0] == "-" else m
a = off(input())
b = off(input())
r = t - timedelta(minutes=a) + timedelta(minutes=b)
print(r.strftime("%Y-%m-%d %H:%M"))
''', ["2024-03-01 00:30\n+08:00\n-05:00", "2023-12-31 23:59\n-08:00\n+05:45", "2024-02-29 12:00\n+00:00\n+00:00", "2000-01-01 00:00\n+14:00\n-12:00", "1999-12-31 20:15\n-05:30\n+09:30"],
  alt=_alt_tz, fuzz=_fz_tz)


def _alt_workdays(inp):
    ls = inp.split("\n")
    a = list(map(int, ls[0].split()))
    s, e = _dfc(*a[:3]), _dfc(*a[3:])
    k = int(ls[1])
    hol = {_dfc(*map(int, l.split())) for l in ls[2:2 + k]}
    wk = lambda z: (z + 3) % 7        # 1970-01-01 (z=0) 為星期四 → 0=Mon
    full, extra = divmod(e - s + 1, 7)
    n = full * 5 + sum(1 for i in range(extra) if wk(s + i) < 5)
    n -= sum(1 for h in hol if s <= h <= e and wk(h) < 5)
    return str(n)


def _fz_workdays(r):
    y = r.randint(2000, 2030)
    z = _dfc(y, 1, 1) + r.randint(0, 300)
    e = z + r.randint(0, 100)
    k = r.randint(0, 5)
    ls = ["%d %d %d %d %d %d" % (_cfd(z) + _cfd(e)), str(k)]
    for _ in range(k):
        ls.append("%d %d %d" % _cfd(z + r.randint(-10, 110)))
    return "\n".join(ls)


P("工作日計算", 3, """
計算一段日期區間（含起訖兩天）內的工作天數。工作日定義為星期一到星期五，且不在假日清單中。假日清單可能包含重複的日期、落在週末的日期，或落在區間外的日期；這些都不應造成重複扣除或錯誤扣除。使用格里曆（2000-01-01 為星期六）。

【輸入格式】
第一行六個整數：Y1 M1 D1 Y2 M2 D2（起日與迄日，起日不晚於迄日）；第二行整數 K（假日數）；接下來 K 行，每行三個整數 Y M D（一個假日）。K 為 0 時沒有後續行。

【輸出格式】
工作天數（一個整數，可為 0）。

【限制】
日期皆合法，年份在 1900 到 2100 之間，區間長度不超過 80000 天；0 ≤ K ≤ 200。""",
r'''
from datetime import date, timedelta
a = list(map(int, input().split()))
s, e = date(*a[:3]), date(*a[3:])
k = int(input())
hol = set()
for _ in range(k):
    hol.add(date(*map(int, input().split())))
n = 0
d = s
while d <= e:
    if d.weekday() < 5 and d not in hol:
        n += 1
    d += timedelta(days=1)
print(n)
''', ["2024 1 1 2024 1 31\n2\n2024 1 1\n2024 1 15", "2024 6 1 2024 6 2\n0", "2023 12 25 2024 1 5\n4\n2023 12 25\n2023 12 25\n2023 12 30\n2024 1 1",
      "2000 1 1 2000 12 31\n3\n2000 12 25\n2001 1 1\n1999 12 31", "2024 2 29 2024 2 29\n1\n2024 2 29", "1900 1 1 2100 12 31\n0"],
  alt=_alt_workdays, fuzz=_fz_workdays)

_CN = "零壹貳參肆伍陸柒捌玖"


def _alt_cn(inp):
    n = int(inp)
    if n == 0:
        return "零"

    def grp(x, lead):
        raw = ""
        for d, u in zip(str(x).zfill(4), ["仟", "佰", "拾", ""]):
            raw += "零" if d == "0" else _CN[int(d)] + u
        while "零零" in raw:
            raw = raw.replace("零零", "零")
        raw = raw.rstrip("零")
        return raw if lead else raw.lstrip("零")
    h, l = divmod(n, 10000)
    s = (grp(h, False) + "萬") if h else ""
    if l:
        s += grp(l, bool(h))
    return s


P("金額轉國字大寫", 3, """
將整數金額 N 轉成國字大寫數字。數字用 零壹貳參肆伍陸柒捌玖，單位用 拾、佰、仟、萬。規則：
1. N = 0 輸出「零」；
2. 「壹」不省略（10 要寫成「壹拾」）；
3. 數字中間出現連續一個或多個 0 時，只寫一個「零」（例如 1005 → 壹仟零伍；1000 → 壹仟；10050 → 壹萬零伍拾）；
4. 數字尾端的 0 不寫「零」（例如 120 → 壹佰貳拾）；
5. 「萬」前面是 N÷10000 的部分（最多 4 位，內部依同樣規則處理），萬之後的 4 位若不足 4 位數（千位為 0）且不是 0，需補一個「零」（例如 20300 → 貳萬零參佰；100005 → 壹拾萬零伍；1000100 → 壹佰萬零壹佰）；萬之後全為 0 則不寫（例如 100000 → 壹拾萬）。

【輸入格式】
一行一個整數 N。

【輸出格式】
國字大寫字串（無空白）。

【限制】
0 ≤ N ≤ 99999999。""",
r'''
D = "零壹貳參肆伍陸柒捌玖"
def grp(x):
    ds = [x // 1000, x // 100 % 10, x // 10 % 10, x % 10]
    us = ["仟", "佰", "拾", ""]
    out = ""
    z = False
    for d, u in zip(ds, us):
        if d == 0:
            if out:
                z = True
        else:
            if z:
                out += "零"
                z = False
            out += D[d] + u
    return out

n = int(input())
if n == 0:
    print("零")
else:
    h, l = divmod(n, 10000)
    res = ""
    if h:
        res = grp(h) + "萬"
    if l:
        if h and l < 1000:
            res += "零"
        res += grp(l)
    print(res)
''', ["20300", "0", "10050", "100000", "1000100", "10010000"],
  alt=_alt_cn, fuzz=lambda r: str(r.choice([r.randint(0, 99999999), r.randint(0, 20000), r.randint(0, 99) * 10000 + r.randint(0, 999), r.randint(0, 9999) * 10000])))


def _alt_isqrt(inp):
    n = int(inp)
    lo, hi = 0, 10 ** (len(str(n)) // 2 + 1)
    while lo < hi:
        mid = (lo + hi + 1) // 2
        if mid * mid <= n:
            lo = mid
        else:
            hi = mid - 1
    return "%d %d" % (lo, n - lo * lo)


P("超大整數開平方", 3, """
給定非負整數 N，輸出 s 與 r：s 為不超過 √N 的最大整數（即 s² ≤ N < (s+1)²），r = N − s²。N 可能長達 200 位，不能使用浮點數開根號。

【輸入格式】
一行一個非負整數 N（無前導 0）。

【輸出格式】
一行兩個整數 s 與 r，以一個空白分隔。

【限制】
N 的位數 1 到 200。""",
r'''
n = int(input())
if n == 0:
    print(0, 0)
else:
    x = 1 << ((n.bit_length() + 1) // 2)
    while True:
        y = (x + n // x) // 2
        if y >= x:
            break
        x = y
    print(x, n - x * x)
''', ["10", "0", "1000000000000000000000000000000000000000", "99999999999999999999", "1" + "0" * 199, "15241578750190521"],
  alt=_alt_isqrt, fuzz=lambda r: str(r.randint(0, 10 ** r.randint(1, 60))))


# ===================================================================
# 產生與驗證
# ===================================================================
def build():
    from collections import Counter
    assert len(PROBLEMS) == 50, len(PROBLEMS)
    cnt = Counter(p["diff"] for p in PROBLEMS)
    assert cnt == {1: 20, 2: 20, 3: 10}, cnt
    diffs = [p["diff"] for p in PROBLEMS]
    assert diffs == sorted(diffs)
    errors = []
    rnd = random.Random(20240601)
    for i, p in enumerate(PROBLEMS, 1):
        p["code"] = "EZSM%03d" % i
        print(p["code"], file=sys.stderr, flush=True)
        if not 4 <= len(p["tests"]) <= 6:
            errors.append("%s: %d tests" % (p["code"], len(p["tests"])))
        p["outs"] = []
        for t in p["tests"]:
            assert t.strip(), p["code"]
            out = run_sub(p["sol"], t + "\n").rstrip("\n")
            if not out.strip() or "\n\n" in out or any(not l.strip() for l in out.split("\n")):
                errors.append("%s: bad output %r" % (p["code"], out))
            p["outs"].append(out)
        if p["alt"]:
            for t, o in zip(p["tests"], p["outs"]):
                a = p["alt"](t)
                if normalize(a) != normalize(o):
                    errors.append("%s: alt mismatch on %r: %r vs %r" % (p["code"], t, a, o))
            if p["fuzz"]:
                for _ in range(300):
                    t = p["fuzz"](rnd)
                    o = run_fast(p["sol"], t + "\n")
                    a = p["alt"](t)
                    if normalize(a) != normalize(o):
                        errors.append("%s: fuzz mismatch on %r: %r vs %r" % (p["code"], t, a, o))
                        break
        ex_in, ex_out = p["tests"][0], p["outs"][0]
        p["full_desc"] = p["desc"] + "\n\n【範例】\n輸入：\n" + ex_in + "\n輸出：\n" + ex_out
    return errors


def write_all():
    OUT_DIR.mkdir(exist_ok=True)
    rows = []
    for p in PROBLEMS:
        for idx, (t, o) in enumerate(zip(p["tests"], p["outs"])):
            rows.append([p["code"], EXAM_TYPE, p["title"], p["full_desc"], p["diff"], "Active", "Python",
                         p["sol"], idx, idx < 2, t, o])
    with CSV_PATH.open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, quoting=csv.QUOTE_MINIMAL)
        w.writerow(HEADER)
        w.writerows(rows)
    for p in PROBLEMS:
        parts = ["%s %s  %s\n\n難度：%s\n\n== 題目 ==\n%s\n\n== 參考解法 (Python) ==\n%s" %
                 (EXAM_TYPE, p["code"], p["title"], DIFF_NAME[p["diff"]], p["full_desc"], p["sol"].rstrip("\n"))]
        for n, (t, o) in enumerate(zip(p["tests"], p["outs"]), 1):
            parts.append("== 範例 %d 輸入 ==\n%s\n== 範例 %d 輸出 ==\n%s" % (n, t, n, o))
        (OUT_DIR / (p["code"] + ".txt")).write_text("\n\n".join(parts) + "\n", encoding="utf-8")
    total_tests = sum(len(p["tests"]) for p in PROBLEMS)
    lines = ["# EZCS 原創題庫：字串處理與數學邏輯", "",
             "本資料夾為 EZCS 專案**原創**題庫，主題為「字串處理與數學邏輯」（字串解析、迴文、變位詞、連續字元壓縮、位移加密、進位轉換、日期時間運算、不使用正規表示式的格式驗證、GCD/LCM、質數、超大整數運算、四捨五入與格式化輸出），適合準備程式設計相關認證的學習者練習。", "",
             "共 **50 題、%d 組測試資料**（簡單 20、中等 20、困難 10），題號 EZSM001 至 EZSM050，`ExamType` 為「EZCS 原創」。每題附 Python 3 參考解法（讀取標準輸入）。" % total_tests, "",
             "## 判題與格式規則", "",
             "- 以標準輸入 / 標準輸出判題；比對時每行去除頭尾空白、行內連續空白視為一個、忽略結尾空行。",
             "- 涉及小數、四捨五入的題目，皆在題目中明訂規則（half up），參考解法使用整數或 Decimal 運算，不受浮點誤差影響。",
             "- 每題前兩組測試資料標記為範例（IsExample = True），其餘為隱藏測資；所有預期輸出皆由參考解法實際執行產生。", "",
             "## 檔案", "",
             "- `EZCS-Original-StringsMath-problems.csv`：可直接匯入的題庫（每組測試資料一列）。",
             "- `EZSMxxx.txt`：每題一個文字檔（題目、參考解法、全部測試資料）。",
             "- 產生器：`scripts/generate_original_stringsmath_csv.py`（含題目定義、第二套獨立實作交叉驗證與全量重跑驗證）。", "",
             "## 匯入方式", "",
             "開啟程式的「匯入」頁面 →「表單匯入」→ 選擇本資料夾的 `EZCS-Original-StringsMath-problems.csv` → 預覽 / 驗證 → 匯入。",
             "也可貼上 CSV 的網址按「從網址載入」。需要重新產生時，執行：", "",
             "```powershell", "$env:PYTHONUTF8 = 1", "python scripts/generate_original_stringsmath_csv.py", "```", "",
             "## 題目清單", "", "| 題號 | 標題 | 難度 | 測資數 |", "| --- | --- | --- | --- |"]
    for p in PROBLEMS:
        lines.append("| %s | %s | %s | %d |" % (p["code"], p["title"], DIFF_NAME[p["diff"]], len(p["tests"])))
    lines += ["", "## 著作權與授權", "",
              "本題庫所有題目敘述、範例、測試資料與參考解法皆為 EZCS 專案的原創作品，並非改寫或摘錄自任何考試試題或其他題庫。",
              "授權條款：MIT-NC，可自由使用、修改與分享，但不得作商業用途，詳見 [LICENSE-QUESTION-BANKS.md](../LICENSE-QUESTION-BANKS.md)。", ""]
    (OUT_DIR / "README.md").write_text("\n".join(lines), encoding="utf-8")


def verify():
    """重新讀回 CSV，逐列重跑解法並以空白正規化規則比對。"""
    with CSV_PATH.open(encoding="utf-8", newline="") as f:
        rdr = csv.reader(f)
        header = next(rdr)
        assert header == HEADER, header
        rows = list(rdr)
    fails = 0
    codes = []
    for r in rows:
        d = dict(zip(HEADER, r))
        assert d["ExamType"] == EXAM_TYPE and d["Status"] == "Active" and d["SolutionLanguage"] == "Python"
        assert d["Difficulty"] in ("1", "2", "3")
        if not d["TestInput"].strip() or not d["ExpectedOutput"].strip():
            fails += 1
            print("EMPTY cell", d["ProblemCode"], d["OrderIndex"])
            continue
        out = run_sub(d["SolutionCode"], d["TestInput"] + "\n")
        if normalize(out) != normalize(d["ExpectedOutput"]):
            fails += 1
            print("FAIL", d["ProblemCode"], d["OrderIndex"])
        if d["ProblemCode"] not in codes:
            codes.append(d["ProblemCode"])
    ex = sum(1 for r in rows if r[9] == "True")
    print("rows=%d problems=%d examples=%d failures=%d" % (len(rows), len(codes), ex, fails))
    return fails


if __name__ == "__main__":
    errs = build()
    if errs:
        print("\n".join(errs))
        sys.exit(1)
    write_all()
    sys.exit(1 if verify() else 0)
