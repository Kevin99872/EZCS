#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""EZCS 原創演算法題庫產生器 (EZAL001..EZAL050)。

執行: PYTHONUTF8=1 python scripts/generate_original_algorithms_csv.py
會實際執行每題的 Python 參考解法產生 ExpectedOutput，並輸出 CSV / TXT / README，
最後重新讀取 CSV 逐列驗證，並以獨立暴力解交叉驗證。
"""
import contextlib
import csv
import io
import itertools
import math
import random
import subprocess
import sys
import time
from collections import Counter, deque
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "EZCS-Original-Algorithms-problem-list"
CSV_FILE = OUT / "EZCS-Original-Algorithms-problems.csv"
csv.field_size_limit(10**9)
MOD = 10**9 + 7
HEADER = ["ProblemCode", "ExamType", "Title", "Description", "Difficulty", "Status",
          "SolutionLanguage", "SolutionCode", "OrderIndex", "IsExample", "TestInput", "ExpectedOutput"]

PROBLEMS = []


def L(a):
    return " ".join(map(str, a))


def add(diff, title, story, inp, out, lim, sol, fixed, mk, nbig=2, brute=None):
    PROBLEMS.append(dict(diff=diff, title=title, story=story, inp=inp, out=out, lim=lim,
                         sol=sol.strip() + "\n", fixed=fixed, mk=mk, nbig=nbig, brute=brute))


def run_inproc(code, inp):
    old = sys.stdin
    sys.stdin = io.StringIO(inp)
    buf = io.StringIO()
    try:
        with contextlib.redirect_stdout(buf):
            exec(compile(code, "<sol>", "exec"), {"__name__": "__main__"})
    finally:
        sys.stdin = old
    return buf.getvalue()


def norm(s):
    lines = [" ".join(l.split()) for l in s.replace("\r\n", "\n").split("\n")]
    while lines and lines[-1] == "":
        lines.pop()
    return "\n".join(lines)


# ============================ 難度 1 (15 題) ============================
# 1
def mk(r, big):
    n = r.randint(500, 1000) if big else r.randint(1, 8)
    return f"{n}\n{L(r.randint(-1000, 1000) for _ in range(n))}\n"
add(1, "糖果排排站", "糖果工廠的品管員把 n 顆糖果的重量記錄下來，請把重量由輕到重重新排列。",
    "第一行一個整數 n，第二行 n 個以空白分隔的整數，代表每顆糖果的重量。",
    "一行，排序後的 n 個整數，以單一空白分隔。", "1 ≤ n ≤ 1000；-1000 ≤ 重量 ≤ 1000。",
    "n = int(input())\na = list(map(int, input().split()))\na.sort()\nprint(*a)",
    ["5\n40 15 30 15 8\n", "1\n-3\n"], mk, 3,
    lambda s: (lambda d: L(sorted(map(int, d[1:1 + int(d[0])]))) + "\n")(s.split()))

# 2
def mk(r, big):
    n = r.randint(2, 5000) if big else r.randint(1, 6)
    hi = 10**9 if big else 4
    return f"{n}\n{L(r.randint(-hi, hi) for _ in range(n))}\n"
add(1, "第二高的氣溫", "氣象站連續記錄了 n 天的最高氣溫。請找出「第二高的不同氣溫值」(重複的氣溫只算一個值)。若不同的氣溫值少於 2 種，輸出 NONE。",
    "第一行一個整數 n，第二行 n 個整數代表每天的氣溫。", "一個整數，或字串 NONE。",
    "1 ≤ n ≤ 50000；|氣溫| ≤ 10^9。",
    "n = int(input())\ns = sorted(set(map(int, input().split())), reverse=True)\nprint(s[1] if len(s) >= 2 else 'NONE')",
    ["6\n7 3 9 9 4 7\n", "3\n5 5 5\n"], mk, 2,
    lambda s: (lambda d: (lambda t: str(t[1]) if len(t) > 1 else "NONE")(sorted(set(map(int, d[1:1 + int(d[0])])), reverse=True)) + "\n")(s.split()))

# 3
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 8)
    q = r.randint(5000, 10000) if big else r.randint(1, 8)
    hi = n // 2 + 1 if big else 5
    a = sorted(r.randint(0, hi) for _ in range(n))
    return f"{n} {q}\n{L(a)}\n" + "".join(f"{r.randint(-1, hi + 2)}\n" for _ in range(q))
add(1, "書架尋書", "圖書館的書架上有 n 本書，編號由小到大排好 (相同編號可能有多本)。有 q 位讀者各想找一個編號，請回答該編號「第一次出現」的位置 (從 1 開始計)，若書架上沒有此編號則回答 -1。",
    "第一行兩個整數 n、q；第二行 n 個遞增 (非遞減) 排列的整數；接著 q 行，每行一個要查詢的編號。",
    "共 q 行，每行一個整數，為查詢結果。", "1 ≤ n, q ≤ 100000；編號為 -10^9 到 10^9 之間的整數。",
    """
import sys
from bisect import bisect_left
d = sys.stdin.read().split()
n, q = int(d[0]), int(d[1])
a = list(map(int, d[2:2 + n]))
out = []
for x in map(int, d[2 + n:2 + n + q]):
    i = bisect_left(a, x)
    out.append(i + 1 if i < n and a[i] == x else -1)
print("\\n".join(map(str, out)))
""", ["6 4\n1 3 3 5 8 8\n3\n8\n4\n1\n", "1 2\n7\n7\n6\n"], mk, 3,
    lambda s: (lambda d: "".join(f"{(lambda a, x: a.index(x) + 1 if x in a else -1)(list(map(int, d[2:2 + int(d[0])])), x)}\n" for x in map(int, d[2 + int(d[0]):2 + int(d[0]) + int(d[1])])))(s.split()))

# 4
def mk(r, big):
    return f"{r.randint(100000, 200000) if big else r.randint(0, 15)}\n"
def b4(s):
    def f(n):
        return [2, 3][n] if n < 2 else f(n - 1) + 2 * f(n - 2)
    return f"{f(int(s)) % MOD}\n"
add(1, "回聲數列", "回聲數列定義為 F(0)=2，F(1)=3，且當 n ≥ 2 時 F(n) = F(n-1) + 2×F(n-2)。數值會成長得很快，請輸出 F(n) 除以 1000000007 的餘數。(提示：直接用遞迴會太慢，請改用迴圈或記憶化。)",
    "一行一個整數 n。", "一個整數，為 F(n) mod 1000000007。", "0 ≤ n ≤ 200000。",
    "n = int(input())\na, b = 2, 3\nfor _ in range(n):\n    a, b = b, (b + 2 * a) % 1000000007\nprint(a % 1000000007)",
    ["5\n", "0\n"], mk, 3, b4)

# 5
def mk(r, big):
    return f"{r.randint(10**8, 10**9) if big else r.randint(0, 3000)}\n"
def b5(s):
    n = int(s)
    best = [0] + [10**9] * 0
    # 以 DP 驗證貪心 (n 較小時)
    dp = [0] * (n + 1)
    for v in range(1, n + 1):
        dp[v] = min(dp[v - c] + 1 for c in (1, 5, 10, 50, 100, 500) if c <= v)
    return f"{dp[n]}\n"
add(1, "投幣式販賣機", "一台老舊的找零機只存有面額 1、5、10、50、100、500 元的硬幣，每種面額的數量都足夠。請算出找回 N 元最少需要幾枚硬幣。",
    "一行一個整數 N。", "一個整數，為最少硬幣數。", "0 ≤ N ≤ 10^9。",
    "n = int(input())\nc = 0\nfor v in (500, 100, 50, 10, 5, 1):\n    c += n // v\n    n %= v\nprint(c)",
    ["1234\n", "0\n"], mk, 3, b5)

# 6
def mk(r, big):
    return f"{r.randint(5000, 10000) if big else r.randint(0, 14)}\n"
def b6(s):
    def f(n):
        return 1 if n == 0 else sum(f(n - k) for k in (1, 3, 4) if n - k >= 0)
    return f"{f(int(s)) % MOD}\n"
add(1, "石階跳躍", "山徑共有 n 級石階，小狸每次可以向上跳 1 級、3 級或 4 級 (不可超過頂端，必須剛好停在第 n 級)。請計算有多少種不同的跳法 (順序不同視為不同)，答案對 1000000007 取餘數。站在地面 (第 0 級) 時視為已有 1 種方式。",
    "一行一個整數 n。", "一個整數，為方法數 mod 1000000007。", "0 ≤ n ≤ 100000。",
    "n = int(input())\nf = [0] * (n + 5)\nf[0] = 1\nfor i in range(1, n + 1):\n    for k in (1, 3, 4):\n        if i >= k:\n            f[i] = (f[i] + f[i - k]) % 1000000007\nprint(f[n])",
    ["6\n", "2\n"], mk, 3, b6)

# 7
def mk(r, big):
    n = r.randint(10, 20) if big else r.randint(1, 4)
    return f"{n}\n{L(r.randint(1, 100) for _ in range(n))}\n"
def b7(s):
    d = list(map(int, s.split()))[1:]
    g = max(k for k in range(1, min(d) + 1) if all(x % k == 0 for x in d))
    l = 1
    for x in d:
        l = l * x // math.gcd(l, x)
    return f"{g} {l}\n"
add(1, "齒輪對齊", "n 個齒輪的齒數分別為 a1…an。請輸出所有齒數的最大公因數與最小公倍數 (兩者皆為精確整數)。",
    "第一行一個整數 n，第二行 n 個正整數。", "一行兩個整數，依序為最大公因數與最小公倍數，以空白分隔。",
    "1 ≤ n ≤ 20；1 ≤ ai ≤ 100。",
    "from math import gcd\nn = int(input())\na = list(map(int, input().split()))\ng = 0\nl = 1\nfor x in a:\n    g = gcd(g, x)\n    l = l * x // gcd(l, x)\nprint(g, l)",
    ["3\n12 18 30\n", "1\n7\n"], mk, 3,
    b7)

# 8
def mk(r, big):
    if big:
        a = r.randint(1, 100000)
        return f"{a} {r.randint(a, 200000)}\n"
    a = r.randint(1, 50)
    return f"{a} {r.randint(a, 100)}\n"
def b8(s):
    a, b = map(int, s.split())
    return f"{sum(1 for x in range(a, b + 1) if x > 1 and all(x % k for k in range(2, x)))}\n"
add(1, "質數站牌", "巴士路線的站牌從編號 L 到編號 R。只有編號為質數的站牌會停靠，請計算區間 [L, R] (含兩端) 內有幾個質數。1 不是質數。",
    "一行兩個整數 L、R。", "一個整數，為質數個數。", "1 ≤ L ≤ R ≤ 200000。",
    "l, r = map(int, input().split())\nsv = bytearray([1]) * (r + 1)\nsv[0] = 0\nif r >= 1:\n    sv[1] = 0\nfor i in range(2, int(r ** 0.5) + 1):\n    if sv[i]:\n        sv[i * i::i] = bytearray(len(sv[i * i::i]))\nprint(sum(sv[l:r + 1]))",
    ["1 20\n", "14 16\n"], mk, 3, b8)

# 9
def mk(r, big):
    w, h = (r.randint(5, 1000), r.randint(5, 1000)) if big else (r.randint(1, 5), r.randint(1, 5))
    m = r.randint(1000, 5000) if big else r.randint(1, 12)
    return f"{w} {h}\n{r.randint(0, w - 1)} {r.randint(0, h - 1)}\n{''.join(r.choice('UDLR') for _ in range(m))}\n"
add(1, "掃地機器人", "房間是一個 W 欄 × H 列的方格，座標 (x, y) 滿足 0 ≤ x < W、0 ≤ y < H。機器人由 (sx, sy) 出發，依序執行一串指令：U 表示 y 加 1，D 表示 y 減 1，R 表示 x 加 1，L 表示 x 減 1。若移動後會超出房間範圍，該指令視為撞牆而被忽略 (原地不動)。請輸出最終座標。",
    "第一行兩個整數 W、H；第二行兩個整數 sx、sy；第三行為指令字串 (只含 U、D、L、R)。",
    "一行兩個整數 x y，以空白分隔。", "1 ≤ W, H ≤ 1000；指令長度 1 到 5000。",
    "w, h = map(int, input().split())\nx, y = map(int, input().split())\ns = input().strip()\nfor c in s:\n    nx = x + (c == 'R') - (c == 'L')\n    ny = y + (c == 'U') - (c == 'D')\n    if 0 <= nx < w and 0 <= ny < h:\n        x, y = nx, ny\nprint(x, y)",
    ["4 3\n1 1\nRRRUUULD\n", "1 1\n0 0\nUDLR\n"], mk, 3)

# 10
def mk(r, big):
    n = r.randint(800, 2000) if big else r.randint(1, 8)
    m = r.randint(n // 2, n) if big else r.randint(0, 8)
    return f"{n} {m}\n" + "".join(f"{r.randint(1, n)} {r.randint(1, n)}\n" for _ in range(m))
def b10(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    lab = list(range(n + 1))
    for i in range(m):
        a, b = lab[d[2 + 2 * i]], lab[d[3 + 2 * i]]
        lab = [a if v == b else v for v in lab]
    return f"{len(set(lab[1:]))}\n"
add(1, "島嶼聯絡橋", "群島共有 n 座島 (編號 1…n)，並建有 m 座雙向橋 (橋可能連回同一座島，或重複連接同兩座島)。能夠彼此經由橋走到的島視為同一個「島群」，請計算共有幾個島群。",
    "第一行兩個整數 n、m；接著 m 行，每行兩個整數 u v 表示一座橋。", "一個整數，為島群數量。",
    "1 ≤ n ≤ 2000；0 ≤ m ≤ 2000。",
    """
import sys
d = list(map(int, sys.stdin.read().split()))
n, m = d[0], d[1]
g = [[] for _ in range(n + 1)]
for i in range(m):
    u, v = d[2 + 2 * i], d[3 + 2 * i]
    g[u].append(v)
    g[v].append(u)
seen = [False] * (n + 1)
cnt = 0
for s in range(1, n + 1):
    if not seen[s]:
        cnt += 1
        seen[s] = True
        st = [s]
        while st:
            x = st.pop()
            for y in g[x]:
                if not seen[y]:
                    seen[y] = True
                    st.append(y)
print(cnt)
""", ["6 4\n1 2\n2 3\n4 5\n3 1\n", "3 0\n"], mk, 3, b10)

# 11
def mk(r, big):
    n = r.randint(1500, 2000) if big else r.randint(1, 8)
    return f"{n}\n{L(r.randint(1, 50 if not big else 10**6) for _ in range(n))}\n"
add(1, "氣泡排序的代價", "對長度為 n 的數列做氣泡排序：重複由左往右掃描，只要相鄰兩數 a[j] > a[j+1] 就交換它們，直到整列不再需要交換為止。請輸出整個過程總共進行了幾次交換。(相等的數不交換。)",
    "第一行一個整數 n，第二行 n 個整數。", "一個整數，為交換總次數。", "1 ≤ n ≤ 2000；1 ≤ ai ≤ 10^6。",
    "n = int(input())\na = list(map(int, input().split()))\ncnt = 0\nfor i in range(n - 1):\n    sw = False\n    for j in range(n - 1 - i):\n        if a[j] > a[j + 1]:\n            a[j], a[j + 1] = a[j + 1], a[j]\n            cnt += 1\n            sw = True\n    if not sw:\n        break\nprint(cnt)",
    ["5\n3 1 4 1 5\n", "4\n9 7 5 3\n"], mk, 3,
    lambda s: (lambda a: f"{sum(1 for i in range(len(a)) for j in range(i + 1, len(a)) if a[i] > a[j])}\n")(list(map(int, s.split()))[1:]))

# 12
def mk(r, big):
    n = r.randint(500, 1000) if big else r.randint(1, 6)
    return str(r.randint(1, 9)) + "".join(r.choice("0123456789") for _ in range(n - 1)) + "\n"
add(1, "數字濃縮", "對一個正整數反覆執行「把各位數字相加成為新的數」，直到結果只剩一位數為止。請輸出最後得到的一位數，以及總共執行了幾次相加。若原本就是一位數，次數為 0。輸入的整數可能非常長，請以字串處理。",
    "一行一個沒有前導零的正整數 N (以十進位字串給出)。", "一行兩個整數：最後的一位數與相加次數，以空白分隔。",
    "N 的位數介於 1 到 1000。",
    "s = input().strip()\nk = 0\nwhile len(s) > 1:\n    s = str(sum(map(int, s)))\n    k += 1\nprint(s, k)",
    ["987654321\n", "7\n"], mk, 3,
    lambda s: f"{1 + (int(s) - 1) % 9} {run_inproc('s=input().strip()' + chr(10) + 'k=0' + chr(10) + 'while len(s)>1:' + chr(10) + '    s=str(sum(map(int,s)));k+=1' + chr(10) + 'print(k)', s).strip()}\n")

# 13
def mk(r, big):
    n = r.randint(500, 1000) if big else r.randint(1, 7)
    ids = r.sample(range(1, 10**6), n)
    return f"{n}\n" + "".join(f"{i} {r.randint(0, 100 if big else 3)}\n" for i in ids)
add(1, "成績排行榜", "老師有 n 位學生的「學號 分數」資料。排名規則：分數高者在前；分數相同時，學號小者在前。請依排名輸出所有學號。學號互不相同。",
    "第一行一個整數 n；接著 n 行，每行兩個整數：學號與分數。", "一行，依排名輸出 n 個學號，以空白分隔。",
    "1 ≤ n ≤ 1000；1 ≤ 學號 < 10^6；0 ≤ 分數 ≤ 100。",
    "n = int(input())\nst = [tuple(map(int, input().split())) for _ in range(n)]\nst.sort(key=lambda t: (-t[1], t[0]))\nprint(*[t[0] for t in st])",
    ["4\n105 80\n102 90\n101 80\n108 90\n", "1\n999 0\n"], mk, 3)

# 14
def mk(r, big):
    n = r.randint(1000, 5000) if big else r.randint(1, 10)
    hi = 30 if big else 4
    return f"{n}\n{L(r.randint(1, hi) for _ in range(n))}\n"
add(1, "最受歡迎的口味", "冰店記錄了 n 位顧客點的口味編號。請找出被點最多次的口味編號；若有多種口味並列最多，取編號最小者。輸出該編號與其被點的次數。",
    "第一行一個整數 n，第二行 n 個整數代表口味編號。", "一行兩個整數：口味編號與次數，以空白分隔。",
    "1 ≤ n ≤ 50000；1 ≤ 編號 ≤ 10^9。",
    "from collections import Counter\nn = int(input())\nc = Counter(map(int, input().split()))\nm = max(c.values())\nprint(min(k for k, v in c.items() if v == m), m)",
    ["7\n3 5 3 5 9 1 9\n", "1\n8\n"], mk, 3)

# 15
def mk(r, big):
    return f"{r.randint(500, 1000) if big else r.randint(1, 10)} {r.randint(1, 1000) if big else r.randint(1, 6)}\n"
def b15(s):
    from collections import deque as dq
    n, k = map(int, s.split())
    q = dq(range(1, n + 1))
    out = []
    while q:
        q.rotate(-(k - 1))
        out.append(q.popleft())
    return L(out) + "\n"
add(1, "圍圈淘汰賽", "n 位選手依編號 1 到 n 順時針圍成一圈。從 1 號開始報數 1、2、…，報到 k 的選手淘汰離場，並由下一位選手重新從 1 開始報數，如此繼續直到所有人都離場。請依序輸出被淘汰的選手編號。",
    "一行兩個整數 n、k。", "一行，依淘汰順序輸出 n 個編號，以空白分隔。", "1 ≤ n ≤ 1000；1 ≤ k ≤ 1000。",
    "n, k = map(int, input().split())\np = list(range(1, n + 1))\ni = 0\nout = []\nwhile p:\n    i = (i + k - 1) % len(p)\n    out.append(p.pop(i))\nprint(*out)",
    ["7 3\n", "1 5\n"], mk, 3, b15)

# ============================ 難度 2 (20 題) ============================
# 16
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 9)
    hi = 10**4 if big else 6
    return f"{n}\n{L(r.randint(-hi, hi) for _ in range(n))}\n"
def b16(s):
    a = list(map(int, s.split()))[1:]
    return f"{max(sum(a[i:j]) for i in range(len(a)) for j in range(i + 1, len(a) + 1))}\n"
add(2, "最賺錢的連續營業日", "小商店連續 n 天的每日損益 (正為賺、負為賠) 已記錄。請找出「至少包含 1 天」的連續區間，使區間損益總和最大，輸出該最大總和。",
    "第一行一個整數 n，第二行 n 個整數。", "一個整數，為最大區間總和。", "1 ≤ n ≤ 100000；|損益| ≤ 10000。",
    "n = int(input())\na = list(map(int, input().split()))\nbest = cur = a[0]\nfor x in a[1:]:\n    cur = max(x, cur + x)\n    best = max(best, cur)\nprint(best)",
    ["8\n3 -5 4 -1 2 -6 5 1\n", "3\n-4 -2 -9\n"], mk, 3, b16)

# 17
def mk(r, big):
    n = r.randint(1000, 5000) if big else r.randint(1, 6)
    hi = 10**6 if big else 12
    return f"{n} {r.randint(1, n * 3 if big else 8)}\n{L(r.randint(1, hi) for _ in range(n))}\n"
def b17(s):
    d = list(map(int, s.split()))
    n, k, a = d[0], d[1], d[2:]
    for L_ in range(max(a), 0, -1):
        if sum(x // L_ for x in a) >= k:
            return f"{L_}\n"
    return "0\n"
add(1 + 1, "木材裁切", "木工坊有 n 根原木，長度分別為 a1…an (皆為正整數)。老闆想切出至少 k 段「長度完全相同且為正整數」的木段 (每根原木可切成多段，剩餘不足的部分丟棄)。請求出這個統一長度最大可以是多少；若無論如何都切不出 k 段，輸出 0。",
    "第一行兩個整數 n、k；第二行 n 個整數 a1…an。", "一個整數，為最大長度或 0。", "1 ≤ n ≤ 50000；1 ≤ k ≤ 150000；1 ≤ ai ≤ 10^6。",
    "n, k = map(int, input().split())\na = list(map(int, input().split()))\nlo, hi = 0, max(a)\nwhile lo < hi:\n    mid = (lo + hi + 1) // 2\n    if sum(x // mid for x in a) >= k:\n        lo = mid\n    else:\n        hi = mid - 1\nprint(lo)",
    ["3 7\n10 15 8\n", "2 100\n3 4\n"], mk, 3, b17)

# 18
def mk(r, big):
    n = r.randint(2000, 5000) if big else r.randint(1, 9)
    hi = 10**9 if big else 15
    res = []
    for _ in range(n):
        s = r.randint(0, hi - 1)
        e = r.randint(s + 1, min(hi, s + (hi // 50 if big else 5)))
        res.append(f"{s} {e}")
    return f"{n}\n" + "\n".join(res) + "\n"
def b18(s):
    d = list(map(int, s.split()))
    n = d[0]
    iv = sorted((d[1 + 2 * i], d[2 + 2 * i]) for i in range(n))
    best = 0
    for mask in range(1 << n):
        ch = [iv[i] for i in range(n) if mask >> i & 1]
        if all(ch[i][1] <= ch[i + 1][0] for i in range(len(ch) - 1)):
            best = max(best, len(ch))
    return f"{best}\n"
add(2, "會議室排程", "一間會議室有 n 場預約申請，第 i 場在時刻 si 開始、時刻 ei 結束 (si < ei)。同一時間只能進行一場會議，但一場會議結束的時刻可以剛好是下一場開始的時刻。請算出最多能接受幾場申請。",
    "第一行一個整數 n；接著 n 行，每行兩個整數 si ei。", "一個整數，為最多可接受的場數。", "1 ≤ n ≤ 50000；0 ≤ si < ei ≤ 10^9。",
    "import sys\nd = list(map(int, sys.stdin.read().split()))\nn = d[0]\niv = sorted((d[2 + 2 * i], d[1 + 2 * i]) for i in range(n))\nlast = -1\ncnt = 0\nfor e, s in iv:\n    if s >= last:\n        cnt += 1\n        last = e\nprint(cnt)",
    ["5\n1 4\n3 5\n0 6\n5 7\n8 9\n", "2\n0 10\n2 3\n"], mk, 3, b18)

# 19
def mk(r, big):
    n = r.randint(80, 100) if big else r.randint(1, 8)
    w = r.randint(500, 1000) if big else r.randint(1, 15)
    mw = 200 if big else 8
    return f"{n} {w}\n" + "".join(f"{r.randint(1, mw)} {r.randint(1, 1000)}\n" for _ in range(n))
def b19(s):
    d = list(map(int, s.split()))
    n, W = d[0], d[1]
    it = [(d[2 + 2 * i], d[3 + 2 * i]) for i in range(n)]
    best = 0
    for m in range(1 << n):
        w = sum(it[i][0] for i in range(n) if m >> i & 1)
        if w <= W:
            best = max(best, sum(it[i][1] for i in range(n) if m >> i & 1))
    return f"{best}\n"
add(2, "登山背包", "登山者的背包最多能承重 W 公斤。現有 n 件物品，第 i 件重 wi 公斤、價值 vi，每件最多帶一次。請求出在不超過承重下可帶走的最大總價值。",
    "第一行兩個整數 n、W；接著 n 行，每行兩個整數 wi vi。", "一個整數，為最大總價值。", "1 ≤ n ≤ 100；1 ≤ W ≤ 1000；1 ≤ wi ≤ 1000；1 ≤ vi ≤ 1000。",
    "n, W = map(int, input().split())\ndp = [0] * (W + 1)\nfor _ in range(n):\n    w, v = map(int, input().split())\n    for c in range(W, w - 1, -1):\n        dp[c] = max(dp[c], dp[c - w] + v)\nprint(dp[W])",
    ["4 10\n5 60\n4 50\n6 70\n3 30\n", "2 3\n5 100\n4 90\n"], mk, 3, lambda s: b19("%s" % s.replace("\n", " ", 1)) if False else b19(s))

# 20
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 9)
    hi = 10**9 if big else 6
    return f"{n}\n{L(r.randint(1, hi) for _ in range(n))}\n"
def b20(s):
    a = list(map(int, s.split()))[1:]
    dp = [1] * len(a)
    for i in range(len(a)):
        for j in range(i):
            if a[j] < a[i]:
                dp[i] = max(dp[i], dp[j] + 1)
    return f"{max(dp)}\n"
add(2, "越走越高的路標", "山徑沿途有 n 個路標，高度依序為 h1…hn。小旅人想挑選若干路標 (保持原本的先後次序、不必相鄰)，使得挑到的高度「嚴格遞增」。請求出最多能挑幾個。",
    "第一行一個整數 n，第二行 n 個整數。", "一個整數，為最長嚴格遞增子序列長度。", "1 ≤ n ≤ 100000；1 ≤ hi ≤ 10^9。",
    "from bisect import bisect_left\nn = int(input())\ntails = []\nfor x in map(int, input().split()):\n    i = bisect_left(tails, x)\n    if i == len(tails):\n        tails.append(x)\n    else:\n        tails[i] = x\nprint(len(tails))",
    ["8\n5 2 8 6 3 6 9 7\n", "4\n4 4 4 4\n"], mk, 3, b20)

# 21
def mk(r, big):
    if big:
        return "".join(r.choice("abcd") for _ in range(r.randint(900, 1000))) + "\n" + "".join(r.choice("abcd") for _ in range(r.randint(900, 1000))) + "\n"
    return "".join(r.choice("abc") for _ in range(r.randint(1, 8))) + "\n" + "".join(r.choice("abc") for _ in range(r.randint(1, 8))) + "\n"
def b21(s):
    a, b = s.split()
    subs = set()
    for k in range(len(a) + 1):
        for c in itertools.combinations(range(len(a)), k):
            subs.add("".join(a[i] for i in c))
    def issub(t):
        it = iter(b)
        return all(ch in it for ch in t)
    return f"{max(len(t) for t in subs if issub(t))}\n"
add(2, "基因片段比對", "兩段基因序列由小寫字母組成。「共同子序列」是指能同時由兩段序列各刪去若干字元 (不改變剩餘字元順序) 後得到的字串。請求出最長共同子序列的長度。",
    "兩行，各為一個小寫字母字串。", "一個整數，為最長共同子序列長度。", "兩字串長度皆介於 1 到 1000。",
    "a = input().strip()\nb = input().strip()\nprev = [0] * (len(b) + 1)\nfor ch in a:\n    cur = [0]\n    for j, c2 in enumerate(b):\n        cur.append(prev[j] + 1 if ch == c2 else max(prev[j + 1], cur[j]))\n    prev = cur\nprint(prev[-1])",
    ["abcbdab\nbdcaba\n", "aaa\nbbb\n"], mk, 3, b21)

# 22
def mk(r, big):
    if big:
        return "".join(r.choice("abc") for _ in range(r.randint(450, 500))) + "\n" + "".join(r.choice("abc") for _ in range(r.randint(450, 500))) + "\n"
    return "".join(r.choice("ab") for _ in range(r.randint(1, 7))) + "\n" + "".join(r.choice("ab") for _ in range(r.randint(1, 7))) + "\n"
def b22(s):
    a, b = s.split()
    from functools import lru_cache
    @lru_cache(None)
    def f(i, j):
        if i == len(a):
            return len(b) - j
        if j == len(b):
            return len(a) - i
        if a[i] == b[j]:
            return f(i + 1, j + 1)
        return 1 + min(f(i + 1, j), f(i, j + 1), f(i + 1, j + 1))
    return f"{f(0, 0)}\n"
add(2, "拼字修正器", "輸入法要把單字 A 改成單字 B，每一步可以：在任意位置插入一個字母、刪除一個字母，或把一個字母換成另一個字母。請求出最少需要幾步。",
    "兩行，各為一個小寫字母字串 A 與 B。", "一個整數，為最少步數。", "兩字串長度皆介於 1 到 500。",
    "a = input().strip()\nb = input().strip()\nprev = list(range(len(b) + 1))\nfor i, ca in enumerate(a, 1):\n    cur = [i]\n    for j, cb in enumerate(b, 1):\n        cur.append(min(prev[j] + 1, cur[j - 1] + 1, prev[j - 1] + (ca != cb)))\n    prev = cur\nprint(prev[-1])",
    ["kitten\nsitting\n", "abc\nabc\n"], mk, 3, b22)

# 23
def mk(r, big):
    R_, C_ = (r.randint(100, 150), r.randint(100, 150)) if big else (r.randint(1, 6), r.randint(2, 6))
    p = 0.28 if big else 0.3
    g = [["#" if r.random() < p else "." for _ in range(C_)] for _ in range(R_)]
    cells = [(i, j) for i in range(R_) for j in range(C_)]
    a, b = r.sample(cells, 2)
    g[a[0]][a[1]] = "S"
    g[b[0]][b[1]] = "E"
    return f"{R_} {C_}\n" + "\n".join("".join(x) for x in g) + "\n"
def b23(s):
    t = s.split()
    R_, C_ = int(t[0]), int(t[1])
    g = t[2:]
    INF = 10**9
    d = [[INF] * C_ for _ in range(R_)]
    for i in range(R_):
        for j in range(C_):
            if g[i][j] == "S":
                d[i][j] = 0
            if g[i][j] == "E":
                e = (i, j)
    ch = True
    while ch:
        ch = False
        for i in range(R_):
            for j in range(C_):
                if g[i][j] == "#":
                    continue
                for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    a, b = i + di, j + dj
                    if 0 <= a < R_ and 0 <= b < C_ and d[a][b] + 1 < d[i][j]:
                        d[i][j] = d[a][b] + 1
                        ch = True
    return f"{d[e[0]][e[1]] if d[e[0]][e[1]] < INF else -1}\n"
add(2, "地下迷宮", "地下迷宮是 R 列 C 欄的方格圖：S 為起點、E 為出口、. 為可走的空地、# 為牆。每步可以往上、下、左、右移動到相鄰的非牆格子。請求出由 S 走到 E 的最少步數；若走不到，輸出 -1。圖中恰有一個 S 與一個 E。",
    "第一行兩個整數 R、C；接著 R 行，每行 C 個字元。", "一個整數，為最少步數或 -1。", "2 ≤ R·C 且 1 ≤ R, C ≤ 300。",
    """
import sys
from collections import deque
d = sys.stdin.read().split()
R, C = int(d[0]), int(d[1])
g = d[2:2 + R]
for i in range(R):
    for j in range(C):
        if g[i][j] == 'S':
            s = (i, j)
dist = [[-1] * C for _ in range(R)]
dist[s[0]][s[1]] = 0
q = deque([s])
ans = -1
while q:
    i, j = q.popleft()
    if g[i][j] == 'E':
        ans = dist[i][j]
        break
    for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
        if 0 <= a < R and 0 <= b < C and g[a][b] != '#' and dist[a][b] < 0:
            dist[a][b] = dist[i][j] + 1
            q.append((a, b))
print(ans)
""", ["3 4\nS.#.\n..#E\n#...\n", "2 3\nS#E\n.#.\n"], mk, 3, b23)

# 24
def mk(r, big):
    if big:
        v = [999999999989, 999983 * 999979, 2**39, r.randint(10**11, 10**12), r.randint(1, 10**12)]
        return f"{len(v)}\n" + "\n".join(map(str, v)) + "\n"
    t = r.randint(1, 4)
    return f"{t}\n" + "\n".join(str(r.randint(1, 3000)) for _ in range(t)) + "\n"
def b24(s):
    d = s.split()
    out = []
    for x in map(int, d[1:]):
        fs = []
        m = x
        for p in range(2, x + 1):
            e = 0
            while m % p == 0:
                m //= p
                e += 1
            if e:
                fs.append((p, e))
        out.append(" * ".join(f"{p}^{e}" if e > 1 else str(p) for p, e in fs) if fs else "1")
    return "\n".join(out) + "\n"
add(2, "質因數拆解", "請把每個正整數 N 分解成質因數乘積，並以固定格式輸出：質因數由小到大排列，以「 * 」(星號前後各一個空白) 連接；某質數出現 e ≥ 2 次寫成 p^e，只出現一次就直接寫 p。N = 1 時輸出 1。",
    "第一行一個整數 T 代表詢問數；接著 T 行，每行一個整數 N。", "共 T 行，每行為對應的分解結果。", "1 ≤ T ≤ 5；1 ≤ N ≤ 10^12。",
    """
def f(n):
    if n == 1:
        return "1"
    parts = []
    p = 2
    while p * p <= n:
        if n % p == 0:
            e = 0
            while n % p == 0:
                n //= p
                e += 1
            parts.append(f"{p}^{e}" if e > 1 else str(p))
        p += 1 if p == 2 else 2
    if n > 1:
        parts.append(str(n))
    return " * ".join(parts)
t = int(input())
for _ in range(t):
    print(f(int(input())))
""", ["3\n360\n97\n1\n", "2\n1024\n30030\n"], mk, 3, b24)

# 25
def mk(r, big):
    t = r.randint(500, 1000) if big else r.randint(1, 5)
    lines = []
    for _ in range(t):
        if big:
            lines.append(f"{r.randint(0, 10**9)} {r.randint(0, 10**18)} {r.randint(1, 10**9)}")
        else:
            lines.append(f"{r.randint(0, 20)} {r.randint(0, 15)} {r.randint(1, 30)}")
    return f"{t}\n" + "\n".join(lines) + "\n"
def b25(s):
    d = list(map(int, s.split()))
    out = []
    for i in range(d[0]):
        a, b, m = d[1 + 3 * i:4 + 3 * i]
        x = 1 % m
        for _ in range(b):
            x = x * a % m
        out.append(x)
    return "\n".join(map(str, out)) + "\n"
add(2, "加密盒子", "密碼盒的鑰匙是 a 的 b 次方除以 m 的餘數 (規定 0^0 = 1，再取餘數)。b 可能大到無法逐次相乘，請對每筆資料輸出 a^b mod m。",
    "第一行一個整數 T；接著 T 行，每行三個整數 a b m。", "共 T 行，每行一個整數。", "1 ≤ T ≤ 1000；0 ≤ a ≤ 10^9；0 ≤ b ≤ 10^18；1 ≤ m ≤ 10^9。",
    "t = int(input())\nfor _ in range(t):\n    a, b, m = map(int, input().split())\n    print(pow(a, b, m))",
    ["3\n2 10 1000\n7 0 5\n5 3 1\n", "1\n3 200 13\n"], mk, 3, b25)

# 26
def mk(r, big):
    n = r.randint(10, 20) if big else r.randint(1, 4)
    amt = r.randint(5000, 10000) if big else r.randint(0, 20)
    ds = r.sample(range(1, 300 if big else 8), n if not big else n)
    if not big:
        ds = r.sample(range(1, 8), n)
    return f"{n} {amt}\n{L(ds)}\n"
def b26(s):
    d = list(map(int, s.split()))
    n, amt, ds = d[0], d[1], d[2:]
    def f(i, rem):
        if rem == 0:
            return 1
        if i == len(ds):
            return 0
        t = 0
        k = 0
        while k * ds[i] <= rem:
            t += f(i + 1, rem - k * ds[i])
            k += 1
        return t
    return f"{f(0, amt) % MOD}\n"
add(2, "禮盒組合", "禮品店有 n 種面額不同的禮券 (每種數量不限)，面額各不相同。要湊出總額剛好 A 元，且「只看每種禮券用了幾張、不管順序」，共有幾種不同的組合？答案對 1000000007 取餘數。A = 0 時有 1 種 (什麼都不拿)。",
    "第一行兩個整數 n、A；第二行 n 個相異的正整數代表面額。", "一個整數，為組合數 mod 1000000007。", "1 ≤ n ≤ 20；0 ≤ A ≤ 10000；1 ≤ 面額 ≤ 300。",
    "n, a = map(int, input().split())\nds = list(map(int, input().split()))\ndp = [0] * (a + 1)\ndp[0] = 1\nfor d in ds:\n    for v in range(d, a + 1):\n        dp[v] = (dp[v] + dp[v - d]) % 1000000007\nprint(dp[a])",
    ["3 10\n1 2 5\n", "2 7\n2 4\n"], mk, 3, b26)

# 27
def mk(r, big):
    n = r.randint(5, 10) if big else r.randint(1, 4)
    amt = r.randint(8000, 10000) if big else r.randint(0, 30)
    ds = r.sample(range(2 if r.random() < 0.5 else 1, 400 if big else 12), n)
    return f"{n} {amt}\n{L(ds)}\n"
def b27(s):
    d = list(map(int, s.split()))
    n, amt, ds = d[0], d[1], d[2:]
    seen = {0: 0}
    fr = [0]
    while fr and amt not in seen:
        nx = []
        for v in fr:
            for c in ds:
                if v + c <= amt and v + c not in seen:
                    seen[v + c] = seen[v] + 1
                    nx.append(v + c)
        fr = nx
    return f"{seen.get(amt, -1)}\n"
add(2, "不規則面額找零", "某國硬幣面額很奇特 (例如 1、7、10)，不能保證每次拿最大面額就最省。請用 n 種面額 (每種數量不限) 湊出剛好 A 元，求最少硬幣數；若無法湊出，輸出 -1。",
    "第一行兩個整數 n、A；第二行 n 個相異的正整數代表面額。", "一個整數，為最少硬幣數或 -1。", "1 ≤ n ≤ 10；0 ≤ A ≤ 10000；1 ≤ 面額 ≤ 400。",
    "n, a = map(int, input().split())\nds = list(map(int, input().split()))\nINF = 10 ** 9\ndp = [0] + [INF] * a\nfor v in range(1, a + 1):\n    for d in ds:\n        if d <= v and dp[v - d] + 1 < dp[v]:\n            dp[v] = dp[v - d] + 1\nprint(dp[a] if dp[a] < INF else -1)",
    ["3 14\n1 7 10\n", "2 7\n4 6\n"], mk, 3, b27)

# 28
def mk(r, big):
    n = r.randint(2000, 4000) if big else r.randint(1, 6)
    perm = list(range(1, n + 1))
    r.shuffle(perm)
    ed = set()
    m = r.randint(n, 2 * n) if big else r.randint(0, 8)
    for _ in range(m):
        if n < 2:
            break
        i, j = sorted(r.sample(range(n), 2))
        ed.add((perm[i], perm[j]))
    ed = sorted(ed)
    if r.random() < (0.4 if not big else 0.3) and ed:
        u, v = r.choice(ed)
        ed.append((v, u))
    r.shuffle(ed)
    return f"{n} {len(ed)}\n" + "".join(f"{u} {v}\n" for u, v in ed)
def b28(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    ed = [(d[2 + 2 * i], d[3 + 2 * i]) for i in range(m)]
    for p in itertools.permutations(range(1, n + 1)):
        pos = {v: i for i, v in enumerate(p)}
        if all(pos[u] < pos[v] for u, v in ed):
            return L(p) + "\n"
    return "CYCLE\n"
add(2, "課程修習順序", "某系有 n 門課 (編號 1…n) 與 m 條先修規定「u v」，表示修 v 之前必須先修過 u。學生一次只修一門課。為了讓答案唯一，規定「每一步都在目前可修的課之中選編號最小者」。請輸出修完所有課的順序；若先修規定互相矛盾而無法修完，輸出 CYCLE。",
    "第一行兩個整數 n、m；接著 m 行，每行兩個整數 u v。", "一行 n 個整數 (以空白分隔)，或字串 CYCLE。", "1 ≤ n ≤ 20000；0 ≤ m ≤ 40000；規定中沒有 u = v，也沒有重複的規定。",
    """
import sys, heapq
d = list(map(int, sys.stdin.read().split()))
n, m = d[0], d[1]
g = [[] for _ in range(n + 1)]
deg = [0] * (n + 1)
for i in range(m):
    u, v = d[2 + 2 * i], d[3 + 2 * i]
    g[u].append(v)
    deg[v] += 1
h = [i for i in range(1, n + 1) if deg[i] == 0]
heapq.heapify(h)
out = []
while h:
    x = heapq.heappop(h)
    out.append(x)
    for y in g[x]:
        deg[y] -= 1
        if deg[y] == 0:
            heapq.heappush(h, y)
print(*out if len(out) == n else ["CYCLE"])
""", ["5 4\n3 1\n3 2\n2 4\n5 4\n", "3 3\n1 2\n2 3\n3 1\n"], mk, 3, b28)

# 29
def mk(r, big):
    return f"{r.randint(5, 6) if big else r.randint(1, 4)}\n"
def b29(s):
    n = int(s)
    res = []
    for p in itertools.product("()", repeat=2 * n):
        bal = 0
        ok = True
        for c in p:
            bal += 1 if c == "(" else -1
            if bal < 0:
                ok = False
                break
        if ok and bal == 0:
            res.append("".join(p))
    return "\n".join(sorted(res)) + "\n"
add(2, "括號燈串", "節慶燈串由 n 個「(」與 n 個「)」排成，且必須是合法括號序列 (任何前綴中「(」數量都不少於「)」，整串兩者數量相等)。請依字典序由小到大 (規定「(」小於「)」) 列出所有合法燈串，每行一串。",
    "一行一個整數 n。", "每行一個合法括號字串，依字典序遞增排列。", "1 ≤ n ≤ 6。",
    "n = int(input())\nres = []\ndef go(s, o, c):\n    if o == n and c == n:\n        res.append(s)\n        return\n    if o < n:\n        go(s + '(', o + 1, c)\n    if c < o:\n        go(s + ')', o, c + 1)\ngo('', 0, 0)\nprint('\\n'.join(res))",
    ["3\n", "1\n"], mk, 2, b29)

# 30
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 7)
    hi = 10**6 if big else 3
    a = [r.randint(1, hi) for _ in range(n)]
    if not big and r.random() < 0.3:
        a.sort(reverse=True)
    return f"{n}\n{L(a)}\n"
def b30(s):
    d = list(map(int, s.split()))
    a = tuple(d[1:])
    bigger = sorted(set(itertools.permutations(a)))
    i = bigger.index(a)
    return (L(bigger[i + 1]) if i + 1 < len(bigger) else "LAST") + "\n"
add(2, "下一個排列", "一排 n 張編號牌 (編號可能重複)。把這些牌的所有「不同排列方式」依字典序 (逐一比較數字) 由小到大排序，請輸出目前排列的下一個排列；若目前已是最後一個，輸出 LAST。",
    "第一行一個整數 n，第二行 n 個整數。", "一行 n 個整數，或字串 LAST。", "1 ≤ n ≤ 100000；1 ≤ 編號 ≤ 10^6。",
    "n = int(input())\na = list(map(int, input().split()))\ni = n - 2\nwhile i >= 0 and a[i] >= a[i + 1]:\n    i -= 1\nif i < 0:\n    print('LAST')\nelse:\n    j = n - 1\n    while a[j] <= a[i]:\n        j -= 1\n    a[i], a[j] = a[j], a[i]\n    a[i + 1:] = a[i + 1:][::-1]\n    print(*a)",
    ["4\n1 3 2 2\n", "3\n3 2 1\n"], mk, 3, b30)

# 31
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 9)
    hi = 100 if big else 5
    return f"{n} {r.randint(2, 2 * hi)}\n{L(r.randint(1, hi) for _ in range(n))}\n"
def b31(s):
    d = list(map(int, s.split()))
    n, k, a = d[0], d[1], d[2:]
    return f"{sum(1 for i in range(n) for j in range(i + 1, n) if a[i] + a[j] == k)}\n"
add(2, "雙人組隊", "體育課有 n 位同學，第 i 位的體能值為 ai。老師想挑兩位同學 (以位置 i < j 區分，值相同的不同同學視為不同人) 組成一隊，且兩人體能值總和剛好等於 K。請問共有幾種組隊方式？",
    "第一行兩個整數 n、K；第二行 n 個整數。", "一個整數，為組隊方式數。", "1 ≤ n ≤ 100000；1 ≤ ai ≤ 10^9；2 ≤ K ≤ 2×10^9。",
    "from collections import Counter\nn, k = map(int, input().split())\nc = Counter(map(int, input().split()))\ntot = 0\nfor x, v in c.items():\n    y = k - x\n    if x < y:\n        tot += v * c.get(y, 0)\n    elif x == y:\n        tot += v * (v - 1) // 2\nprint(tot)",
    ["6 7\n3 4 4 3 5 2\n", "2 100\n1 2\n"], mk, 3, b31)

# 32
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 8)
    m = r.randint(5000, 10000) if big else r.randint(0, 8)
    ops = []
    for _ in range(m):
        l = r.randint(1, n)
        ops.append(f"{l} {r.randint(l, n)} {r.randint(-1000, 1000)}")
    return f"{n} {m}\n" + "".join(o + "\n" for o in ops)
def b32(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    a = [0] * n
    for i in range(m):
        l, rr, v = d[2 + 3 * i:5 + 3 * i]
        for j in range(l - 1, rr):
            a[j] += v
    return L(a) + "\n"
add(2, "花圃灑水紀錄", "花圃有 n 個位置，一開始每個位置的水量都是 0。接著進行 m 次操作，每次「l r v」表示讓位置 l 到 r (含兩端) 的每一格水量都增加 v (v 可為負數表示蒸發)。請輸出全部操作完成後每個位置的水量。",
    "第一行兩個整數 n、m；接著 m 行，每行三個整數 l r v。", "一行 n 個整數，以空白分隔。", "1 ≤ n, m ≤ 100000；1 ≤ l ≤ r ≤ n；|v| ≤ 1000。",
    "import sys\nd = list(map(int, sys.stdin.read().split()))\nn, m = d[0], d[1]\ndf = [0] * (n + 2)\nfor i in range(m):\n    l, r, v = d[2 + 3 * i:5 + 3 * i]\n    df[l] += v\n    df[r + 1] -= v\ncur = 0\nout = []\nfor i in range(1, n + 1):\n    cur += df[i]\n    out.append(cur)\nprint(*out)",
    ["5 3\n1 3 2\n2 5 -1\n4 4 10\n", "3 1\n1 3 5\n"], mk, 3, b32)

# 33
def mk(r, big):
    n = r.randint(150, 200) if big else r.randint(3, 8)
    k = r.randint(500, 1000) if big else r.randint(0, 6)
    return f"{n} {k}\n{''.join(r.choice('01') for _ in range(n))}\n"
add(2, "環形燈號演化", "n 盞燈排成環形 (第 n 盞的右邊是第 1 盞)，每盞燈為亮 (1) 或暗 (0)。每一秒所有燈同時更新：對每盞燈，看「左鄰、自己、右鄰」這三盞燈中亮的盞數，若恰好是 2 盞，下一秒這盞燈就是亮，否則為暗。請輸出 k 秒後的燈號。",
    "第一行兩個整數 n、k；第二行為長度 n 的 0/1 字串。", "一行長度 n 的 0/1 字串。", "3 ≤ n ≤ 200；0 ≤ k ≤ 1000。",
    "n, k = map(int, input().split())\ns = [int(c) for c in input().strip()]\nfor _ in range(k):\n    s = [1 if s[i - 1] + s[i] + s[(i + 1) % n] == 2 else 0 for i in range(n)]\nprint(''.join(map(str, s)))",
    ["6 2\n110100\n", "4 0\n1010\n"], mk, 3)

# 34
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 9)
    hi = 8 if big else 3
    a = [r.randint(0 if not big else 1, hi) for _ in range(n)]
    if big and r.random() < 0.5:
        a[r.randint(0, n - 2)] = 0
    return f"{n}\n{L(a)}\n"
def b34(s):
    d = list(map(int, s.split()))
    n, a = d[0], d[1:]
    INF = 10**9
    dp = [INF] * n
    dp[0] = 0
    for i in range(n):
        for j in range(1, a[i] + 1):
            if i + j < n:
                dp[i + j] = min(dp[i + j], dp[i] + 1)
    return f"{dp[-1] if dp[-1] < INF else -1}\n"
add(2, "跳石過河", "河中有 n 塊石頭排成一列，位置 0 到 n-1。站在第 i 塊石頭時，一次可以向前跳 1 到 ai 塊 (ai 可能為 0，表示無法再跳)。從第 0 塊出發，請求出跳到第 n-1 塊所需的最少跳躍次數；若跳不到，輸出 -1。n = 1 時答案為 0。",
    "第一行一個整數 n，第二行 n 個非負整數 a0…a(n-1)。", "一個整數，為最少跳躍次數或 -1。", "1 ≤ n ≤ 100000；0 ≤ ai ≤ 10^5。",
    "n = int(input())\na = list(map(int, input().split()))\nfar = cur = j = 0\nok = n == 1\nfor i in range(n - 1):\n    far = max(far, i + a[i])\n    if i == cur:\n        if far <= i:\n            break\n        j += 1\n        cur = far\n        if cur >= n - 1:\n            ok = True\n            break\nprint(j if ok else -1)",
    ["6\n2 3 1 1 4 1\n", "4\n1 0 5 5\n"], mk, 3, b34)

# 35
def mk(r, big):
    n = r.randint(3000, 5000) if big else r.randint(1, 6)
    return f"{n}\n{L(r.randint(1, 10**4 if big else 9) for _ in range(n))}\n"
def b35(s):
    a = tuple(sorted(map(int, s.split()[1:])))
    from functools import lru_cache
    @lru_cache(None)
    def f(t):
        if len(t) == 1:
            return 0
        best = None
        for i in range(len(t)):
            for j in range(i + 1, len(t)):
                nt = list(t)
                x, y = nt[i], nt[j]
                del nt[j]
                del nt[i]
                nt.append(x + y)
                c = x + y + f(tuple(sorted(nt)))
                best = c if best is None or c < best else best
        return best
    return f"{f(a)}\n"
add(2, "合併沙堆", "沙灘上有 n 堆沙，第 i 堆重 ai。每次可以選任意兩堆合併成一堆，花費的力氣等於這兩堆重量的總和。合併到只剩一堆為止，請求出最少的總花費。若一開始只有 1 堆，花費為 0。",
    "第一行一個整數 n，第二行 n 個正整數。", "一個整數，為最少總花費。", "1 ≤ n ≤ 50000；1 ≤ ai ≤ 10^4。",
    "import heapq\nn = int(input())\nh = list(map(int, input().split()))\nheapq.heapify(h)\ntot = 0\nwhile len(h) > 1:\n    x = heapq.heappop(h)\n    y = heapq.heappop(h)\n    tot += x + y\n    heapq.heappush(h, x + y)\nprint(tot)",
    ["4\n4 3 2 6\n", "1\n100\n"], mk, 3, b35)

# ============================ 難度 3 (15 題) ============================
# 36
def mk(r, big):
    n = r.randint(3000, 5000) if big else r.randint(1, 7)
    m = r.randint(8000, 15000) if big else r.randint(0, 12)
    return f"{n} {m}\n" + "".join(f"{r.randint(1, n)} {r.randint(1, n)} {r.randint(1, 1000)}\n" for _ in range(m))
def b36(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    INF = float("inf")
    dist = [INF] * (n + 1)
    dist[1] = 0
    for _ in range(n):
        for i in range(m):
            u, v, w = d[2 + 3 * i:5 + 3 * i]
            if dist[u] + w < dist[v]:
                dist[v] = dist[u] + w
    return L(dist[i] if dist[i] < INF else -1 for i in range(1, n + 1)) + "\n"
add(3, "快遞最短路線", "城市有 n 個配送站 (編號 1…n) 與 m 條單向道路「u v w」，表示可從 u 開到 v，耗時 w 分鐘。倉庫在 1 號站。請求出倉庫到每個站的最短耗時；到不了的站輸出 -1。",
    "第一行兩個整數 n、m；接著 m 行，每行三個整數 u v w。", "一行 n 個整數，依序為站 1…n 的最短耗時 (到不了為 -1)，以空白分隔。", "1 ≤ n ≤ 20000；0 ≤ m ≤ 60000；1 ≤ w ≤ 1000。",
    """
import sys, heapq
d = list(map(int, sys.stdin.read().split()))
n, m = d[0], d[1]
g = [[] for _ in range(n + 1)]
for i in range(m):
    u, v, w = d[2 + 3 * i:5 + 3 * i]
    g[u].append((v, w))
INF = float('inf')
dist = [INF] * (n + 1)
dist[1] = 0
h = [(0, 1)]
while h:
    dd, u = heapq.heappop(h)
    if dd > dist[u]:
        continue
    for v, w in g[u]:
        if dd + w < dist[v]:
            dist[v] = dd + w
            heapq.heappush(h, (dist[v], v))
print(*[dist[i] if dist[i] < INF else -1 for i in range(1, n + 1)])
""", ["4 4\n1 2 5\n1 3 2\n3 2 1\n2 4 3\n", "3 1\n2 3 4\n"], mk, 3, b36)

# 37
def mk(r, big):
    n = r.randint(2000, 4000) if big else r.randint(1, 6)
    m = r.randint(2 * n, 5 * n) if big else r.randint(0, 9)
    ed = []
    if big and r.random() < 0.8:
        for i in range(2, n + 1):
            ed.append((r.randint(1, i - 1), i))
    for _ in range(m):
        if n >= 2:
            a, b = r.sample(range(1, n + 1), 2)
            ed.append((a, b))
    return f"{n} {len(ed)}\n" + "".join(f"{a} {b} {r.randint(1, 10**4 if big else 9)}\n" for a, b in ed)
def b37(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    ed = [d[2 + 3 * i:5 + 3 * i] for i in range(m)]
    best = None
    for comb in itertools.combinations(ed, n - 1):
        lab = list(range(n + 1))
        ok = True
        for u, v, w in comb:
            a, b = lab[u], lab[v]
            if a == b:
                ok = False
                break
            lab = [a if x == b else x for x in lab]
        if ok:
            c = sum(e[2] for e in comb)
            best = c if best is None or c < best else best
    return f"{best if best is not None else 'DISCONNECTED'}\n"
add(3, "鋪設光纖", "n 個社區 (編號 1…n) 之間有 m 條可鋪設的雙向光纖，「u v c」表示連接 u 與 v 的造價為 c。請選出一些光纖，讓所有社區彼此連通，並使總造價最小，輸出最小總造價；若即使全部鋪設也無法讓所有社區連通，輸出 DISCONNECTED。n = 1 時造價為 0。",
    "第一行兩個整數 n、m；接著 m 行，每行三個整數 u v c。", "一個整數，或字串 DISCONNECTED。", "1 ≤ n ≤ 20000；0 ≤ m ≤ 100000；1 ≤ c ≤ 10000；u ≠ v (可能有重複的線路)。",
    """
import sys
d = list(map(int, sys.stdin.read().split()))
n, m = d[0], d[1]
ed = sorted((d[4 + 3 * i], d[2 + 3 * i], d[3 + 3 * i]) for i in range(m))
p = list(range(n + 1))
def find(x):
    while p[x] != x:
        p[x] = p[p[x]]
        x = p[x]
    return x
tot = cnt = 0
for c, u, v in ed:
    a, b = find(u), find(v)
    if a != b:
        p[a] = b
        tot += c
        cnt += 1
print(tot if cnt == n - 1 else 'DISCONNECTED')
""", ["4 5\n1 2 3\n2 3 1\n1 3 2\n3 4 7\n2 4 4\n", "3 1\n1 2 5\n"], mk, 3, b37)

# 38
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 8)
    return f"{n}\n" + "".join(f"{r.randint(max(1, i - 3) if big and r.random() < 0.7 else 1, i - 1)} {i} {r.randint(1, 1000)}\n" for i in range(2, n + 1))
def b38(s):
    d = list(map(int, s.split()))
    n = d[0]
    INF = float("inf")
    D = [[INF] * (n + 1) for _ in range(n + 1)]
    for i in range(1, n + 1):
        D[i][i] = 0
    for i in range(n - 1):
        u, v, w = d[1 + 3 * i:4 + 3 * i]
        D[u][v] = D[v][u] = w
    for k in range(1, n + 1):
        for i in range(1, n + 1):
            for j in range(1, n + 1):
                if D[i][k] + D[k][j] < D[i][j]:
                    D[i][j] = D[i][k] + D[k][j]
    return f"{max(max(row[1:]) for row in D[1:])}\n"
add(3, "輸電網路最長距離", "一個輸電網路共有 n 座電塔 (編號 1…n)，以 n-1 條輸電線連成一棵樹，「u v w」表示 u 與 v 之間的線長為 w。任兩座電塔之間有唯一路徑。請求出網路中「距離最遠的兩座電塔」之間的路徑長度 (各線長之和)。n = 1 時答案為 0。",
    "第一行一個整數 n；接著 n-1 行，每行三個整數 u v w。", "一個整數，為最長路徑長度。", "1 ≤ n ≤ 100000；1 ≤ w ≤ 1000。",
    """
import sys
d = list(map(int, sys.stdin.read().split()))
n = d[0]
g = [[] for _ in range(n + 1)]
for i in range(n - 1):
    u, v, w = d[1 + 3 * i:4 + 3 * i]
    g[u].append((v, w))
    g[v].append((u, w))
def far(s):
    dist = [-1] * (n + 1)
    dist[s] = 0
    st = [s]
    while st:
        x = st.pop()
        for y, w in g[x]:
            if dist[y] < 0:
                dist[y] = dist[x] + w
                st.append(y)
    b = max(range(1, n + 1), key=lambda i: dist[i])
    return b, dist[b]
a, _ = far(1)
print(far(a)[1])
""", ["5\n1 2 4\n2 3 3\n2 4 5\n1 5 2\n", "1\n"], mk, 3, b38)

# 39
def mk(r, big):
    R_, C_ = (r.randint(150, 200), r.randint(150, 200)) if big else (r.randint(1, 5), r.randint(1, 5))
    p = 0.05 if big else 0.2
    g = [["#" if r.random() < p else "." for _ in range(C_)] for _ in range(R_)]
    if r.random() < 0.9:
        g[0][0] = g[R_ - 1][C_ - 1] = "."
    return f"{R_} {C_}\n" + "\n".join("".join(x) for x in g) + "\n"
def b39(s):
    t = s.split()
    R_, C_ = int(t[0]), int(t[1])
    g = t[2:]
    def f(i, j):
        if i >= R_ or j >= C_ or g[i][j] == "#":
            return 0
        if i == R_ - 1 and j == C_ - 1:
            return 1
        return f(i + 1, j) + f(i, j + 1)
    return f"{f(0, 0) % MOD}\n"
add(3, "棋盤送貨", "R 列 C 欄的棋盤上，. 是空地、# 是障礙。送貨員由左上角 (第 1 列第 1 欄) 出發，每步只能往右或往下走一格，且不能踩到障礙，目標是右下角。請算出不同路線的條數，對 1000000007 取餘數。若起點或終點是障礙，答案為 0。",
    "第一行兩個整數 R、C；接著 R 行，每行 C 個字元 (. 或 #)。", "一個整數，為路線數 mod 1000000007。", "1 ≤ R, C ≤ 500。",
    """
import sys
d = sys.stdin.read().split()
R, C = int(d[0]), int(d[1])
g = d[2:2 + R]
M = 1000000007
prev = [0] * C
for i in range(R):
    cur = [0] * C
    for j in range(C):
        if g[i][j] == '#':
            continue
        if i == 0 and j == 0:
            cur[j] = 1
        else:
            cur[j] = (prev[j] + (cur[j - 1] if j else 0)) % M
    prev = cur
print(prev[C - 1] % M)
""", ["3 3\n...\n.#.\n...\n", "2 2\n.#\n#.\n"], mk, 3, b39)

# 40
def mk(r, big):
    if big:
        return "".join(r.choice(r.choice(["ab", "abc", "abcdefg"])) for _ in range(1000)) + "\n"
    return "".join(r.choice("ab") for _ in range(r.randint(1, 10))) + "\n"
def b40(s):
    t = s.strip()
    n = len(t)
    best = n
    for mask in range(1 << (n - 1)):
        cuts = [0] + [i + 1 for i in range(n - 1) if mask >> i & 1] + [n]
        if all(t[cuts[i]:cuts[i + 1]] == t[cuts[i]:cuts[i + 1]][::-1] for i in range(len(cuts) - 1)):
            best = min(best, len(cuts) - 2)
    return f"{best}\n"
add(3, "回文拆字", "一個字串可以切成若干段連續子字串，若每一段本身都是回文 (正讀反讀相同)，這種切法稱為合法。請求出把給定字串切成合法段落所需的最少「切割刀數」(整串本身已是回文時為 0 刀)。",
    "一行一個小寫字母字串。", "一個整數，為最少切割次數。", "字串長度 1 到 1000。",
    "s = input().strip()\nn = len(s)\npal = [[False] * n for _ in range(n)]\ndp = [0] * n\nfor r in range(n):\n    best = r\n    for l in range(r + 1):\n        if s[l] == s[r] and (r - l < 2 or pal[l + 1][r - 1]):\n            pal[l][r] = True\n            best = 0 if l == 0 else min(best, dp[l - 1] + 1)\n    dp[r] = best\nprint(dp[n - 1])",
    ["aabaa\n", "abcde\n"], mk, 3, b40)

# 41
def mk(r, big):
    n = 12 if big else r.randint(1, 6)
    m = [[0 if i == j else r.randint(1, 100 if big else 9) for j in range(n)] for i in range(n)]
    return f"{n}\n" + "".join(L(row) + "\n" for row in m)
def b41(s):
    d = list(map(int, s.split()))
    n = d[0]
    m = [d[1 + i * n:1 + (i + 1) * n] for i in range(n)]
    if n == 1:
        return "0\n"
    return f"{min(sum(m[a][b] for a, b in zip((0,) + p, p + (0,))) for p in itertools.permutations(range(1, n)))}\n"
add(3, "業務員巡迴", "業務員從 1 號城市出發，要恰好拜訪其餘每座城市一次，最後回到 1 號城市。城市間由 i 到 j 的車資由 n×n 的表格給定 (來回車資可能不同)。請求出最小總車資。n = 1 時答案為 0。",
    "第一行一個整數 n；接著 n 行，每行 n 個整數，第 i 行第 j 個數為由 i 到 j 的車資 (對角線為 0)。", "一個整數，為最小總車資。", "1 ≤ n ≤ 12；車資為 1 到 100 的整數 (i ≠ j)。",
    """
import sys
d = list(map(int, sys.stdin.read().split()))
n = d[0]
c = [d[1 + i * n:1 + (i + 1) * n] for i in range(n)]
INF = float('inf')
full = 1 << n
dp = [[INF] * n for _ in range(full)]
dp[1][0] = 0
for mask in range(1, full, 2):
    for last in range(n):
        v = dp[mask][last]
        if v == INF:
            continue
        for nx in range(n):
            if not mask >> nx & 1:
                nm = mask | 1 << nx
                if v + c[last][nx] < dp[nm][nx]:
                    dp[nm][nx] = v + c[last][nx]
print(min(dp[full - 1][i] + c[i][0] for i in range(n)) if n > 1 else 0)
""", ["3\n0 5 9\n4 0 2\n8 3 0\n", "1\n0\n"], mk, 3, b41)

# 42
def mk(r, big):
    k = r.randint(3, 4) if big else r.randint(1, 3)
    hi = 10**6 if big else 20
    ms = []
    while len(ms) < k:
        x = r.randint(2, hi)
        if all(math.gcd(x, y) == 1 for y in ms):
            ms.append(x)
    return f"{k}\n" + "".join(f"{r.randint(0, m - 1)} {m}\n" for m in ms)
def b42(s):
    d = list(map(int, s.split()))
    k = d[0]
    rs = [(d[1 + 2 * i], d[2 + 2 * i]) for i in range(k)]
    M = 1
    for _, m in rs:
        M *= m
    return f"{next(x for x in range(M) if all(x % m == a for a, m in rs))}\n"
add(3, "神秘倉庫密碼", "密碼 x 是一個非負整數，滿足 k 條同餘條件：x 除以 mi 的餘數為 ri。保證各 mi 兩兩互質 (最大公因數為 1)，因此解必存在。請輸出最小的非負整數 x。注意 x 可能超過 64 位元整數範圍。",
    "第一行一個整數 k；接著 k 行，每行兩個整數 ri mi。", "一個整數，為最小非負解 x。", "1 ≤ k ≤ 4；2 ≤ mi ≤ 10^6；0 ≤ ri < mi。",
    "k = int(input())\nx, M = 0, 1\nfor _ in range(k):\n    r, m = map(int, input().split())\n    t = ((r - x) * pow(M, -1, m)) % m\n    x += M * t\n    M *= m\nprint(x % M)",
    ["3\n2 3\n3 5\n2 7\n", "1\n4 9\n"], mk, 3, b42)

# 43
def mk(r, big):
    return f"{r.randint(150000, 200000) if big else r.randint(1, 60)}\n"
def b43(s):
    n = int(s)
    return f"{sum(1 for i in range(1, n + 1) for j in range(1, i + 1) if math.gcd(i, j) == 1)}\n"
add(3, "互質分數表", "對每個正整數 d，列出所有滿足 1 ≤ a ≤ d 且 gcd(a, d) = 1 的整數 a，個數記為 φ(d)。請計算 φ(1)+φ(2)+…+φ(N)，也就是分母不超過 N 的「最簡真分數 (含 1/1)」的總個數。",
    "一行一個整數 N。", "一個整數，為總和。", "1 ≤ N ≤ 200000。",
    "n = int(input())\nphi = list(range(n + 1))\nfor i in range(2, n + 1):\n    if phi[i] == i:\n        for j in range(i, n + 1, i):\n            phi[j] -= phi[j] // i\nprint(sum(phi[1:]))",
    ["5\n", "1\n"], mk, 3, b43)

# 44
def mk(r, big):
    a = r.randint(1, 100 if big else 9)
    b = r.randint(1, 100 if big else 9)
    return f"{a} {b} {r.randint(1, max(a, b) + (3 if r.random() < 0.15 else 0))}\n"
def b44(s):
    a, b, t = map(int, s.split())
    if t > max(a, b) or t % math.gcd(a, b):
        return "-1\n"
    return None  # 可行性已由數論驗證；最短步數交由 BFS 輸出 (此處無獨立公式)
add(3, "雙水壺量水", "有容量為 A 與 B 公升的兩個水壺 (沒有刻度)，水源取之不盡。每次操作可以是下列六種之一：把 A 裝滿、把 B 裝滿、把 A 倒空、把 B 倒空、把 A 的水倒入 B (直到 A 空或 B 滿)、把 B 的水倒入 A (直到 B 空或 A 滿)。一開始兩壺皆空。請求出最少操作次數，使得其中任一壺內的水量剛好為 T 公升；若不可能，輸出 -1。",
    "一行三個整數 A、B、T。", "一個整數，為最少操作次數或 -1。", "1 ≤ A, B ≤ 100；1 ≤ T ≤ 103。",
    """
from collections import deque
a, b, t = map(int, input().split())
dist = {(0, 0): 0}
q = deque([(0, 0)])
ans = -1
while q:
    x, y = q.popleft()
    if x == t or y == t:
        ans = dist[(x, y)]
        break
    p = min(x, b - y)
    p2 = min(y, a - x)
    for s in ((a, y), (x, b), (0, y), (x, 0), (x - p, y + p), (x + p2, y - p2)):
        if s not in dist:
            dist[s] = dist[(x, y)] + 1
            q.append(s)
print(ans)
""", ["3 5 4\n", "4 6 5\n"], mk, 3, b44)

# 45
def mk(r, big):
    n = r.randint(2000, 5000) if big else r.randint(1, 6)
    m = r.randint(n, 2 * n) if big else r.randint(0, 8)
    perm = list(range(1, n + 1))
    r.shuffle(perm)
    ed = set()
    for _ in range(m):
        if n >= 2:
            i, j = sorted(r.sample(range(n), 2))
            ed.add((perm[i], perm[j]))
    ed = sorted(ed)
    if ed and r.random() < (0.3 if big else 0.25):
        u, v = r.choice(ed)
        ed.append((v, u))
    r.shuffle(ed)
    dur = [r.randint(1, 100 if big else 9) for _ in range(n)]
    return f"{n} {len(ed)}\n{L(dur)}\n" + "".join(f"{u} {v}\n" for u, v in ed)
def b45(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    dur = d[2:2 + n]
    ed = [(d[2 + n + 2 * i], d[3 + n + 2 * i]) for i in range(m)]
    # 以反覆鬆弛偵測環與最長路
    f = dur[:]
    for it in range(n + 1):
        ch = False
        for u, v in ed:
            if f[u - 1] + dur[v - 1] > f[v - 1]:
                f[v - 1] = f[u - 1] + dur[v - 1]
                ch = True
        if not ch:
            return f"{max(f)}\n"
    return "CYCLE\n"
add(3, "專案關鍵路徑", "一個專案有 n 項工作 (編號 1…n)，第 i 項需要 ti 天。有 m 條限制「u v」，表示工作 v 必須等工作 u 完全做完才能開始。沒有互相限制的工作可以同時進行，人手充足。請求出整個專案最早能在第幾天完成 (即各條先後鏈上工作天數總和的最大值)；若限制自相矛盾導致無法完成，輸出 CYCLE。",
    "第一行兩個整數 n、m；第二行 n 個整數 t1…tn；接著 m 行，每行兩個整數 u v。", "一個整數，或字串 CYCLE。", "1 ≤ n ≤ 50000；0 ≤ m ≤ 100000；1 ≤ ti ≤ 100；無重複限制、無 u = v。",
    """
import sys
from collections import deque
d = list(map(int, sys.stdin.read().split()))
n, m = d[0], d[1]
t = d[2:2 + n]
g = [[] for _ in range(n)]
deg = [0] * n
for i in range(m):
    u, v = d[2 + n + 2 * i] - 1, d[3 + n + 2 * i] - 1
    g[u].append(v)
    deg[v] += 1
f = t[:]
q = deque(i for i in range(n) if deg[i] == 0)
seen = 0
while q:
    x = q.popleft()
    seen += 1
    for y in g[x]:
        f[y] = max(f[y], f[x] + t[y])
        deg[y] -= 1
        if deg[y] == 0:
            q.append(y)
print(max(f) if seen == n else 'CYCLE')
""", ["5 4\n3 2 4 1 5\n1 2\n1 3\n2 4\n3 4\n", "2 2\n1 1\n1 2\n2 1\n"], mk, 3, b45)

# 46
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 8)
    k = r.randint(1, n) if not big else r.choice([2, 10, 100, 5000, n])
    return f"{n} {k}\n{L(r.randint(1, 10**4 if big else 9) for _ in range(n))}\n"
def b46(s):
    d = list(map(int, s.split()))
    n, k, a = d[0], d[1], d[2:]
    INF = float("inf")
    pre = [0]
    for x in a:
        pre.append(pre[-1] + x)
    dp = [[INF] * (n + 1) for _ in range(k + 1)]
    dp[0][0] = 0
    for j in range(1, k + 1):
        for i in range(1, n + 1):
            for p in range(i):
                dp[j][i] = min(dp[j][i], max(dp[j - 1][p], pre[i] - pre[p]))
    return f"{dp[k][n]}\n"
add(3, "平均分班", "n 位新生依學號順序排成一列，第 i 位的「負擔值」為 ai。要把隊伍由左到右切成「恰好 k 個」連續的班級 (每班至少 1 人)，一個班的負擔是班內所有人負擔值的總和。請安排切法，使「負擔最大的班」的負擔盡量小，輸出這個最小可能值。",
    "第一行兩個整數 n、k；第二行 n 個正整數 a1…an。", "一個整數，為最小的最大班負擔。", "1 ≤ k ≤ n ≤ 100000；1 ≤ ai ≤ 10^4。",
    """
n, k = map(int, input().split())
a = list(map(int, input().split()))
lo, hi = max(a), sum(a)
def parts(cap):
    c, cur = 1, 0
    for x in a:
        if cur + x > cap:
            c += 1
            cur = x
        else:
            cur += x
    return c
while lo < hi:
    mid = (lo + hi) // 2
    if parts(mid) <= k:
        hi = mid
    else:
        lo = mid + 1
print(lo)
""", ["5 2\n7 2 5 10 8\n", "4 4\n3 1 4 1\n"], mk, 3, b46)

# 47
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 9)
    hi = 10**9 if big else 6
    return f"{n}\n{L(r.randint(0, hi) for _ in range(n))}\n"
def b47(s):
    a = list(map(int, s.split()))[1:]
    return f"{max(min(a[i:j + 1]) * (j - i + 1) for i in range(len(a)) for j in range(i, len(a)))}\n"
add(3, "天際線最大看板", "城市天際線由 n 棟寬度皆為 1 的大樓並排組成，第 i 棟高 hi (可能為 0)。要在天際線上貼一塊矩形看板，看板必須完全位於大樓範圍內，即只能覆蓋連續的若干棟大樓，高度不得超過這些大樓中最矮者。請求出看板面積的最大值。",
    "第一行一個整數 n，第二行 n 個非負整數 h1…hn。", "一個整數，為最大面積。", "1 ≤ n ≤ 100000；0 ≤ hi ≤ 10^9。",
    "n = int(input())\nh = list(map(int, input().split())) + [0]\nst = []\nbest = 0\nfor i, x in enumerate(h):\n    while st and h[st[-1]] >= x:\n        t = h[st.pop()]\n        left = st[-1] if st else -1\n        best = max(best, t * (i - left - 1))\n    st.append(i)\nprint(best)",
    ["6\n2 1 5 6 2 3\n", "3\n0 0 0\n"], mk, 3, b47)

# 48
def mk(r, big):
    n = r.randint(5000, 10000) if big else r.randint(1, 9)
    w = r.randint(1, n) if not big else r.choice([3, 100, 1000, 50000])
    w = min(w, n)
    return f"{n} {w}\n{L(r.randint(-10**9 if big else -5, 10**9 if big else 5) for _ in range(n))}\n"
def b48(s):
    d = list(map(int, s.split()))
    n, w, a = d[0], d[1], d[2:]
    return f"{sum(max(a[i:i + w]) for i in range(n - w + 1))}\n"
add(3, "滑動視窗最高峰總和", "感測器依序量測到 n 個數值。取長度為 w 的連續視窗，由左到右每次滑動一格，共有 n-w+1 個視窗。請把每個視窗內的最大值加總後輸出 (結果可能超過 32 位元整數)。",
    "第一行兩個整數 n、w；第二行 n 個整數。", "一個整數，為所有視窗最大值之和。", "1 ≤ w ≤ n ≤ 100000；|ai| ≤ 10^9。",
    "from collections import deque\nn, w = map(int, input().split())\na = list(map(int, input().split()))\ndq = deque()\ntot = 0\nfor i, x in enumerate(a):\n    while dq and a[dq[-1]] <= x:\n        dq.pop()\n    dq.append(i)\n    if dq[0] <= i - w:\n        dq.popleft()\n    if i >= w - 1:\n        tot += a[dq[0]]\nprint(tot)",
    ["6 3\n1 3 -1 -3 5 3\n", "3 3\n-5 -2 -9\n"], mk, 3, b48)

# 49
def mk(r, big):
    n = r.randint(2000, 4000) if big else r.randint(1, 8)
    ed = set()
    if big and r.random() < 0.7:
        side = [r.randint(0, 1) for _ in range(n + 1)]
        for _ in range(r.randint(n // 2, n)):
            a, b = r.randint(1, n), r.randint(1, n)
            if a != b and side[a] != side[b]:
                ed.add((min(a, b), max(a, b)))
    else:
        for _ in range(r.randint(0, n if big else 7)):
            if n >= 2:
                a, b = r.sample(range(1, n + 1), 2)
                ed.add((min(a, b), max(a, b)))
    ed = sorted(ed)
    return f"{n} {len(ed)}\n" + "".join(f"{a} {b}\n" for a, b in ed)
def b49(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    ed = [(d[2 + 2 * i], d[3 + 2 * i]) for i in range(m)]
    adj = {i: set() for i in range(1, n + 1)}
    for a, b in ed:
        adj[a].add(b)
        adj[b].add(a)
    seen = set()
    total = 0
    for s0 in range(1, n + 1):
        if s0 in seen:
            continue
        comp = [s0]
        seen.add(s0)
        for x in comp:
            for y in adj[x]:
                if y not in seen:
                    seen.add(y)
                    comp.append(y)
        best = None
        for mask in range(1 << len(comp)):
            col = {v: mask >> i & 1 for i, v in enumerate(comp)}
            if all(col[a] != col[b] for a in comp for b in adj[a]):
                c1 = sum(col.values())
                c = min(c1, len(comp) - c1)
                best = c if best is None or c < best else best
        if best is None:
            return "NO\n"
        total += best
    return f"YES {total}\n"
add(3, "宿舍分組", "n 位同學 (編號 1…n) 之間有 m 組「互相不合」的關係。學校想把所有人分成甲、乙兩個宿舍，使得不合的兩人不在同一宿舍。若可行，輸出 YES 與一個數值：對每個彼此有關係相連的「小團體」，兩個宿舍分到的人數各自會固定 (只差在甲乙互換)，取其中較少的人數，再把所有小團體的這個較少人數加總。若不可行 (存在無法分開的小團體)，輸出 NO。沒有任何不合關係的同學自成一個小團體 (較少人數為 0)。",
    "第一行兩個整數 n、m；接著 m 行，每行兩個不同整數 u v。", "NO，或 YES 加一個空白與一個整數。", "1 ≤ n ≤ 20000；0 ≤ m ≤ 40000；沒有重複的關係。",
    """
import sys
from collections import deque
d = list(map(int, sys.stdin.read().split()))
n, m = d[0], d[1]
g = [[] for _ in range(n + 1)]
for i in range(m):
    u, v = d[2 + 2 * i], d[3 + 2 * i]
    g[u].append(v)
    g[v].append(u)
col = [-1] * (n + 1)
total = 0
ok = True
for s in range(1, n + 1):
    if col[s] >= 0:
        continue
    col[s] = 0
    cnt = [1, 0]
    q = deque([s])
    while q and ok:
        x = q.popleft()
        for y in g[x]:
            if col[y] < 0:
                col[y] = 1 - col[x]
                cnt[col[y]] += 1
                q.append(y)
            elif col[y] == col[x]:
                ok = False
                break
    if not ok:
        break
    total += min(cnt)
print(f"YES {total}" if ok else "NO")
""", ["6 4\n1 2\n2 3\n4 5\n5 6\n", "3 3\n1 2\n2 3\n1 3\n"], mk, 3, b49)

# 50
def mk(r, big):
    n = 9 if big else r.randint(1, 6)
    p = r.choice([0.05, 0.1, 0.2]) if big else 0.2
    g = ["".join("#" if r.random() < p else "." for _ in range(n)) for _ in range(n)]
    return f"{n}\n" + "\n".join(g) + "\n"
def b50(s):
    t = s.split()
    n = int(t[0])
    g = t[1:]
    cnt = 0
    for p in itertools.permutations(range(n)):
        if any(g[i][p[i]] == "#" for i in range(n)):
            continue
        if all(abs(p[i] - p[j]) != j - i for i in range(n) for j in range(i + 1, n)):
            cnt += 1
    return f"{cnt}\n"
add(3, "禁區皇后", "在 n×n 的棋盤上放置 n 個皇后，任兩個皇后不能在同一列、同一欄或同一斜線 (皇后的攻擊線不會被任何格子擋住)。棋盤上標示為 # 的格子是禁區，不能放皇后；. 為可放置的格子。請算出共有幾種放法 (不同位置集合視為不同放法)。",
    "第一行一個整數 n；接著 n 行，每行 n 個字元 (. 或 #)。", "一個整數，為放法數。", "1 ≤ n ≤ 9。",
    """
n = int(input())
g = [input().strip() for _ in range(n)]
def go(r, c, d1, d2):
    if r == n:
        return 1
    t = 0
    for j in range(n):
        if g[r][j] == '.' and not (c >> j & 1) and not (d1 >> (r + j) & 1) and not (d2 >> (r - j + n) & 1):
            t += go(r + 1, c | 1 << j, d1 | 1 << (r + j), d2 | 1 << (r - j + n))
    return t
print(go(0, 0, 0, 0))
""", ["4\n....\n....\n....\n....\n", "4\n#...\n....\n....\n....\n"], mk, 3, b50)


# ============================ 產生 / 驗證 ============================
def run_sub(code, inp):
    env = {"PYTHONUTF8": "1", "PATH": __import__("os").environ.get("PATH", ""), "SYSTEMROOT": __import__("os").environ.get("SYSTEMROOT", "")}
    t0 = time.time()
    p = subprocess.run([sys.executable, "-c", code], input=inp, capture_output=True, text=True, encoding="utf-8", timeout=10, env=env)
    el = time.time() - t0
    if p.returncode != 0:
        raise RuntimeError("solution failed: " + p.stderr[-500:])
    return p.stdout, el


def build_description(p, ex_in, ex_out):
    return (f"{p['story']}\n\n【輸入格式】\n{p['inp']}\n\n【輸出格式】\n{p['out']}\n\n【限制】\n{p['lim']}\n\n"
            f"【範例】\n輸入：\n{ex_in.rstrip()}\n輸出：\n{ex_out.rstrip()}")


def main():
    assert len(PROBLEMS) == 50, len(PROBLEMS)
    from collections import Counter as C
    assert C(p["diff"] for p in PROBLEMS) == {1: 15, 2: 20, 3: 15}, C(p["diff"] for p in PROBLEMS)
    rows = []
    summary = []
    maxtime = 0.0
    for idx, p in enumerate(PROBLEMS, 1):
        code = f"EZAL{idx:03d}"
        p["code"] = code
        rng = random.Random(20260101 + idx * 7919)
        tests = list(p["fixed"]) + [p["mk"](rng, True) for _ in range(p["nbig"])]
        assert 4 <= len(tests) <= 6, (code, len(tests))
        # 獨立暴力解交叉驗證
        if p["brute"]:
            br = random.Random(1234 + idx)
            for _ in range(120):
                inp = p["mk"](br, False)
                exp = p["brute"](inp)
                got = run_inproc(p["sol"], inp)
                if exp is None:  # 例如 #44：只驗證可行性
                    a, b, t = map(int, inp.split())
                    feasible = t <= max(a, b) and t % math.gcd(a, b) == 0
                    assert (got.strip() != "-1") == feasible, (code, inp, got)
                    continue
                assert norm(exp) == norm(got), (code, inp, exp, got)
        outs = []
        for t in tests:
            o, el = run_sub(p["sol"], t)
            maxtime = max(maxtime, el)
            assert el < 1.8, (code, el)
            assert o.strip() != "" and t.strip() != "", code
            lines = o.replace("\r\n", "\n").rstrip("\n").split("\n")
            assert all(l.strip() for l in lines), (code, "blank line in output")
            outs.append("\n".join(lines) + "\n")
        p["tests"] = tests
        p["outs"] = outs
        p["desc"] = build_description(p, tests[0], outs[0])
        nex = 2 if len(p["fixed"]) >= 2 else 1
        for i, (t, o) in enumerate(zip(tests, outs)):
            rows.append([code, "EZCS 原創", p["title"], p["desc"], p["diff"], "Active", "Python", p["sol"],
                         i + 1, "True" if i < nex else "False", t, o])
    OUT.mkdir(exist_ok=True)
    with CSV_FILE.open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, quoting=csv.QUOTE_MINIMAL)
        w.writerow(HEADER)
        w.writerows(rows)
    names = {1: "簡單", 2: "中等", 3: "困難"}
    for p in PROBLEMS:
        parts = [f"EZCS 原創 {p['code']}  {p['title']}", "", f"難度：{names[p['diff']]}", "", "== 題目 ==", p["desc"], "",
                 "== 參考解法 (Python) ==", p["sol"].rstrip("\n"), ""]
        for i, (t, o) in enumerate(zip(p["tests"], p["outs"]), 1):
            parts += [f"== 範例 {i} 輸入 ==", t.rstrip("\n"), f"== 範例 {i} 輸出 ==", o.rstrip("\n"), ""]
        (OUT / f"{p['code']}.txt").write_text("\n".join(parts).rstrip("\n") + "\n", encoding="utf-8", newline="\n")
    # README
    lines = ["# EZCS 原創演算法題庫 (EZAL001–EZAL050)", "",
             "本題庫為 EZCS 專案的**全新原創**題目，主題為「演算法」：排序、搜尋、遞迴、貪心、動態規劃、簡單圖論 (BFS/DFS)、數論與模擬，適合準備程式能力檢定與程式競賽的學習者練習。",
             "", "## 內容", "",
             "- `EZCS-Original-Algorithms-problems.csv`：可直接匯入 EZCS 的題庫 (共 50 題，每個測資一列)。",
             "- `EZAL001.txt` … `EZAL050.txt`：每題一份文字檔 (題目、參考解法、全部測資)。",
             "- 產生器：`scripts/generate_original_algorithms_csv.py`。", "",
             "## 難度分佈", "", "| 難度 | 題數 | 題號 |", "|---|---|---|"]
    for d in (1, 2, 3):
        ps = [p for p in PROBLEMS if p["diff"] == d]
        lines.append(f"| {d} ({names[d]}) | {len(ps)} | {ps[0]['code']}–{ps[-1]['code']} |")
    lines += ["", "合計 50 題，ExamType 為「EZCS 原創」，每題 4 至 6 筆測資 (前 1–2 筆為範例)。", "", "## 題目一覽", "",
              "| 題號 | 難度 | 題目 |", "|---|---|---|"]
    for p in PROBLEMS:
        lines.append(f"| {p['code']} | {p['diff']} | {p['title']} |")
    lines += ["", "## 匯入步驟", "",
              "1. 開啟 EZCS，進入題庫管理 / 匯入題目功能。",
              "2. 選擇本資料夾中的 `EZCS-Original-Algorithms-problems.csv`。",
              "3. 匯入完成後，在題庫中以考試類型「EZCS 原創」篩選即可看到 EZAL001–EZAL050。", "",
              "## 評分規則", "",
              "程式以標準輸入／輸出判題；比對時每行會去除前後空白、行內連續空白視為單一空白、忽略結尾的空白行。",
              "題目的答案皆已在題目中定義唯一的標準輸出格式，不涉及浮點數。", "",
              "## 重新產生與驗證", "",
              "```powershell", "$env:PYTHONUTF8 = 1", "python scripts/generate_original_algorithms_csv.py", "```", "",
              "產生器會實際執行每題的參考解法以產生 ExpectedOutput，並以獨立的暴力解交叉驗證部分題目，最後重新讀取 CSV 逐列驗證。", "",
              "## 著作權與授權", "",
              "本題庫所有題目 (題敘、範例、測資與參考解法) 皆為 EZCS 專案的原創作品，並非改寫自任何檢定或競賽的試題。",
              "授權條款：MIT-NC，可自由使用、修改與分享，但不得作商業用途，詳見 [LICENSE-QUESTION-BANKS.md](../LICENSE-QUESTION-BANKS.md)。", ""]
    (OUT / "README.md").write_text("\n".join(lines), encoding="utf-8", newline="\n")

    # 重新讀取 CSV 驗證
    fails = 0
    nrows = 0
    with CSV_FILE.open("r", encoding="utf-8", newline="") as f:
        rd = csv.DictReader(f)
        assert rd.fieldnames == HEADER
        for row in rd:
            nrows += 1
            assert row["TestInput"].strip() and row["ExpectedOutput"].strip(), row["ProblemCode"]
            out, _ = run_sub(row["SolutionCode"], row["TestInput"])
            if norm(out) != norm(row["ExpectedOutput"]):
                fails += 1
                print("FAIL", row["ProblemCode"], row["OrderIndex"])
    print(f"problems={len(PROBLEMS)} rows={nrows} failures={fails} max_time={maxtime:.2f}s")
    print("difficulty:", dict(C(p["diff"] for p in PROBLEMS)))
    if fails:
        sys.exit(1)


if __name__ == "__main__":
    main()
