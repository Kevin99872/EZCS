#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""EZCS 原創題庫（資料結構）產生器。

執行方式（於專案根目錄）：
    PYTHONUTF8=1 python scripts/generate_original_datastructures_csv.py

每題定義：標題、難度、題目描述各段、Python 參考解法、測資輸入。
ExpectedOutput 一律由實際執行參考解法產生；範例區塊取自第一筆測資。
另含獨立的第二套實作（ALT）交叉驗證較易出錯的題目。
"""
import csv
import itertools
import os
import random
import subprocess
import sys
import tempfile
import textwrap
import time
from collections import deque, Counter, defaultdict
import heapq

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "EZCS-Original-DataStructures-problem-list")
CSV_PATH = os.path.join(OUT_DIR, "EZCS-Original-DataStructures-problems.csv")
HEADER = ["ProblemCode", "ExamType", "Title", "Description", "Difficulty", "Status",
          "SolutionLanguage", "SolutionCode", "OrderIndex", "IsExample", "TestInput", "ExpectedOutput"]
EXAM_TYPE = "EZCS 原創"
DIFF_NAME = {1: "簡單", 2: "中等", 3: "困難"}

PROBLEMS = []
ALT = {}  # 題號(1-based) -> 第二套實作 f(input_text) -> output_text


def P(title, diff, intro, inp, out, limits, sol, tests, alt=None):
    PROBLEMS.append(dict(title=title, diff=diff, intro=intro, inp=inp, out=out,
                         limits=limits, sol=textwrap.dedent(sol).strip() + "\n",
                         tests=[t.strip("\n") + "\n" for t in tests]))
    if alt:
        ALT[len(PROBLEMS)] = alt


def lines(*xs):
    return "\n".join(str(x) for x in xs) + "\n"


def jn(a, sep=" "):
    return sep.join(str(x) for x in a)


# ---------------------------------------------------------------- 難度 1
# 1
def gen_br(r, n):
    def build(k):
        if k == 0:
            return ""
        a = r.randint(0, k - 1)
        o, c = r.choice(["()", "[]", "{}"])
        return o + build(a) + c + build(k - 1 - a)
    res = []
    for _ in range(n):
        s = build(r.randint(1, 12))
        if r.random() < 0.5:
            s = list(s)
            i = r.randrange(len(s))
            s[i] = r.choice("()[]{}")
            s = "".join(s)
        res.append(s)
    return lines(n, *res)


def t1():
    r = random.Random(101)
    return [lines(4, "([]{})", "(]", "((", "{[()]}"),
            lines(3, "]", "()[]{}", "([)]"),
            gen_br(r, 8), gen_br(r, 20), gen_br(r, 40)]


P("括號配對檢查", 1,
  "給定若干個只含 ( ) [ ] { } 六種字元的字串，請判斷每個字串中的括號是否正確配對："
  "每個右括號必須與最近一個尚未配對的左括號種類相同，且結束時不可有剩餘的左括號。",
  "第一行為整數 n，代表字串個數。接下來 n 行，每行一個字串（不含空白）。",
  "對每個字串輸出一行：配對正確輸出 YES，否則輸出 NO。",
  "1 ≤ n ≤ 50；每個字串長度 1 ~ 60。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
pair = {')': '(', ']': '[', '}': '{'}
for s in d[1:1 + n]:
    st = []
    ok = True
    for ch in s:
        if ch in '([{':
            st.append(ch)
        else:
            if not st or st.pop() != pair[ch]:
                ok = False
                break
    print('YES' if ok and not st else 'NO')
''', t1(),
  alt=lambda s: "\n".join(
      ("YES" if _br_alt(w) else "NO") for w in s.split()[1:]) + "\n")


def _br_alt(w):
    prev = None
    while w != prev:
        prev = w
        w = w.replace("()", "").replace("[]", "").replace("{}", "")
    return w == ""


# 2
def gen_post(r, n):
    def g(d):
        if d == 0 or r.random() < 0.25:
            return [str(r.randint(0, 9))]
        return g(d - 1) + g(d - 1) + [r.choice("+-*")]
    return lines(n, *[jn(g(r.randint(1, 4))) for _ in range(n)])


def t2():
    r = random.Random(102)
    return [lines(2, "3 4 +", "2 3 4 * +"), lines(3, "10 2 -", "5", "1 2 3 + -"),
            gen_post(r, 5), gen_post(r, 12), gen_post(r, 30)]


P("後置運算式求值", 1,
  "後置運算式（又稱逆波蘭表示法）把運算子寫在兩個運算元之後，例如 3 4 + 代表 3 + 4。"
  "請用堆疊計算每一行後置運算式的值。運算子只有 + - * 三種，遇到運算子時，先取出的數是右運算元，後取出的是左運算元。",
  "第一行為整數 n。接下來 n 行，每行是一個合法的後置運算式，記號之間以單一空格分隔，運算元為 0 ~ 9 的整數。",
  "對每一行輸出一個整數，為其運算結果。",
  "1 ≤ n ≤ 40；每行記號數不超過 31；所有中間結果的絕對值不超過 10^18。",
  r'''
import sys
L = sys.stdin.read().split('\n')
n = int(L[0])
for i in range(1, n + 1):
    st = []
    for t in L[i].split():
        if t in ('+', '-', '*'):
            b = st.pop()
            a = st.pop()
            st.append(a + b if t == '+' else a - b if t == '-' else a * b)
        else:
            st.append(int(t))
    print(st[0])
''', t2())


# 3
def gen_ticket(r, m):
    names = ["amy", "bob", "cat", "dan", "eve", "fay", "gus", "hal"]
    c = []
    for _ in range(m):
        x = r.random()
        c.append("ARRIVE " + r.choice(names) if x < 0.5 else "SERVE" if x < 0.85 else "SIZE")
    return lines(m, *c)


def t3():
    r = random.Random(103)
    return [lines(7, "ARRIVE amy", "ARRIVE bob", "SIZE", "SERVE", "SERVE", "SERVE", "SIZE"),
            lines(3, "SERVE", "ARRIVE zed", "SIZE"),
            gen_ticket(r, 10), gen_ticket(r, 30), gen_ticket(r, 100)]


P("銀行叫號佇列", 1,
  "銀行依「先到先服務」的原則叫號。請模擬一個先進先出佇列，處理下列指令：\n"
  "ARRIVE name：名為 name 的客人抵達並排到隊尾（不輸出）。\n"
  "SERVE：叫號，輸出隊首客人的名字並使其離開；若無人排隊，輸出 EMPTY。\n"
  "SIZE：輸出目前排隊人數。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。name 為不含空白的英文小寫字串。",
  "依序輸出 SERVE 與 SIZE 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 200；保證至少有一個 SERVE 或 SIZE 指令。",
  r'''
import sys
from collections import deque
L = sys.stdin.read().split('\n')
m = int(L[0])
q = deque()
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'ARRIVE':
        q.append(p[1])
    elif p[0] == 'SERVE':
        print(q.popleft() if q else 'EMPTY')
    else:
        print(len(q))
''', t3())


# 4
def gen_deq(r, m):
    c = []
    for _ in range(m):
        x = r.random()
        if x < 0.2:
            c.append("PF %d" % r.randint(1, 99))
        elif x < 0.4:
            c.append("PB %d" % r.randint(1, 99))
        elif x < 0.55:
            c.append("XF")
        elif x < 0.7:
            c.append("XB")
        else:
            c.append("SHOW")
    c.append("SHOW")
    return lines(len(c), *c)


def t4():
    r = random.Random(104)
    return [lines(8, "PB 1", "PB 2", "PF 9", "SHOW", "XB", "XF", "XF", "XF"),
            lines(4, "XB", "SHOW", "PF 5", "SHOW"),
            gen_deq(r, 12), gen_deq(r, 40), gen_deq(r, 120)]


P("雙端佇列指令模擬", 1,
  "雙端佇列（deque）的兩端都能加入或移除元素。請模擬下列指令：\n"
  "PF x：把整數 x 加到最前端（不輸出）。\n"
  "PB x：把整數 x 加到最後端（不輸出）。\n"
  "XF：移除並輸出最前端的元素；若佇列為空，輸出 ERR。\n"
  "XB：移除並輸出最後端的元素；若佇列為空，輸出 ERR。\n"
  "SHOW：由前往後輸出所有元素，以單一空格分隔；若佇列為空，輸出 EMPTY。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。",
  "依序輸出 XF、XB、SHOW 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 300；x 為 1 ~ 99 的整數；保證至少有一個會輸出的指令。",
  r'''
import sys
from collections import deque
L = sys.stdin.read().split('\n')
m = int(L[0])
d = deque()
for i in range(1, m + 1):
    p = L[i].split()
    c = p[0]
    if c == 'PF':
        d.appendleft(int(p[1]))
    elif c == 'PB':
        d.append(int(p[1]))
    elif c == 'XF':
        print(d.popleft() if d else 'ERR')
    elif c == 'XB':
        print(d.pop() if d else 'ERR')
    else:
        print(' '.join(map(str, d)) if d else 'EMPTY')
''', t4())


# 5
def gen_brow(r, m):
    c = []
    for _ in range(m):
        x = r.random()
        c.append("VISIT p%d" % r.randint(1, 6) if x < 0.4 else "BACK" if x < 0.7 else "FORWARD")
    return lines(m, *c)


def t5():
    r = random.Random(105)
    return [lines(6, "VISIT a", "VISIT b", "BACK", "BACK", "BACK", "FORWARD"),
            lines(5, "VISIT x", "BACK", "VISIT y", "FORWARD", "BACK"),
            gen_brow(r, 10), gen_brow(r, 40), gen_brow(r, 120)]


P("瀏覽器上一頁與下一頁", 1,
  "瀏覽器用兩個堆疊記錄歷史。起始時所在頁面為 home，歷史空白。指令：\n"
  "VISIT u：前往頁面 u（不輸出），目前頁面變成 u，並清除所有「下一頁」紀錄。\n"
  "BACK：回到上一頁；成功時輸出新的目前頁面名稱，若沒有上一頁則輸出 CANNOT 且狀態不變。\n"
  "FORWARD：前往下一頁；成功時輸出新的目前頁面名稱，若沒有下一頁則輸出 CANNOT 且狀態不變。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令，u 為不含空白的字串。",
  "依序輸出每個 BACK 與 FORWARD 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 300；保證至少有一個 BACK 或 FORWARD 指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
m = int(L[0])
back, fwd, cur = [], [], 'home'
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'VISIT':
        back.append(cur)
        cur = p[1]
        fwd = []
    elif p[0] == 'BACK':
        if back:
            fwd.append(cur)
            cur = back.pop()
            print(cur)
        else:
            print('CANNOT')
    else:
        if fwd:
            back.append(cur)
            cur = fwd.pop()
            print(cur)
        else:
            print('CANNOT')
''', t5())


# 6
def t6():
    r = random.Random(106)
    ws = ["apple", "bat", "cat", "dog", "eel", "fox", "gnu", "hen"]

    def g(n, k):
        return lines(n, " ".join(r.choice(ws[:k]) for _ in range(n)))
    return [lines(6, "to be or not to be"), g(5, 3), g(20, 5), g(60, 8), g(200, 8)]


P("單字頻率統計", 1,
  "給定一串單字，請用雜湊表（dictionary）統計每個不同單字出現的次數，並依「第一次出現的先後順序」輸出。",
  "第一行為整數 n，代表單字個數。第二行有 n 個以空白分隔的單字（英文小寫字母）。",
  "對每個不同的單字輸出一行「單字 次數」，順序依該單字在輸入中第一次出現的位置。",
  "1 ≤ n ≤ 1000；每個單字長度 1 ~ 10。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
cnt = {}
for w in d[1:1 + n]:
    cnt[w] = cnt.get(w, 0) + 1
for w, c in cnt.items():
    print(w, c)
''', t6())


# 7
def t7():
    r = random.Random(107)

    def g(n, m, hi):
        return lines("%d %d" % (n, m), jn(r.randint(1, hi) for _ in range(n)),
                     jn(r.randint(1, hi) for _ in range(m)))
    return [lines("4 3", "1 2 3 4", "3 4 5"), lines("2 2", "1 1", "2 2"),
            g(6, 6, 9), g(15, 12, 30), g(40, 40, 60)]


P("集合運算", 1,
  "給定兩個整數集合 A 與 B（輸入中可能有重複數字，重複的數字在集合中只算一次），"
  "請輸出交集 A∩B、聯集 A∪B 與差集 A−B（屬於 A 但不屬於 B 的元素）。每個結果的元素皆由小到大排列。",
  "第一行為兩個整數 n m。第二行有 n 個整數（集合 A），第三行有 m 個整數（集合 B）。",
  "輸出三行，依序為交集、聯集、差集；元素以單一空格分隔。若某個結果沒有元素，該行輸出 EMPTY。",
  "1 ≤ n, m ≤ 100；元素為 1 ~ 100 的整數。",
  r'''
import sys
d = sys.stdin.read().split()
n, m = int(d[0]), int(d[1])
A = set(map(int, d[2:2 + n]))
B = set(map(int, d[2 + n:2 + n + m]))
for s in (A & B, A | B, A - B):
    print(' '.join(map(str, sorted(s))) if s else 'EMPTY')
''', t7())


# 8
def t8():
    r = random.Random(108)
    return [lines(6, "3 5 2 5 3 9"), lines(4, "1 2 3 4"),
            lines(10, jn(r.randint(1, 30) for _ in range(10))),
            lines(30, jn(r.sample(range(1, 100), 30))),
            lines(100, jn(r.randint(1, 200) for _ in range(100)))]


P("最早出現的重複數", 1,
  "由左到右掃描一個整數序列，找出第一個「在它之前已經出現過」的數字。"
  "例如序列 3 5 2 5 3 9，掃描到第二個 5（第 4 個位置）時才第一次遇到重複，所以答案為 5。",
  "第一行為整數 n。第二行有 n 個整數。",
  "輸出該數字；若序列中沒有任何重複數字，輸出 NONE。",
  "1 ≤ n ≤ 1000；數字為 1 ~ 10^9 的整數。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
seen = set()
ans = 'NONE'
for x in d[1:1 + n]:
    if x in seen:
        ans = x
        break
    seen.add(x)
print(ans)
''', t8())


# 9
def t9():
    r = random.Random(109)
    return [lines(5, 12, 16, 7, 0, 40), lines(3, 1, 1024, 1023),
            lines(8, *[r.randint(0, 1000) for _ in range(8)]),
            lines(20, *[r.choice([r.randint(0, 10 ** 9), 2 ** r.randint(0, 29)]) for _ in range(20)]),
            lines(50, *[r.randint(0, 2 ** 30) for _ in range(50)])]


P("位元計數與二的冪", 1,
  "對每個非負整數 x，請輸出三項資訊：x 的二進位表示中 1 的個數（popcount）、x 是否為 2 的冪（1, 2, 4, 8 …，0 不算）、"
  "以及 x 的最低位元 1 所代表的數值（也就是能整除 x 的最大 2 的冪；x = 0 時輸出 0）。",
  "第一行為整數 q，代表查詢數。接下來 q 行各一個非負整數 x。",
  "每個 x 輸出一行：popcount、YES 或 NO、最低位元值，以單一空格分隔。",
  "1 ≤ q ≤ 100；0 ≤ x ≤ 10^9。",
  r'''
import sys
d = sys.stdin.read().split()
q = int(d[0])
for t in d[1:1 + q]:
    x = int(t)
    pc = 0
    y = x
    while y:
        y &= y - 1
        pc += 1
    print(pc, 'YES' if x > 0 and x & (x - 1) == 0 else 'NO', x & -x)
''', t9())


# 10
def t10():
    r = random.Random(110)

    def g(a, b):
        return lines("%d %d" % (a, b), *[jn(r.randint(-9, 99) for _ in range(b)) for _ in range(a)])
    return [lines("2 3", "1 2 3", "4 5 6"), g(1, 1), g(3, 5), g(6, 4), g(10, 10)]


P("矩陣轉置與列總和", 1,
  "給定 r × c 的整數矩陣，請輸出它的轉置矩陣（c 列 r 行，原矩陣第 i 列第 j 行的值移到第 j 列第 i 行），"
  "最後再輸出一行，依序列出原矩陣每一列的總和。",
  "第一行為兩個整數 r c。接下來 r 行，每行 c 個整數。",
  "先輸出 c 行轉置矩陣（數字以單一空格分隔），再輸出一行 r 個整數，為原矩陣各列總和。",
  "1 ≤ r, c ≤ 20；矩陣元素為 −9 ~ 99 的整數。",
  r'''
import sys
d = sys.stdin.read().split()
r, c = int(d[0]), int(d[1])
v = list(map(int, d[2:2 + r * c]))
M = [v[i * c:(i + 1) * c] for i in range(r)]
for j in range(c):
    print(' '.join(str(M[i][j]) for i in range(r)))
print(' '.join(str(sum(row)) for row in M))
''', t10())


# 11
def gen_heap(r, m, extra=False):
    c = []
    for _ in range(m):
        x = r.random()
        c.append("PUSH %d" % r.randint(1, 50) if x < 0.5 else "POP" if x < 0.8 else "TOP")
    c.append("TOP")
    return lines(len(c), *c)


def t11():
    r = random.Random(111)
    return [lines(7, "PUSH 5", "PUSH 2", "TOP", "POP", "POP", "POP", "TOP"),
            lines(3, "POP", "PUSH 4", "TOP"),
            gen_heap(r, 10), gen_heap(r, 40), gen_heap(r, 150)]


P("最小堆積指令", 1,
  "請使用最小堆積（min-heap）處理下列指令：\n"
  "PUSH x：加入整數 x（不輸出）。\n"
  "POP：移除並輸出目前最小的數；若堆積為空，輸出 EMPTY。\n"
  "TOP：輸出目前最小的數但不移除；若堆積為空，輸出 EMPTY。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。",
  "依序輸出 POP 與 TOP 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 300；1 ≤ x ≤ 50（可重複加入相同的數）；保證至少有一個會輸出的指令。",
  r'''
import sys
import heapq
L = sys.stdin.read().split('\n')
m = int(L[0])
h = []
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'PUSH':
        heapq.heappush(h, int(p[1]))
    elif p[0] == 'POP':
        print(heapq.heappop(h) if h else 'EMPTY')
    else:
        print(h[0] if h else 'EMPTY')
''', t11())


# 12
def t12():
    r = random.Random(112)

    def g(n, m, hi):
        iv = []
        for _ in range(n):
            a = r.randint(1, hi)
            iv.append((a, a + r.randint(0, hi // 3)))
        return lines("%d %d" % (n, m), *["%d %d" % x for x in iv], jn(r.randint(0, hi + 5) for _ in range(m)))
    return [lines("3 4", "1 5", "3 8", "10 12", "0 3 9 12"), lines("1 2", "5 5", "5 6"),
            g(6, 6, 20), g(30, 25, 100), g(100, 100, 300)]


P("區間點查詢", 1,
  "有 n 個閉區間 [l, r]（含兩端點），再給 m 個查詢點 p。"
  "對每個查詢點，請算出有多少個區間包含它（l ≤ p ≤ r）。",
  "第一行為兩個整數 n m。接下來 n 行，每行兩個整數 l r。最後一行有 m 個整數，為各查詢點。",
  "輸出一行，依序為每個查詢點的答案，以單一空格分隔。",
  "1 ≤ n, m ≤ 100；0 ≤ l ≤ r ≤ 1000；0 ≤ p ≤ 1000。",
  r'''
import sys
d = sys.stdin.read().split()
n, m = int(d[0]), int(d[1])
iv = [(int(d[2 + 2 * i]), int(d[3 + 2 * i])) for i in range(n)]
qs = list(map(int, d[2 + 2 * n:2 + 2 * n + m]))
print(' '.join(str(sum(1 for l, r in iv if l <= p <= r)) for p in qs))
''', t12())


# 13
def gen_list(r, m):
    c = []
    ln = 0
    for _ in range(m):
        x = r.random()
        if x < 0.5:
            i = r.randint(0, ln + (1 if r.random() < 0.15 else 0))
            c.append("INS %d %d" % (i, r.randint(1, 99)))
            if i <= ln:
                ln += 1
        elif x < 0.8:
            i = r.randint(0, max(ln, 1) - (0 if r.random() < 0.15 else 1))
            c.append("DEL %d" % i)
            if i < ln:
                ln -= 1
        else:
            c.append("PRINT")
    c.append("PRINT")
    return lines(len(c), *c)


def t13():
    r = random.Random(113)
    return [lines(6, "INS 0 7", "INS 1 9", "INS 1 8", "PRINT", "DEL 0", "PRINT"),
            lines(4, "DEL 0", "INS 1 5", "INS 0 5", "PRINT"),
            gen_list(r, 10), gen_list(r, 40), gen_list(r, 150)]


P("鏈結串列插入與刪除", 1,
  "請模擬一個以 0 為起始索引的整數串列（類似鏈結串列），初始為空，處理下列指令：\n"
  "INS i x：插入 x，使 x 成為索引 i 的元素（原本索引 ≥ i 的元素往後移）。合法範圍為 0 ≤ i ≤ 目前長度；"
  "不合法時輸出 ERR，串列不變；成功時不輸出。\n"
  "DEL i：刪除索引 i 的元素。合法範圍為 0 ≤ i < 目前長度；不合法時輸出 ERR；成功時不輸出。\n"
  "PRINT：由頭到尾輸出所有元素，以單一空格分隔；串列為空時輸出 EMPTY。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。",
  "依序輸出 ERR 與 PRINT 的結果，每個結果一行。",
  "1 ≤ m ≤ 300；0 ≤ i ≤ 1000；1 ≤ x ≤ 99；保證至少有一個 PRINT 指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
m = int(L[0])
a = []
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'INS':
        k = int(p[1])
        if 0 <= k <= len(a):
            a.insert(k, int(p[2]))
        else:
            print('ERR')
    elif p[0] == 'DEL':
        k = int(p[1])
        if 0 <= k < len(a):
            del a[k]
        else:
            print('ERR')
    else:
        print(' '.join(map(str, a)) if a else 'EMPTY')
''', t13())


# 14
def t14():
    r = random.Random(114)

    def g(a, b):
        return lines("%d %d" % (a, b), *[jn(r.randint(0, 9) for _ in range(b)) for _ in range(a)])
    return [lines("2 3", "1 2 3", "4 5 6"), g(1, 1), g(1, 5), g(5, 5), g(12, 15)]


P("二維格子鄰居總和", 1,
  "給定 r × c 的整數格子。對每個格子，請計算它「上、下、左、右」四個相鄰格子的數值總和（超出邊界的位置視為不存在，不計入）。",
  "第一行為兩個整數 r c。接下來 r 行，每行 c 個整數。",
  "輸出 r 行，每行 c 個整數（以單一空格分隔），第 i 列第 j 個為原格子 (i, j) 的鄰居總和。",
  "1 ≤ r, c ≤ 30；格子數值為 0 ~ 9。",
  r'''
import sys
d = sys.stdin.read().split()
r, c = int(d[0]), int(d[1])
v = list(map(int, d[2:2 + r * c]))
g = [v[i * c:(i + 1) * c] for i in range(r)]
for i in range(r):
    row = []
    for j in range(c):
        s = 0
        for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            a, b = i + di, j + dj
            if 0 <= a < r and 0 <= b < c:
                s += g[a][b]
        row.append(s)
    print(' '.join(map(str, row)))
''', t14())


# 15
def t15():
    r = random.Random(115)
    return [lines(7, "1 2 3 4 5 6 7"), lines(1, 42), lines(4, "9 8 7 6"),
            lines(15, jn(r.randint(1, 99) for _ in range(15))),
            lines(100, jn(r.randint(1, 999) for _ in range(100)))]


P("陣列表示的完全二元樹走訪", 1,
  "一棵完全二元樹以陣列儲存：陣列索引由 1 開始，索引 i 的節點，其左子節點在索引 2i，右子節點在索引 2i+1（若索引超過 n 則不存在）。"
  "請輸出此樹的前序（根、左、右）、中序（左、根、右）與後序（左、右、根）走訪結果。",
  "第一行為整數 n。第二行有 n 個整數，依序為索引 1 到 n 的節點值。",
  "輸出三行，依序為前序、中序、後序走訪的節點值，以單一空格分隔。",
  "1 ≤ n ≤ 200。",
  r'''
import sys
sys.setrecursionlimit(10000)
d = sys.stdin.read().split()
n = int(d[0])
a = [0] + d[1:1 + n]
pre, ino, post = [], [], []
def go(i):
    if i > n:
        return
    pre.append(a[i])
    go(2 * i)
    ino.append(a[i])
    go(2 * i + 1)
    post.append(a[i])
go(1)
print(' '.join(pre))
print(' '.join(ino))
print(' '.join(post))
''', t15())


# ---------------------------------------------------------------- 難度 2
def cmdgen(r, m, spec, tail=None, pre=""):
    """spec: list of (weight, callable returning command string)"""
    ws = [w for w, _ in spec]
    c = [r.choices(spec, ws)[0][1]() for _ in range(m)]
    if tail:
        c.extend(tail)
    return lines(pre + str(len(c)), *c)


# 16
def gen_ms(r, m):
    return cmdgen(r, m, [(4, lambda: "PUSH %d" % r.randint(-20, 20)), (2, lambda: "POP"),
                         (2, lambda: "TOP"), (3, lambda: "MIN")], ["MIN", "TOP"])


def alt16(s):
    L = s.split("\n")
    st, out = [], []
    for ln in L[1:int(L[0]) + 1]:
        p = ln.split()
        if p[0] == "PUSH":
            st.append(int(p[1]))
        elif p[0] == "POP":
            out.append(str(st.pop()) if st else "EMPTY")
        elif p[0] == "TOP":
            out.append(str(st[-1]) if st else "EMPTY")
        else:
            out.append(str(min(st)) if st else "EMPTY")
    return "\n".join(out) + "\n"


def t16():
    r = random.Random(116)
    return [lines(8, "PUSH 3", "PUSH 1", "PUSH 2", "MIN", "POP", "POP", "MIN", "TOP"),
            lines(3, "MIN", "POP", "TOP"), gen_ms(r, 10), gen_ms(r, 50), gen_ms(r, 200)]


P("最小值堆疊", 2,
  "設計一個支援「隨時取得最小值」的堆疊，處理下列指令：\n"
  "PUSH x：把 x 推入堆疊頂端（不輸出）。\n"
  "POP：移除並輸出頂端元素；堆疊為空時輸出 EMPTY。\n"
  "TOP：輸出頂端元素（不移除）；堆疊為空時輸出 EMPTY。\n"
  "MIN：輸出目前堆疊內所有元素的最小值；堆疊為空時輸出 EMPTY。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。",
  "依序輸出 POP、TOP、MIN 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 500；−20 ≤ x ≤ 20；保證至少有一個會輸出的指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
m = int(L[0])
st, mn = [], []
for i in range(1, m + 1):
    p = L[i].split()
    c = p[0]
    if c == 'PUSH':
        x = int(p[1])
        st.append(x)
        mn.append(x if not mn else min(x, mn[-1]))
    elif c == 'POP':
        if st:
            mn.pop()
            print(st.pop())
        else:
            print('EMPTY')
    elif c == 'TOP':
        print(st[-1] if st else 'EMPTY')
    else:
        print(mn[-1] if mn else 'EMPTY')
''', t16(), alt=alt16)


# 17
def gen_undo(r, m):
    def ap():
        return "APPEND " + "".join(r.choice("abcxyz") for _ in range(r.randint(1, 4)))
    return cmdgen(r, m, [(4, ap), (2, lambda: "DELETE %d" % r.randint(1, 6)),
                         (3, lambda: "UNDO"), (2, lambda: "PRINT")], ["PRINT"])


def alt17(s):
    L = s.split("\n")
    text, hist, out = "", [], []
    for ln in L[1:int(L[0]) + 1]:
        p = ln.split()
        if p[0] == "APPEND":
            hist.append(("a", len(p[1])))
            text += p[1]
        elif p[0] == "DELETE":
            k = min(int(p[1]), len(text))
            hist.append(("d", text[len(text) - k:]))
            text = text[:len(text) - k]
        elif p[0] == "UNDO":
            if hist:
                kind, v = hist.pop()
                text = text[:-v] if kind == "a" else text + v
        else:
            out.append(text if text else "(empty)")
    return "\n".join(out) + "\n"


def t17():
    r = random.Random(117)
    return [lines(7, "APPEND abc", "APPEND de", "PRINT", "DELETE 4", "PRINT", "UNDO", "PRINT"),
            lines(5, "UNDO", "PRINT", "APPEND q", "UNDO", "PRINT"), gen_undo(r, 10), gen_undo(r, 40),
            gen_undo(r, 150)]


P("文字編輯器復原功能", 2,
  "文字編輯器起始文字為空字串，並用堆疊記錄操作以支援復原。指令：\n"
  "APPEND s：在文字尾端接上字串 s。\n"
  "DELETE k：刪除文字尾端的 k 個字元；若 k 大於目前文字長度，則刪除全部文字。\n"
  "UNDO：復原最近一次尚未被復原的 APPEND 或 DELETE，使文字回到該次操作之前的內容；若沒有可復原的操作則不做任何事。"
  "（UNDO 本身不能被復原，PRINT 不算操作。）\n"
  "PRINT：輸出目前文字；若為空字串，輸出 (empty)。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。s 是由小寫字母組成、不含空白的字串。",
  "依序輸出每個 PRINT 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 300；1 ≤ |s| ≤ 4；1 ≤ k ≤ 10；保證至少有一個 PRINT 指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
m = int(L[0])
text = ''
hist = []
for i in range(1, m + 1):
    p = L[i].split()
    c = p[0]
    if c == 'APPEND':
        hist.append(text)
        text += p[1]
    elif c == 'DELETE':
        hist.append(text)
        k = int(p[1])
        text = text[:max(0, len(text) - k)]
    elif c == 'UNDO':
        if hist:
            text = hist.pop()
    else:
        print(text if text else '(empty)')
''', t17(), alt=alt17)


# 18
def t18():
    r = random.Random(118)
    return [lines(6, "2 1 5 3 4 6"), lines(4, "5 4 3 2"), lines(10, jn(r.randint(1, 20) for _ in range(10))),
            lines(60, jn(r.randint(1, 100) for _ in range(60))),
            lines(2000, jn(r.randint(1, 10 ** 6) for _ in range(2000)))]


P("下一個較大元素", 2,
  "對序列中的每個位置 i，請找出它右邊第一個「嚴格大於」a[i] 的元素值；若右邊沒有這樣的元素，答案為 -1。"
  "（提示：由右往左或由左往右搭配單調堆疊可在線性時間完成。）",
  "第一行為整數 n。第二行有 n 個整數。",
  "輸出一行 n 個整數，依序為每個位置的答案，以單一空格分隔。",
  "1 ≤ n ≤ 2000；1 ≤ a[i] ≤ 10^6。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
a = list(map(int, d[1:1 + n]))
res = [-1] * n
st = []
for i in range(n):
    while st and a[st[-1]] < a[i]:
        res[st.pop()] = a[i]
    st.append(i)
print(' '.join(map(str, res)))
''', t18(),
  alt=lambda s: (lambda a: " ".join(str(next((y for y in a[i + 1:] if y > a[i]), -1)) for i in range(len(a))) + "\n")(
      list(map(int, s.split()[1:]))))


# 19
def t19():
    r = random.Random(119)

    def g(n, k, hi):
        return lines("%d %d" % (n, k), jn(r.randint(-hi, hi) for _ in range(n)))
    return [lines("8 3", "1 3 -1 -3 5 3 6 7"), lines("3 3", "4 9 2"), g(10, 4, 20), g(100, 7, 100),
            g(3000, 50, 10 ** 6)]


P("滑動視窗最大值", 2,
  "給定長度為 n 的整數序列與視窗大小 k。視窗由最左邊開始，每次向右滑動一格，共有 n−k+1 個視窗位置。"
  "請輸出每個視窗內的最大值。（提示：可用雙端佇列維護遞減的候選索引。）",
  "第一行為兩個整數 n k。第二行有 n 個整數。",
  "輸出一行 n−k+1 個整數，依序為各視窗的最大值，以單一空格分隔。",
  "1 ≤ k ≤ n ≤ 3000；序列元素的絕對值不超過 10^6。",
  r'''
import sys
from collections import deque
d = sys.stdin.read().split()
n, k = int(d[0]), int(d[1])
a = list(map(int, d[2:2 + n]))
dq = deque()
res = []
for i in range(n):
    while dq and a[dq[-1]] <= a[i]:
        dq.pop()
    dq.append(i)
    if dq[0] <= i - k:
        dq.popleft()
    if i >= k - 1:
        res.append(a[dq[0]])
print(' '.join(map(str, res)))
''', t19(),
  alt=lambda s: (lambda d: " ".join(str(max(d[2 + i:2 + i + int(d[1])])) for i in range(int(d[0]) - int(d[1]) + 1)) + "\n")(
      list(map(int, s.split()))))


# 20
def t20():
    r = random.Random(120)
    return [lines("7 3"), lines("5 1"), lines("10 4"), lines("%d %d" % (50, r.randint(2, 60))),
            lines("%d %d" % (1000, 777))]


def alt20(s):
    n, k = map(int, s.split())
    ppl = list(range(1, n + 1))
    idx, out = 0, []
    while ppl:
        idx = (idx + k - 1) % len(ppl)
        out.append(ppl.pop(idx))
    return " ".join(map(str, out)) + "\n"


P("約瑟夫淘汰順序", 2,
  "n 個人編號 1 ~ n，依編號順序圍成一圈。從 1 號開始報數 1, 2, 3, …，報到 k 的人離開圈子，"
  "下一個人（離開者的下一位）重新從 1 開始報數，如此重複直到所有人都離開。請輸出離開的順序。",
  "輸入一行，兩個整數 n k。",
  "輸出一行 n 個整數，依序為離開圈子者的編號，以單一空格分隔。",
  "1 ≤ n ≤ 1000；1 ≤ k ≤ 1000。",
  r'''
import sys
from collections import deque
n, k = map(int, sys.stdin.read().split())
q = deque(range(1, n + 1))
res = []
while q:
    q.rotate(-(k - 1))
    res.append(q.popleft())
print(' '.join(map(str, res)))
''', t20(), alt=alt20)


# 21
def gen_lru(r, c, m, keys):
    cm = []
    for _ in range(m):
        k = r.randint(1, keys)
        cm.append("GET %d" % k if r.random() < 0.45 else "PUT %d %d" % (k, r.randint(1, 99)))
    cm.append("GET 1")
    return lines("%d %d" % (c, len(cm)), *cm)


def alt21(s):
    L = s.split("\n")
    c, m = map(int, L[0].split())
    val, stamp, t, out = {}, {}, 0, []
    for ln in L[1:m + 1]:
        p = ln.split()
        t += 1
        if p[0] == "GET":
            k = p[1]
            if k in val:
                stamp[k] = t
                out.append(val[k])
            else:
                out.append("-1")
        else:
            k = p[1]
            val[k] = p[2]
            stamp[k] = t
            if len(val) > c:
                old = min(stamp, key=stamp.get)
                del val[old]
                del stamp[old]
    ks = sorted(stamp, key=lambda k: -stamp[k])
    out.append(" ".join(ks) if ks else "EMPTY")
    return "\n".join(out) + "\n"


def t21():
    r = random.Random(121)
    return [lines("2 7", "PUT 1 10", "PUT 2 20", "GET 1", "PUT 3 30", "GET 2", "GET 3", "GET 1"),
            lines("1 3", "GET 5", "PUT 5 6", "PUT 7 8"),
            gen_lru(r, 3, 12, 5), gen_lru(r, 4, 60, 8), gen_lru(r, 10, 300, 20)]


P("LRU 快取模擬", 2,
  "快取最多存放 c 組（鍵, 值）。每次存取（成功的 GET 或任何 PUT）都會使該鍵成為「最近使用」。指令：\n"
  "GET k：若鍵 k 存在，輸出其值並使它成為最近使用；否則輸出 -1。\n"
  "PUT k v：把鍵 k 的值設為 v 並成為最近使用（鍵已存在則更新值）；若放入後組數超過 c，移除「最久未使用」的那一組。\n"
  "所有指令處理完畢後，再輸出一行：由「最近使用」到「最久未使用」依序列出目前所有的鍵，以單一空格分隔；若快取為空輸出 EMPTY。",
  "第一行為兩個整數 c m（容量與指令數）。接下來 m 行各一個指令。",
  "依序輸出每個 GET 的結果（每個一行），最後再輸出上述的鍵列表一行。",
  "1 ≤ c ≤ 10；1 ≤ m ≤ 400；鍵與值皆為 1 ~ 99 的整數。",
  r'''
import sys
from collections import OrderedDict
L = sys.stdin.read().split('\n')
c, m = map(int, L[0].split())
od = OrderedDict()
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'GET':
        k = int(p[1])
        if k in od:
            od.move_to_end(k)
            print(od[k])
        else:
            print(-1)
    else:
        k, v = int(p[1]), int(p[2])
        od[k] = v
        od.move_to_end(k)
        if len(od) > c:
            od.popitem(last=False)
print(' '.join(map(str, reversed(list(od.keys())))) if od else 'EMPTY')
''', t21(), alt=alt21)


# 22
def gen_task(r, m):
    names = ["t%d" % i for i in range(1, 30)]
    c = []
    k = 0
    for _ in range(m):
        if r.random() < 0.55:
            k += 1
            c.append("ADD task%d %d" % (k, r.randint(1, 5)))
        else:
            c.append("RUN")
    c.append("RUN")
    return lines(len(c), *c)


def alt22(s):
    L = s.split("\n")
    pend, out = [], []
    for ln in L[1:int(L[0]) + 1]:
        p = ln.split()
        if p[0] == "ADD":
            pend.append((p[1], int(p[2])))
        else:
            if not pend:
                out.append("IDLE")
            else:
                best = 0
                for i in range(len(pend)):
                    if pend[i][1] > pend[best][1]:
                        best = i
                out.append(pend.pop(best)[0])
    return "\n".join(out) + "\n"


def t22():
    r = random.Random(122)
    return [lines(6, "ADD a 2", "ADD b 5", "ADD c 5", "RUN", "RUN", "RUN"),
            lines(3, "RUN", "ADD z 1", "RUN"), gen_task(r, 12), gen_task(r, 50), gen_task(r, 200)]


P("優先權任務排程", 2,
  "排程器維護待辦任務，每個任務有名稱與優先權（整數越大越優先）。指令：\n"
  "ADD name p：加入名為 name、優先權為 p 的任務（不輸出）。\n"
  "RUN：執行並移除目前優先權最高的任務，輸出其名稱；若優先權相同，先被加入者先執行；若沒有任務輸出 IDLE。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。name 為不含空白的字串，且各任務名稱互不相同。",
  "依序輸出每個 RUN 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 300；1 ≤ p ≤ 5；保證至少有一個 RUN 指令。",
  r'''
import sys
import heapq
L = sys.stdin.read().split('\n')
m = int(L[0])
h = []
seq = 0
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'ADD':
        seq += 1
        heapq.heappush(h, (-int(p[2]), seq, p[1]))
    else:
        print(heapq.heappop(h)[2] if h else 'IDLE')
''', t22(), alt=alt22)


# 23
def t23():
    r = random.Random(123)

    def g(n, alpha, ln):
        return lines(n, " ".join("".join(r.choice(alpha) for _ in range(r.randint(1, ln))) for _ in range(n)))
    return [lines(6, "listen silent enlist google gogole cat"), g(5, "ab", 3), g(15, "abc", 3), g(40, "abc", 4),
            g(100, "abcd", 4)]


def alt23(s):
    d = s.split()
    ws = d[1:1 + int(d[0])]
    groups = []
    for w in ws:
        for g in groups:
            if Counter(g[0]) == Counter(w):
                g.append(w)
                break
        else:
            groups.append([w])
    return "\n".join(" ".join(g) for g in groups) + "\n"


P("異位詞分組", 2,
  "若兩個單字使用的字母種類與各字母出現次數完全相同（只是排列順序不同），稱為異位詞，例如 listen 與 silent。"
  "請把輸入的單字依異位詞關係分組。組的順序依「該組第一個單字在輸入中的位置」，組內單字依輸入順序排列。",
  "第一行為整數 n。第二行有 n 個單字（小寫英文字母），以空白分隔。",
  "每組輸出一行，組內單字以單一空格分隔。",
  "1 ≤ n ≤ 200；每個單字長度 1 ~ 6。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
g = {}
for w in d[1:1 + n]:
    g.setdefault(''.join(sorted(w)), []).append(w)
for v in g.values():
    print(' '.join(v))
''', t23(), alt=alt23)


# 24
def t24():
    r = random.Random(124)

    def g(n, t, hi):
        return lines("%d %d" % (n, t), jn(r.randint(1, hi) for _ in range(n)))
    return [lines("6 10", "3 7 5 5 2 8"), lines("3 100", "1 2 3"), g(10, 10, 9), g(100, 20, 15), g(2000, 100, 60)]


P("兩數和配對計數", 2,
  "給定長度為 n 的整數序列與目標值 T，請計算有多少組索引 (i, j) 滿足 i < j 且 a[i] + a[j] = T。"
  "數值相同但位置不同的元素視為不同的配對。",
  "第一行為兩個整數 n T。第二行有 n 個整數。",
  "輸出一個整數，為符合條件的配對數量。",
  "1 ≤ n ≤ 2000；1 ≤ a[i] ≤ 10^6；1 ≤ T ≤ 2×10^6。答案可能超過一百萬，請使用足夠大的整數型別。",
  r'''
import sys
d = sys.stdin.read().split()
n, t = int(d[0]), int(d[1])
cnt = {}
ans = 0
for x in map(int, d[2:2 + n]):
    ans += cnt.get(t - x, 0)
    cnt[x] = cnt.get(x, 0) + 1
print(ans)
''', t24(),
  alt=lambda s: (lambda d: str(sum(1 for i in range(int(d[0])) for j in range(i + 1, int(d[0]))
                                   if d[2 + i] + d[2 + j] == d[1])) + "\n")(list(map(int, s.split()))))


# 25
def t25():
    r = random.Random(125)

    def g(n, hi):
        iv = []
        for _ in range(n):
            a = r.randint(0, hi)
            iv.append((a, a + r.randint(0, hi // 8 + 1)))
        return lines(n, *["%d %d" % x for x in iv])
    return [lines(4, "1 3", "2 6", "8 10", "15 18"), lines(3, "1 3", "3 5", "6 7"), g(8, 30), g(30, 100),
            g(200, 1000)]


def alt25(s):
    d = list(map(int, s.split()))
    iv = [[d[1 + 2 * i], d[2 + 2 * i]] for i in range(d[0])]
    changed = True
    while changed:
        changed = False
        for i in range(len(iv)):
            for j in range(i + 1, len(iv)):
                if iv[i][0] <= iv[j][1] and iv[j][0] <= iv[i][1]:
                    iv[i] = [min(iv[i][0], iv[j][0]), max(iv[i][1], iv[j][1])]
                    del iv[j]
                    changed = True
                    break
            if changed:
                break
    iv.sort()
    return "\n".join("%d %d" % tuple(x) for x in iv) + "\n"


P("區間合併", 2,
  "給定 n 個閉區間 [l, r]。若兩個區間至少共有一個共同的點（例如 [1,3] 與 [3,5] 共用點 3），就必須合併成一個區間 [最小左端, 最大右端]；"
  "合併後的新區間還要繼續與其他區間比較，直到沒有任何兩個區間可合併。注意 [1,3] 與 [4,5] 沒有共同點，不合併。",
  "第一行為整數 n。接下來 n 行，每行兩個整數 l r（l ≤ r）。區間不保證已排序。",
  "輸出合併後的所有區間，依左端點由小到大，每個區間一行，格式為「l r」。",
  "1 ≤ n ≤ 300；0 ≤ l ≤ r ≤ 10^6。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
iv = sorted((int(d[1 + 2 * i]), int(d[2 + 2 * i])) for i in range(n))
res = []
for l, r in iv:
    if res and l <= res[-1][1]:
        res[-1][1] = max(res[-1][1], r)
    else:
        res.append([l, r])
for l, r in res:
    print(l, r)
''', t25(), alt=alt25)


# 26
def t26():
    r = random.Random(126)

    def g(n, hi):
        iv = []
        for _ in range(n):
            a = r.randint(0, hi)
            iv.append((a, a + r.randint(1, hi // 5 + 1)))
        return lines(n, *["%d %d" % x for x in iv])
    return [lines(4, "0 30", "5 10", "15 20", "10 15"), lines(2, "1 2", "2 3"), g(10, 30), g(50, 200),
            g(300, 1000)]


def alt26(s):
    d = list(map(int, s.split()))
    diff = [0] * 3000
    for i in range(d[0]):
        diff[d[1 + 2 * i]] += 1
        diff[d[2 + 2 * i]] -= 1
    cur = best = 0
    for x in diff:
        cur += x
        best = max(best, cur)
    return str(best) + "\n"


P("會議室最少數量", 2,
  "有 n 場會議，第 i 場從時間 s 開始、到時間 e 結束（半開區間 [s, e)：在時間 e 的瞬間已經結束）。"
  "因此一場會議結束的時間若等於另一場開始的時間，兩者不衝突，可共用同一間會議室。"
  "請問最少需要幾間會議室，才能讓所有會議都順利舉行？",
  "第一行為整數 n。接下來 n 行，每行兩個整數 s e（s < e）。",
  "輸出一個整數，為最少需要的會議室數量。",
  "1 ≤ n ≤ 300；0 ≤ s < e ≤ 2000。",
  r'''
import sys
import heapq
d = sys.stdin.read().split()
n = int(d[0])
mt = sorted((int(d[1 + 2 * i]), int(d[2 + 2 * i])) for i in range(n))
h = []
for s, e in mt:
    if h and h[0] <= s:
        heapq.heapreplace(h, e)
    else:
        heapq.heappush(h, e)
print(len(h))
''', t26(), alt=alt26)


# 27
def mat(r, a, b, lo=1, hi=99):
    return [[r.randint(lo, hi) for _ in range(b)] for _ in range(a)]


def mtxt(a, b, M):
    return lines("%d %d" % (a, b), *[jn(row) for row in M])


def t27():
    r = random.Random(127)
    return [mtxt(3, 3, [[1, 2, 3], [4, 5, 6], [7, 8, 9]]), mtxt(1, 4, [[1, 2, 3, 4]]), mtxt(4, 1, [[1], [2], [3], [4]]),
            mtxt(4, 6, mat(r, 4, 6)), mtxt(15, 11, mat(r, 15, 11))]


def alt27(s):
    d = list(map(int, s.split()))
    r, c = d[0], d[1]
    g = [d[2 + i * c:2 + (i + 1) * c] for i in range(r)]
    seen = [[False] * c for _ in range(r)]
    i = j = 0
    di, dj = 0, 1
    out = []
    for _ in range(r * c):
        out.append(g[i][j])
        seen[i][j] = True
        ni, nj = i + di, j + dj
        if not (0 <= ni < r and 0 <= nj < c) or seen[ni][nj]:
            di, dj = dj, -di
            ni, nj = i + di, j + dj
        i, j = ni, nj
    return " ".join(map(str, out)) + "\n"


P("矩陣螺旋走訪", 2,
  "給定 r × c 的整數矩陣，請從左上角 (1,1) 出發，先向右走到最右邊，再向下、向左、向上……"
  "以順時針方向一圈一圈往內走，直到每個元素都恰好走過一次，依序輸出經過的元素。",
  "第一行為兩個整數 r c。接下來 r 行，每行 c 個整數。",
  "輸出一行 r×c 個整數，為螺旋走訪的結果，以單一空格分隔。",
  "1 ≤ r, c ≤ 30；元素為 1 ~ 99 的整數。",
  r'''
import sys
d = sys.stdin.read().split()
r, c = int(d[0]), int(d[1])
v = list(map(int, d[2:2 + r * c]))
g = [v[i * c:(i + 1) * c] for i in range(r)]
top, bot, left, right = 0, r - 1, 0, c - 1
res = []
while top <= bot and left <= right:
    for j in range(left, right + 1):
        res.append(g[top][j])
    for i in range(top + 1, bot + 1):
        res.append(g[i][right])
    if top < bot:
        for j in range(right - 1, left - 1, -1):
            res.append(g[bot][j])
    if left < right:
        for i in range(bot - 1, top, -1):
            res.append(g[i][left])
    top += 1
    bot -= 1
    left += 1
    right -= 1
print(' '.join(map(str, res)))
''', t27(), alt=alt27)


# 28
def t28():
    r = random.Random(128)
    return [mtxt(2, 3, [[1, 2, 3], [4, 5, 6]]), mtxt(1, 1, [[7]]), mtxt(5, 2, mat(r, 5, 2)), mtxt(8, 8, mat(r, 8, 8)),
            mtxt(20, 13, mat(r, 20, 13))]


P("矩陣順時針旋轉", 2,
  "請把 r × c 的矩陣順時針旋轉 90 度後輸出。旋轉後的矩陣有 c 列、r 行：原本最左邊一行由下往上變成新矩陣的第一列。",
  "第一行為兩個整數 r c。接下來 r 行，每行 c 個整數。",
  "輸出旋轉後的矩陣，共 c 行，每行 r 個整數，以單一空格分隔。",
  "1 ≤ r, c ≤ 30；元素為 1 ~ 99 的整數。",
  r'''
import sys
d = sys.stdin.read().split()
r, c = int(d[0]), int(d[1])
v = d[2:2 + r * c]
g = [v[i * c:(i + 1) * c] for i in range(r)]
for i in range(c):
    print(' '.join(g[r - 1 - j][i] for j in range(r)))
''', t28(),
  alt=lambda s: (lambda d: "\n".join(" ".join(map(str, row)) for row in zip(
      *[d[2 + i * d[1]:2 + (i + 1) * d[1]] for i in range(d[0])][::-1])) + "\n")(list(map(int, s.split()))))


# 29
def grid01(r, a, b, p):
    return [("".join("1" if r.random() < p else "0" for _ in range(b))) for _ in range(a)]


def t29():
    r = random.Random(129)

    def g(a, b, p):
        return lines("%d %d" % (a, b), *grid01(r, a, b, p))
    return [lines("4 5", "11000", "11010", "00110", "00001"), lines("2 2", "00", "00"), g(5, 6, 0.5), g(12, 12, 0.45),
            g(30, 40, 0.55)]


def alt29(s):
    d = s.split()
    r, c = int(d[0]), int(d[1])
    g = d[2:2 + r]
    par = list(range(r * c))

    def f(x):
        while par[x] != x:
            par[x] = par[par[x]]
            x = par[x]
        return x
    for i in range(r):
        for j in range(c):
            if g[i][j] == "1":
                if i + 1 < r and g[i + 1][j] == "1":
                    par[f(i * c + j)] = f((i + 1) * c + j)
                if j + 1 < c and g[i][j + 1] == "1":
                    par[f(i * c + j)] = f(i * c + j + 1)
    cnt = Counter(f(i * c + j) for i in range(r) for j in range(c) if g[i][j] == "1")
    return "%d %d\n" % (len(cnt), max(cnt.values()) if cnt else 0)


P("島嶼數量與最大面積", 2,
  "地圖是 r × c 的格子，'1' 代表陸地，'0' 代表海水。上下左右相鄰（不含斜角）的陸地連成同一座島嶼。"
  "請算出島嶼的數量，以及面積（格數）最大的島嶼的面積。",
  "第一行為兩個整數 r c。接下來 r 行，每行是長度為 c 的 0/1 字串（沒有空白）。",
  "輸出一行兩個整數：島嶼數量與最大面積，以單一空格分隔。若沒有島嶼則輸出 0 0。",
  "1 ≤ r, c ≤ 40。",
  r'''
import sys
from collections import deque
d = sys.stdin.read().split()
r, c = int(d[0]), int(d[1])
g = d[2:2 + r]
seen = [[False] * c for _ in range(r)]
cnt = best = 0
for i in range(r):
    for j in range(c):
        if g[i][j] == '1' and not seen[i][j]:
            cnt += 1
            size = 0
            seen[i][j] = True
            q = deque([(i, j)])
            while q:
                x, y = q.popleft()
                size += 1
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    a, b = x + dx, y + dy
                    if 0 <= a < r and 0 <= b < c and g[a][b] == '1' and not seen[a][b]:
                        seen[a][b] = True
                        q.append((a, b))
            best = max(best, size)
print(cnt, best)
''', t29(), alt=alt29)


# 30
def t30():
    r = random.Random(130)

    def g(n, S, hi):
        return lines("%d %d" % (n, S), jn(r.randint(1, hi) for _ in range(n)))
    return [lines("4 5", "1 2 3 4"), lines("3 100", "1 2 3"), g(8, 15, 9), g(12, 40, 15), g(15, 70, 20)]


def alt30(s):
    d = list(map(int, s.split()))
    n, S = d[0], d[1]
    w = d[2:2 + n]
    ms = []
    for k in range(1, n + 1):
        for comb in itertools.combinations(range(n), k):
            if sum(w[i] for i in comb) == S:
                ms.append(sum(1 << i for i in comb))
    return "%d %d\n" % (len(ms), min(ms) if ms else -1)


P("位元遮罩子集和", 2,
  "有 n 個物品，第 i 個物品（i 由 0 起算）的重量為 w[i]。選取物品的方式可用一個整數「遮罩」表示："
  "遮罩的第 i 個位元為 1 代表選了第 i 個物品，例如遮罩 5（二進位 101）代表選第 0 與第 2 個物品。"
  "請算出有多少種非空的選法，使被選物品的重量總和恰好等於 S，並輸出其中「遮罩數值最小」的那一種。",
  "第一行為兩個整數 n S。第二行有 n 個整數 w[0] … w[n−1]。",
  "輸出一行兩個整數：符合條件的選法數量、最小的遮罩數值，以單一空格分隔。若沒有任何符合的選法，輸出 0 -1。",
  "1 ≤ n ≤ 15；1 ≤ w[i] ≤ 100；1 ≤ S ≤ 1500。",
  r'''
import sys
d = sys.stdin.read().split()
n, S = int(d[0]), int(d[1])
w = list(map(int, d[2:2 + n]))
cnt = 0
best = -1
for mask in range(1, 1 << n):
    t = 0
    for i in range(n):
        if mask >> i & 1:
            t += w[i]
    if t == S:
        cnt += 1
        if best < 0:
            best = mask
print(cnt, best)
''', t30(), alt=alt30)


# 31
def t31():
    r = random.Random(131)

    def g(k, hi):
        v = r.sample(range(1, hi), k + 2)
        arr = v[:k] * 2 + v[k:k + 2]
        r.shuffle(arr)
        return lines(len(arr), jn(arr))
    return [lines(6, "1 2 1 3 2 5"), lines(2, "9 4"), g(3, 20), g(30, 1000), g(400, 10 ** 6)]


P("兩個落單的數", 2,
  "一個整數序列中，恰有兩個數字各出現一次，其餘每個數字都恰好出現兩次。請找出這兩個只出現一次的數字。"
  "（提示：把全部數字做 XOR，可得兩個落單數的 XOR；再用其任一個為 1 的位元把數字分成兩組。）",
  "第一行為整數 n。第二行有 n 個整數。",
  "輸出一行兩個整數，由小到大排列，以單一空格分隔。",
  "2 ≤ n ≤ 1000，且 n 為偶數；數字為 1 ~ 10^6 的整數；保證兩個落單數不相等。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
a = list(map(int, d[1:1 + n]))
x = 0
for v in a:
    x ^= v
low = x & -x
p = q = 0
for v in a:
    if v & low:
        p ^= v
    else:
        q ^= v
print(min(p, q), max(p, q))
''', t31(),
  alt=lambda s: " ".join(map(str, sorted(int(k) for k, v in Counter(s.split()[1:]).items() if v == 1))) + "\n")


# 32
def t32():
    r = random.Random(132)

    def g(n, hi):
        return lines(n, jn(r.randint(1, hi) for _ in range(n)))
    return [lines(6, "5 3 8 1 4 5"), lines(1, 7), g(10, 20), g(40, 60), g(200, 1000)]


def alt32(s):
    d = s.split()
    vals = list(map(int, d[1:1 + int(d[0])]))
    root = None

    def ins(t, v):
        if t is None:
            return [v, None, None]
        if v < t[0]:
            t[1] = ins(t[1], v)
        elif v > t[0]:
            t[2] = ins(t[2], v)
        return t
    for v in vals:
        root = ins(root, v)

    def h(t):
        return 0 if t is None else 1 + max(h(t[1]), h(t[2]))

    def pre(t):
        return [] if t is None else [t[0]] + pre(t[1]) + pre(t[2])

    def ino(t):
        return [] if t is None else ino(t[1]) + [t[0]] + ino(t[2])
    return "%s\n%d\n%s\n" % (jn(ino(root)), h(root), jn(pre(root)))


P("二元搜尋樹插入與走訪", 2,
  "二元搜尋樹（BST）的規則：每個節點的左子樹所有值都較小，右子樹所有值都較大。"
  "請依序把 n 個整數插入一棵空的 BST（若值已在樹中則忽略該次插入），然後輸出樹的中序走訪、樹高與前序走訪。"
  "樹高定義為「從根到最深節點經過的節點數」（只有根時為 1）。請用陣列（左子、右子索引陣列）實作節點。",
  "第一行為整數 n。第二行有 n 個整數，依序為要插入的值。",
  "輸出三行：第一行為中序走訪（以單一空格分隔）；第二行為樹高；第三行為前序走訪（以單一空格分隔）。",
  "1 ≤ n ≤ 200；值為 1 ~ 1000 的整數。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
vals = list(map(int, d[1:1 + n]))
key, L, R = [], [], []
def new(v):
    key.append(v)
    L.append(-1)
    R.append(-1)
    return len(key) - 1
for v in vals:
    if not key:
        new(v)
        continue
    cur = 0
    while True:
        if v == key[cur]:
            break
        side = L if v < key[cur] else R
        if side[cur] == -1:
            side[cur] = new(v)
            break
        cur = side[cur]
ino, pre = [], []
def go(u):
    if u < 0:
        return 0
    pre.append(key[u])
    a = go(L[u])
    ino.append(key[u])
    b = go(R[u])
    return 1 + max(a, b)
sys.setrecursionlimit(10000)
h = go(0)
print(' '.join(map(str, ino)))
print(h)
print(' '.join(map(str, pre)))
''', t32(), alt=alt32)


# 33
def gen_cur(r, m):
    def ins():
        return "INSERT " + r.choice("abcdefgh")
    return cmdgen(r, m, [(5, ins), (2, lambda: "LEFT"), (2, lambda: "RIGHT"), (2, lambda: "BACKSPACE"),
                         (2, lambda: "PRINT")], ["PRINT"])


def alt33(s):
    L = s.split("\n")
    left, right, out = [], [], []
    for ln in L[1:int(L[0]) + 1]:
        p = ln.split()
        c = p[0]
        if c == "INSERT":
            left.append(p[1])
        elif c == "LEFT":
            if left:
                right.insert(0, left.pop())
        elif c == "RIGHT":
            if right:
                left.append(right.pop(0))
        elif c == "BACKSPACE":
            if left:
                left.pop()
        else:
            out.append("".join(left) + "|" + "".join(right))
    return "\n".join(out) + "\n"


def t33():
    r = random.Random(133)
    return [lines(8, "INSERT a", "INSERT b", "LEFT", "INSERT c", "PRINT", "RIGHT", "BACKSPACE", "PRINT"),
            lines(4, "LEFT", "BACKSPACE", "RIGHT", "PRINT"), gen_cur(r, 12), gen_cur(r, 40), gen_cur(r, 200)]


P("游標文字編輯器", 2,
  "文字編輯器內有一個游標，游標位於某兩個字元之間（或最前、最後）。起始文字為空、游標在最前面。指令：\n"
  "INSERT c：在游標處插入字元 c，游標停在新字元的右邊。\n"
  "LEFT：游標左移一格；若游標已在最前面則不動。\n"
  "RIGHT：游標右移一格；若游標已在最後面則不動。\n"
  "BACKSPACE：刪除游標左邊的那個字元；若游標左邊沒有字元則不動。\n"
  "PRINT：輸出目前文字，並用字元 | 表示游標位置（例如游標在 a 與 b 之間，輸出 a|b）。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。c 為一個小寫英文字母。",
  "依序輸出每個 PRINT 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 300；保證至少有一個 PRINT 指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
m = int(L[0])
left, right = [], []
for i in range(1, m + 1):
    p = L[i].split()
    c = p[0]
    if c == 'INSERT':
        left.append(p[1])
    elif c == 'LEFT':
        if left:
            right.append(left.pop())
    elif c == 'RIGHT':
        if right:
            left.append(right.pop())
    elif c == 'BACKSPACE':
        if left:
            left.pop()
    else:
        print(''.join(left) + '|' + ''.join(reversed(right)))
''', t33(), alt=alt33)


# 34
def gen_ring(r, c, m):
    return cmdgen(r, m, [(4, lambda: "ENQ %d" % r.randint(1, 99)), (3, lambda: "DEQ"), (2, lambda: "STATE")],
                  ["STATE"], pre="%d " % c)


def alt34(s):
    L = s.split("\n")
    c, m = map(int, L[0].split())
    arr = ["."] * c
    h = t = 0  # 單調遞增計數器
    out = []
    for ln in L[1:m + 1]:
        p = ln.split()
        if p[0] == "ENQ":
            if t - h == c:
                out.append("FULL")
            else:
                arr[t % c] = p[1]
                t += 1
        elif p[0] == "DEQ":
            if t == h:
                out.append("EMPTY")
            else:
                out.append(arr[h % c])
                arr[h % c] = "."
                h += 1
        else:
            out.append(" ".join(arr))
    return "\n".join(out) + "\n"


def t34():
    r = random.Random(134)
    return [lines("3 8", "ENQ 5", "ENQ 6", "ENQ 7", "ENQ 8", "DEQ", "ENQ 9", "STATE", "DEQ"),
            lines("2 3", "DEQ", "STATE", "ENQ 1"), gen_ring(r, 3, 12), gen_ring(r, 5, 50), gen_ring(r, 8, 200)]


P("環狀佇列", 2,
  "環狀佇列（ring buffer）使用固定大小 c 的陣列，搭配「隊首索引 head」與「元素個數 size」：新元素放在索引 (head + size) mod c，"
  "移除時 head 前進一格（mod c）。陣列起始每格皆為空，以 . 表示，head 起始為 0。指令：\n"
  "ENQ x：若佇列已滿（size = c）則輸出 FULL；否則把 x 放入。\n"
  "DEQ：若佇列為空輸出 EMPTY；否則輸出隊首元素，並把該格清回空（.）。\n"
  "STATE：輸出陣列由索引 0 到 c−1 的實際內容，以單一空格分隔，空格子用 . 表示。",
  "第一行為兩個整數 c m（陣列大小與指令數）。接下來 m 行各一個指令。",
  "依序輸出 FULL、EMPTY、DEQ 的結果與 STATE 的結果，每個結果一行。",
  "1 ≤ c ≤ 8；1 ≤ m ≤ 300；1 ≤ x ≤ 99；保證至少有一個會輸出的指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
c, m = map(int, L[0].split())
arr = ['.'] * c
head = size = 0
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'ENQ':
        if size == c:
            print('FULL')
        else:
            arr[(head + size) % c] = p[1]
            size += 1
    elif p[0] == 'DEQ':
        if size == 0:
            print('EMPTY')
        else:
            print(arr[head])
            arr[head] = '.'
            head = (head + 1) % c
            size -= 1
    else:
        print(' '.join(arr))
''', t34(), alt=alt34)


# 35
def gen_uf(r, n, m):
    def u():
        return "UNION %d %d" % (r.randint(1, n), r.randint(1, n))
    return cmdgen(r, m, [(3, u), (3, lambda: "FIND %d %d" % (r.randint(1, n), r.randint(1, n))),
                         (2, lambda: "SIZE %d" % r.randint(1, n))], ["SIZE 1"], pre="%d " % n)


def alt35(s):
    L = s.split("\n")
    n, m = map(int, L[0].split())
    comp = list(range(n + 1))
    out = []
    for ln in L[1:m + 1]:
        p = ln.split()
        if p[0] == "UNION":
            a, b = comp[int(p[1])], comp[int(p[2])]
            if a != b:
                comp = [a if x == b else x for x in comp]
        elif p[0] == "FIND":
            out.append("YES" if comp[int(p[1])] == comp[int(p[2])] else "NO")
        else:
            out.append(str(comp[1:].count(comp[int(p[1])])))
    return "\n".join(out) + "\n"


def t35():
    r = random.Random(135)
    return [lines("5 7", "UNION 1 2", "UNION 3 4", "FIND 1 2", "FIND 1 3", "UNION 2 3", "FIND 1 4", "SIZE 4"),
            lines("1 2", "FIND 1 1", "SIZE 1"), gen_uf(r, 6, 12), gen_uf(r, 20, 60), gen_uf(r, 100, 300)]


P("並查集連通群組", 2,
  "有 n 個元素（編號 1 ~ n），一開始每個元素自成一個群組。指令：\n"
  "UNION a b：把 a 所在群組與 b 所在群組合併（若已在同一群組則不做事，不輸出）。\n"
  "FIND a b：若 a 與 b 在同一群組輸出 YES，否則輸出 NO。\n"
  "SIZE a：輸出 a 所在群組的元素個數。",
  "第一行為兩個整數 n m（元素數與指令數）。接下來 m 行各一個指令。",
  "依序輸出 FIND 與 SIZE 指令的結果，每個結果一行。",
  "1 ≤ n ≤ 100；1 ≤ m ≤ 400；保證至少有一個 FIND 或 SIZE 指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
n, m = map(int, L[0].split())
par = list(range(n + 1))
sz = [1] * (n + 1)
def find(x):
    while par[x] != x:
        par[x] = par[par[x]]
        x = par[x]
    return x
for i in range(1, m + 1):
    p = L[i].split()
    if p[0] == 'UNION':
        a, b = find(int(p[1])), find(int(p[2]))
        if a != b:
            if sz[a] < sz[b]:
                a, b = b, a
            par[b] = a
            sz[a] += sz[b]
    elif p[0] == 'FIND':
        print('YES' if find(int(p[1])) == find(int(p[2])) else 'NO')
    else:
        print(sz[find(int(p[1]))])
''', t35(), alt=alt35)


# ---------------------------------------------------------------- 難度 3
# 36
def t36():
    r = random.Random(136)

    def g(n, hi):
        return lines(n, jn(r.randint(-hi, hi) for _ in range(n)))
    return [lines(5, "5 2 8 1 9"), lines(1, -4), g(8, 20), g(60, 100), g(3000, 10 ** 6)]


def alt36(s):
    import bisect
    d = list(map(int, s.split()))
    a, res = [], []
    for x in d[1:1 + d[0]]:
        bisect.insort(a, x)
        res.append(a[(len(a) - 1) // 2])
    return jn(res) + "\n"


P("資料流中位數", 3,
  "數字一個接一個加入，每加入一個數字後，請輸出「目前所有已加入數字」的中位數。"
  "若個數為奇數，中位數是排序後正中間的數；若個數為偶數，取排序後中間兩個數中「較小」的那一個。"
  "（提示：用一個最大堆積存較小的一半、一個最小堆積存較大的一半。）",
  "第一行為整數 n。第二行有 n 個整數，依序為加入的數字。",
  "輸出一行 n 個整數，第 i 個為加入前 i 個數字後的中位數，以單一空格分隔。",
  "1 ≤ n ≤ 5000；數字絕對值不超過 10^6。",
  r'''
import sys
import heapq
d = sys.stdin.read().split()
n = int(d[0])
lo, hi = [], []  # lo: 最大堆積(存負值)，hi: 最小堆積
res = []
for x in map(int, d[1:1 + n]):
    if not lo or x <= -lo[0]:
        heapq.heappush(lo, -x)
    else:
        heapq.heappush(hi, x)
    if len(lo) > len(hi) + 1:
        heapq.heappush(hi, -heapq.heappop(lo))
    elif len(hi) > len(lo):
        heapq.heappush(lo, -heapq.heappop(hi))
    res.append(-lo[0])
print(' '.join(map(str, res)))
''', t36(), alt=alt36)


# 37
def t37():
    r = random.Random(137)
    ws = ["ant", "bee", "cow", "dog", "elk", "fox", "gnu", "hen", "ibis", "jay", "kiwi", "lynx"]

    def g(n, k, m):
        return lines("%d %d" % (n, k), " ".join(r.choice(ws[:m]) for _ in range(n)))
    return [lines("8 2", "a b a c b a d d"), lines("3 5", "x y x"), g(10, 3, 4), g(60, 4, 8), g(500, 6, 12)]


def alt37(s):
    d = s.split()
    n, k = int(d[0]), int(d[1])
    cnt = Counter(d[2:2 + n])
    items = list(cnt.items())
    out = []
    for _ in range(min(k, len(items))):
        best = items[0]
        for it in items:
            if it[1] > best[1] or (it[1] == best[1] and it[0] < best[0]):
                best = it
        items.remove(best)
        out.append("%s %d" % best)
    return "\n".join(out) + "\n"


P("前 K 名高頻單字", 3,
  "給定一串單字，請找出出現次數最多的前 k 個不同單字。排序規則：次數多者在前；次數相同時，字典順序（依 ASCII）較小者在前。"
  "若不同單字的總數少於 k，則全部輸出。",
  "第一行為兩個整數 n k。第二行有 n 個以空白分隔的單字（小寫英文字母）。",
  "依排名輸出，每行一個「單字 次數」。",
  "1 ≤ k ≤ 20；1 ≤ n ≤ 1000；單字長度 1 ~ 10。",
  r'''
import sys
import heapq
d = sys.stdin.read().split()
n, k = int(d[0]), int(d[1])
cnt = {}
for w in d[2:2 + n]:
    cnt[w] = cnt.get(w, 0) + 1
for w, c in heapq.nsmallest(k, cnt.items(), key=lambda it: (-it[1], it[0])):
    print(w, c)
''', t37(), alt=alt37)


# 38
def t38():
    r = random.Random(138)

    def g(n, hi):
        return lines(n, jn(r.randint(0, hi) for _ in range(n)))
    return [lines(6, "2 1 5 6 2 3"), lines(1, 0), g(10, 9), g(100, 50), g(1500, 10 ** 4)]


def alt38(s):
    d = list(map(int, s.split()))
    h = d[1:1 + d[0]]
    best = 0
    for i in range(len(h)):
        mn = h[i]
        for j in range(i, len(h)):
            mn = min(mn, h[j])
            best = max(best, mn * (j - i + 1))
    return str(best) + "\n"


P("直方圖最大矩形", 3,
  "直方圖由 n 根相鄰的長條組成，每根寬度為 1，第 i 根高度為 h[i]。"
  "請找出能完全放在直方圖內（矩形的每一欄高度都不超過對應長條）的最大矩形面積。"
  "（提示：單調遞增堆疊，可在 O(n) 完成。）",
  "第一行為整數 n。第二行有 n 個非負整數。",
  "輸出一個整數，為最大矩形面積。",
  "1 ≤ n ≤ 1500；0 ≤ h[i] ≤ 10^4。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
h = list(map(int, d[1:1 + n])) + [0]
st = []
best = 0
for i, x in enumerate(h):
    start = i
    while st and st[-1][1] >= x:
        s, hh = st.pop()
        best = max(best, hh * (i - s))
        start = s
    st.append((start, x))
print(best)
''', t38(), alt=alt38)


# 39
def t39():
    r = random.Random(139)

    def g(L, n):
        iv = []
        for _ in range(n):
            a = r.randint(0, L)
            iv.append((a, min(L + 3, a + r.randint(0, L // 3 + 1))))
        return lines("%d %d" % (L, n), *["%d %d" % x for x in iv])
    return [lines("10 4", "0 4", "3 7", "6 12", "1 2"), lines("5 2", "0 2", "3 5"), g(20, 12), g(60, 25), g(100, 50)]


def alt39(s):
    d = list(map(int, s.split()))
    L, n = d[0], d[1]
    iv = [(d[2 + 2 * i], min(d[3 + 2 * i], L)) for i in range(n) if d[2 + 2 * i] <= L]
    INF = 10 ** 9
    dp = [INF] * (L + 1)
    dp[0] = 0
    ch = True
    while ch:
        ch = False
        for a, b in iv:
            if a < b or (a == b and False):
                m = min(dp[a:b + 1]) + 1
                if m < dp[b]:
                    dp[b] = m
                    ch = True
        for x in range(L - 1, -1, -1):  # 覆蓋到 x+1 必然覆蓋到 x
            if dp[x + 1] < dp[x]:
                dp[x] = dp[x + 1]
                ch = True
    return str(dp[L] if dp[L] < INF else -1) + "\n"


P("線段最少覆蓋數", 3,
  "在數線上要完整覆蓋區段 [0, L]。給定 n 條線段 [a, b]（a ≤ b，兩端點都算被覆蓋，線段可視為連續的實數區間）。"
  "兩條線段只要共用端點（例如 [0,4] 與 [4,9]）就能無縫銜接。請求出最少要選幾條線段，才能使 [0, L] 的每個點都被覆蓋；若不可能，輸出 -1。",
  "第一行為兩個整數 L n。接下來 n 行，每行兩個整數 a b。",
  "輸出一個整數，為最少線段數或 -1。",
  "1 ≤ L ≤ 100；1 ≤ n ≤ 60；0 ≤ a ≤ b ≤ 200。",
  r'''
import sys
d = sys.stdin.read().split()
L, n = int(d[0]), int(d[1])
iv = sorted((int(d[2 + 2 * i]), int(d[3 + 2 * i])) for i in range(n))
reach = 0
cnt = 0
i = 0
while reach < L:
    best = reach
    while i < n and iv[i][0] <= reach:
        best = max(best, iv[i][1])
        i += 1
    if best == reach:
        cnt = -1
        break
    reach = best
    cnt += 1
print(cnt)
''', t39(), alt=alt39)


# 40
def t40():
    r = random.Random(140)

    def g(k, mx, hi):
        ls = []
        for _ in range(k):
            ln = r.randint(1, mx)
            ls.append(sorted(r.randint(1, hi) for _ in range(ln)))
        return lines(k, *[jn([len(x)] + x) for x in ls])
    return [lines(3, "3 1 4 7", "2 2 4", "1 4"), lines(1, "2 5 5"), g(3, 4, 8), g(6, 10, 30), g(20, 40, 100)]


P("多序列合併來源標記", 3,
  "有 k 個已由小到大排好（可有重複值）的序列，編號 1 ~ k。請把它們合併成一個由小到大的序列，"
  "輸出時每個元素寫成「數值:來源序列編號」。當數值相同時，來源編號較小的排在前面；同一序列內的相同數值保持原本的先後。"
  "（提示：用最小堆積，每次取出各序列目前最前端元素中最小者。）",
  "第一行為整數 k。接下來 k 行，每行先是整數 len（該序列長度），後面接 len 個整數，皆由小到大排列。",
  "輸出一行，所有元素以單一空格分隔。",
  "1 ≤ k ≤ 20；每個序列長度 1 ~ 40；數值為 1 ~ 100。",
  r'''
import sys
import heapq
L = sys.stdin.read().split('\n')
k = int(L[0])
seqs = []
for i in range(1, k + 1):
    p = list(map(int, L[i].split()))
    seqs.append(p[1:1 + p[0]])
h = [(seqs[i][0], i, 0) for i in range(k)]
heapq.heapify(h)
res = []
while h:
    v, i, j = heapq.heappop(h)
    res.append('%d:%d' % (v, i + 1))
    if j + 1 < len(seqs[i]):
        heapq.heappush(h, (seqs[i][j + 1], i, j + 1))
print(' '.join(res))
''', t40(),
  alt=lambda s: (lambda L: " ".join("%d:%d" % (v, i + 1) for v, i in sorted(
      (int(x), i) for i in range(int(L[0])) for x in L[1 + i].split()[1:])) + "\n")(s.split("\n")))


# 41
def t41():
    r = random.Random(141)

    def g(a, b, p):
        cells = [["#" if r.random() < p else "." for _ in range(b)] for _ in range(a)]
        cells[0][0] = "S"
        cells[a - 1][b - 1] = "E"
        return lines("%d %d" % (a, b), *["".join(x) for x in cells])
    return [lines("3 4", "S.#.", "##.#", "...E"), lines("1 3", "S#E"), g(5, 6, 0.4), g(10, 12, 0.5), g(25, 30, 0.45)]


def alt41(s):
    d = s.split()
    r, c = int(d[0]), int(d[1])
    g = [list(x) for x in d[2:2 + r]]

    def bfs(g):
        dist = {(0, 0): 0}
        q = deque([(0, 0)])
        while q:
            x, y = q.popleft()
            if (x, y) == (r - 1, c - 1):
                return dist[(x, y)]
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                a, b = x + dx, y + dy
                if 0 <= a < r and 0 <= b < c and g[a][b] != "#" and (a, b) not in dist:
                    dist[(a, b)] = dist[(x, y)] + 1
                    q.append((a, b))
        return None
    best = bfs(g)
    for i in range(r):
        for j in range(c):
            if g[i][j] == "#":
                g[i][j] = "."
                v = bfs(g)
                g[i][j] = "#"
                if v is not None and (best is None or v < best):
                    best = v
    return str(-1 if best is None else best) + "\n"


P("最多拆一堵牆的最短路徑", 3,
  "迷宮為 r × c 的格子：S 為起點（固定在左上角 (1,1)），E 為終點（固定在右下角 (r,c)），. 為空地，# 為牆。"
  "每步可往上下左右移動到相鄰格子。你「最多可以拆掉一堵牆」，也就是整趟路程中最多有一次踏進牆格子（該格之後視為可通行，之後再次經過也算同一堵）。"
  "請求出由 S 到 E 的最少步數；若無法抵達，輸出 -1。",
  "第一行為兩個整數 r c。接下來 r 行，每行是長度為 c 的字串，只含 S E . # 四種字元。",
  "輸出一個整數，為最少步數或 -1。",
  "2 ≤ r × c；r, c ≤ 30。保證 S 與 E 恰各出現一次，且位置如題目所述。",
  r'''
import sys
from collections import deque
d = sys.stdin.read().split()
r, c = int(d[0]), int(d[1])
g = d[2:2 + r]
INF = -1
dist = [[[INF, INF] for _ in range(c)] for _ in range(r)]
dist[0][0][0] = 0
q = deque([(0, 0, 0)])
ans = -1
while q:
    x, y, k = q.popleft()
    if (x, y) == (r - 1, c - 1):
        ans = dist[x][y][k]
        break
    for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        a, b = x + dx, y + dy
        if 0 <= a < r and 0 <= b < c:
            nk = k + (1 if g[a][b] == '#' else 0)
            if nk <= 1 and dist[a][b][nk] == INF:
                dist[a][b][nk] = dist[x][y][k] + 1
                q.append((a, b, nk))
print(ans)
''', t41(), alt=alt41)


# 42
def t42():
    r = random.Random(142)

    def g(n, hi):
        return lines(n, *[jn(r.randint(1, hi) for _ in range(n)) for _ in range(n)])
    return [lines(3, "4 2 8", "2 3 7", "5 4 3"), lines(1, 17), g(4, 20), g(7, 50), g(9, 99)]


def alt42(s):
    d = list(map(int, s.split()))
    n = d[0]
    c = [d[1 + i * n:1 + (i + 1) * n] for i in range(n)]
    return str(min(sum(c[i][p[i]] for i in range(n)) for p in itertools.permutations(range(n)))) + "\n"


P("工作指派最小成本", 3,
  "有 n 位工人與 n 件工作，工人 i 做工作 j 的成本為 c[i][j]。每位工人恰好做一件工作、每件工作恰好由一位工人完成。"
  "請求出總成本最小的指派方式的總成本。（提示：以位元遮罩表示「已被指派的工作集合」做動態規劃。）",
  "第一行為整數 n。接下來 n 行，每行 n 個整數，為成本矩陣。",
  "輸出一個整數，為最小總成本。",
  "1 ≤ n ≤ 9；1 ≤ c[i][j] ≤ 99。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
c = [list(map(int, d[1 + i * n:1 + (i + 1) * n])) for i in range(n)]
INF = float('inf')
dp = [INF] * (1 << n)
dp[0] = 0
for mask in range(1 << n):
    if dp[mask] == INF:
        continue
    i = bin(mask).count('1')  # 下一位工人
    if i >= n:
        continue
    for j in range(n):
        if not mask >> j & 1:
            nm = mask | 1 << j
            v = dp[mask] + c[i][j]
            if v < dp[nm]:
                dp[nm] = v
print(dp[(1 << n) - 1])
''', t42(), alt=alt42)


# 43
def t43():
    r = random.Random(143)

    def g(n, p):
        arr = [-1] * (n + 1)
        arr[1] = r.randint(1, 99)
        for i in range(2, n + 1):
            if arr[i // 2] != -1 and r.random() < p:
                arr[i] = r.randint(1, 99)
        while arr[-1] == -1:
            arr.pop()
        return lines(len(arr) - 1, jn(arr[1:]))
    return [lines(7, "5 3 8 1 4 -1 9"), lines(1, 6), g(15, 0.8), g(31, 0.7), g(127, 0.8)]


def alt43(s):
    d = list(map(int, s.split()))
    n = d[0]
    a = [0] + d[1:1 + n]
    nodes = [i for i in range(1, n + 1) if a[i] != -1]

    def dist(u, v):
        du = 0
        pu = {}
        x = u
        while x >= 1:
            pu[x] = du
            du += 1
            x //= 2
        x, dv = v, 0
        while x not in pu:
            x //= 2
            dv += 1
        return dv + pu[x]
    diam = max(dist(u, v) for u in nodes for v in nodes)
    best = 0
    for u in nodes:
        if 2 * u <= n and a[2 * u] != -1 or 2 * u + 1 <= n and a[2 * u + 1] != -1:
            continue
        t, x = 0, u
        while x >= 1:
            t += a[x]
            x //= 2
        best = max(best, t)
    return "%d %d\n" % (diam, best)


P("陣列二元樹的直徑與最大路徑和", 3,
  "二元樹以陣列儲存（索引由 1 起算）：索引 i 的左子在 2i、右子在 2i+1；陣列中值為 -1 代表該位置沒有節點（節點值皆為正整數）。"
  "保證每個非根節點的父節點存在。請輸出：\n"
  "(1) 樹的直徑：任意兩個節點之間最短路徑所含「邊數」的最大值（只有一個節點時為 0）；\n"
  "(2) 最大根到葉路徑和：從根走到任一葉子（沒有子節點的節點）途中所有節點值的總和之最大值。",
  "第一行為整數 n（陣列長度）。第二行有 n 個整數，依序為索引 1 到 n 的內容（-1 代表空缺）。第 1 個與第 n 個一定不是 -1。",
  "輸出一行兩個整數：直徑與最大根到葉路徑和，以單一空格分隔。",
  "1 ≤ n ≤ 127。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
a = [0] + list(map(int, d[1:1 + n]))
def ok(i):
    return i <= n and a[i] != -1
best_d = 0
def go(i):
    """回傳 (以 i 為頂的最大深度(邊數), 最大根到葉和)"""
    global best_d
    if not ok(i):
        return -1, 0
    dl, sl = go(2 * i)
    dr, sr = go(2 * i + 1)
    best_d = max(best_d, dl + dr + 2)
    return max(dl, dr) + 1, a[i] + max(sl, sr)
dep, sm = go(1)
print(best_d, sm)
''', t43(), alt=alt43)


# 44
def t44():
    r = random.Random(144)

    def ivs(n, hi):
        x = []
        for _ in range(n):
            a = r.randint(0, hi - 1)
            x.append((a, min(hi, a + r.randint(1, hi // 4 + 1))))
        return x

    def g(na, nb, hi):
        A, B = ivs(na, hi), ivs(nb, hi)
        return lines("%d %d" % (na, nb), *["%d %d" % x for x in A], *["%d %d" % x for x in B])
    return [lines("2 1", "0 10", "12 15", "3 5"), lines("1 1", "2 6", "0 9"), g(3, 2, 30), g(10, 8, 100),
            g(40, 40, 500)]


def alt44(s):
    d = list(map(int, s.split()))
    na, nb = d[0], d[1]
    cell = [0] * 1005
    for i in range(na):
        for x in range(d[2 + 2 * i], d[3 + 2 * i]):
            cell[x] = 1
    base = 2 + 2 * na
    for i in range(nb):
        for x in range(d[base + 2 * i], d[base + 2 * i + 1]):
            cell[x] = 0
    out, x = [], 0
    while x < 1005:
        if cell[x]:
            y = x
            while cell[y]:
                y += 1
            out.append("%d %d" % (x, y))
            x = y
        else:
            x += 1
    return "\n".join(out) if out else "EMPTY"


P("區間差集", 3,
  "給定兩組半開區間：A 組 na 個、B 組 nb 個，區間 [l, r) 包含整數座標 l, l+1, …, r−1（不含 r）。"
  "令集合 SA 為 A 組所有區間覆蓋的座標之聯集，SB 為 B 組覆蓋的座標之聯集。請輸出 SA − SB（在 SA 但不在 SB 的座標），"
  "並以「最少數量的互不相接半開區間」表示：相鄰接的區間（例如 [1,3) 與 [3,5)）必須合併成 [1,5)。",
  "第一行為兩個整數 na nb。接下來 na 行為 A 組區間（每行 l r），再接 nb 行為 B 組區間（每行 l r）。",
  "依座標由小到大，每個結果區間輸出一行「l r」；若結果為空，輸出 EMPTY。",
  "1 ≤ na, nb ≤ 100；0 ≤ l < r ≤ 1000。",
  r'''
import sys
def union(iv):
    iv = sorted(iv)
    res = []
    for l, r in iv:
        if res and l <= res[-1][1]:
            res[-1][1] = max(res[-1][1], r)
        else:
            res.append([l, r])
    return res
d = list(map(int, sys.stdin.read().split()))
na, nb = d[0], d[1]
A = union([(d[2 + 2 * i], d[3 + 2 * i]) for i in range(na)])
base = 2 + 2 * na
B = union([(d[base + 2 * i], d[base + 2 * i + 1]) for i in range(nb)])
res = []
for l, r in A:
    cur = l
    for bl, br in B:
        if br <= cur or bl >= r:
            continue
        if bl > cur:
            res.append((cur, bl))
        cur = max(cur, br)
        if cur >= r:
            break
    if cur < r:
        res.append((cur, r))
if res:
    for l, r in res:
        print(l, r)
else:
    print('EMPTY')
''', t44(), alt=alt44)


# 45
def gen_mtx(r, a, b, q):
    M = [jn(r.randint(0, 20) for _ in range(b)) for _ in range(a)]
    cm = []
    for _ in range(q):
        if r.random() < 0.4:
            cm.append("SET %d %d %d" % (r.randint(1, a), r.randint(1, b), r.randint(0, 50)))
        else:
            i1, i2 = sorted((r.randint(1, a), r.randint(1, a)))
            j1, j2 = sorted((r.randint(1, b), r.randint(1, b)))
            cm.append("SUM %d %d %d %d" % (i1, j1, i2, j2))
    cm.append("SUM 1 1 %d %d" % (a, b))
    return lines("%d %d" % (a, b), *M, len(cm), *cm)


def alt45(s):
    L = s.split("\n")
    a, b = map(int, L[0].split())
    M = [list(map(int, L[1 + i].split())) for i in range(a)]
    q = int(L[1 + a])
    out = []
    for ln in L[2 + a:2 + a + q]:
        p = ln.split()
        if p[0] == "SET":
            M[int(p[1]) - 1][int(p[2]) - 1] = int(p[3])
        else:
            i1, j1, i2, j2 = map(int, p[1:])
            out.append(str(sum(M[i][j] for i in range(i1 - 1, i2) for j in range(j1 - 1, j2))))
    return "\n".join(out) + "\n"


def t45():
    r = random.Random(145)
    return [lines("2 3", "1 2 3", "4 5 6", 4, "SUM 1 1 2 3", "SET 2 2 10", "SUM 1 2 2 2", "SUM 2 1 2 1"),
            lines("1 1", "5", 2, "SET 1 1 0", "SUM 1 1 1 1"), gen_mtx(r, 4, 5, 12), gen_mtx(r, 10, 12, 60),
            gen_mtx(r, 40, 40, 1000)]


P("矩陣單點更新與區域和", 3,
  "給定 a × b 的非負整數矩陣（列、行皆由 1 起算）。接著處理 q 個指令：\n"
  "SET i j v：把第 i 列第 j 行的值改成 v（不輸出）。\n"
  "SUM i1 j1 i2 j2：輸出以 (i1, j1) 為左上角、(i2, j2) 為右下角的長方形區域（含邊界）內所有數值的總和（保證 i1 ≤ i2 且 j1 ≤ j2）。\n"
  "（提示：二維前綴和搭配二維 Fenwick 樹（BIT），或其他能快速更新與查詢的結構。）",
  "第一行為兩個整數 a b。接下來 a 行為矩陣內容（每行 b 個整數）。再來一行為整數 q，之後 q 行各一個指令。",
  "依序輸出每個 SUM 指令的結果，每個結果一行。",
  "1 ≤ a, b ≤ 40；1 ≤ q ≤ 1000；矩陣與 v 皆為 0 ~ 50 的整數；保證至少有一個 SUM 指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
a, b = map(int, L[0].split())
M = [[0] * (b + 1) for _ in range(a + 1)]
T = [[0] * (b + 1) for _ in range(a + 1)]
def add(i, j, v):
    x = i
    while x <= a:
        y = j
        while y <= b:
            T[x][y] += v
            y += y & -y
        x += x & -x
def pref(i, j):
    s = 0
    x = i
    while x > 0:
        y = j
        while y > 0:
            s += T[x][y]
            y -= y & -y
        x -= x & -x
    return s
for i in range(1, a + 1):
    row = list(map(int, L[i].split()))
    for j in range(1, b + 1):
        M[i][j] = row[j - 1]
        add(i, j, row[j - 1])
q = int(L[a + 1])
for t in range(a + 2, a + 2 + q):
    p = L[t].split()
    if p[0] == 'SET':
        i, j, v = int(p[1]), int(p[2]), int(p[3])
        add(i, j, v - M[i][j])
        M[i][j] = v
    else:
        i1, j1, i2, j2 = map(int, p[1:5])
        print(pref(i2, j2) - pref(i1 - 1, j2) - pref(i2, j1 - 1) + pref(i1 - 1, j1 - 1))
''', t45(), alt=alt45)


# 46
def gen_expr(r, depth):
    def g(d):
        if d == 0 or r.random() < 0.3:
            return str(r.randint(1, 9))
        t = r.random()
        if t < 0.3:
            return "(" + g(d - 1) + r.choice("+-*") + g(d - 1) + ")"
        return g(d - 1) + r.choice("+-*") + g(d - 1)
    return g(depth)


def t46():
    r = random.Random(146)

    def g(n, d):
        return lines(n, *[gen_expr(r, d) for _ in range(n)])
    return [lines(2, "1+2*3", "(1+2)*3"), lines(2, "8-3-2", "42"), g(4, 2), g(8, 3), g(20, 4)]


def alt46(s):
    L = s.split()
    out = []
    for e in L[1:1 + int(L[0])]:
        pos = 0

        def tokens():
            i = 0
            res = []
            while i < len(e):
                if e[i].isdigit():
                    j = i
                    while j < len(e) and e[j].isdigit():
                        j += 1
                    res.append(e[i:j])
                    i = j
                else:
                    res.append(e[i])
                    i += 1
            return res
        tk = tokens()
        pos = [0]

        def peek():
            return tk[pos[0]] if pos[0] < len(tk) else None

        def expr():
            res = term()
            while peek() in ("+", "-"):
                op = tk[pos[0]]
                pos[0] += 1
                res = res + term() + [op]
            return res

        def term():
            res = fac()
            while peek() == "*":
                pos[0] += 1
                res = res + fac() + ["*"]
            return res

        def fac():
            t = tk[pos[0]]
            pos[0] += 1
            if t == "(":
                res = expr()
                pos[0] += 1
                return res
            return [t]
        out.append(" ".join(expr()))
        out.append(str(eval(e)))
    return "\n".join(out) + "\n"


P("中序轉後序並求值", 3,
  "給定只含非負整數、運算子 + - *、以及括號 ( ) 的中序運算式（沒有空白）。運算規則：* 優先於 + 與 -；"
  "同優先順序由左至右結合（例如 8-3-2 等於 (8-3)-2）；括號內先算。"
  "請用堆疊把每個運算式轉成後置運算式（記號間以單一空格分隔），並輸出計算結果。"
  "（提示：Shunting-yard 演算法。）",
  "第一行為整數 n。接下來 n 行，每行一個中序運算式。",
  "每個運算式輸出兩行：第一行為後置運算式，第二行為其值。",
  "1 ≤ n ≤ 30；每個運算式長度不超過 200；數字為 1 ~ 99 的整數；保證所有中間結果的絕對值不超過 10^18。",
  r'''
import sys
d = sys.stdin.read().split()
n = int(d[0])
prec = {'+': 1, '-': 1, '*': 2}
for e in d[1:1 + n]:
    out, st = [], []
    i = 0
    while i < len(e):
        ch = e[i]
        if ch.isdigit():
            j = i
            while j < len(e) and e[j].isdigit():
                j += 1
            out.append(e[i:j])
            i = j
            continue
        if ch == '(':
            st.append(ch)
        elif ch == ')':
            while st[-1] != '(':
                out.append(st.pop())
            st.pop()
        else:
            while st and st[-1] != '(' and prec[st[-1]] >= prec[ch]:
                out.append(st.pop())
            st.append(ch)
        i += 1
    while st:
        out.append(st.pop())
    print(' '.join(out))
    v = []
    for t in out:
        if t in prec:
            b = v.pop()
            a = v.pop()
            v.append(a + b if t == '+' else a - b if t == '-' else a * b)
        else:
            v.append(int(t))
    print(v[0])
''', t46(), alt=alt46)


# 47
def gen_trie(r, m):
    ws = ["".join(r.choice("abc") for _ in range(r.randint(1, 4))) for _ in range(12)]
    return cmdgen(r, m, [(4, lambda: "INSERT " + r.choice(ws)), (2, lambda: "ERASE " + r.choice(ws)),
                         (4, lambda: "PREFIX " + "".join(r.choice("abc") for _ in range(r.randint(1, 3))))],
                  ["PREFIX a"])


def alt47(s):
    L = s.split("\n")
    words, out = [], []
    for ln in L[1:int(L[0]) + 1]:
        c, w = ln.split()
        if c == "INSERT":
            words.append(w)
        elif c == "ERASE":
            if w in words:
                words.remove(w)
                out.append("OK")
            else:
                out.append("NONE")
        else:
            out.append(str(sum(1 for x in words if x.startswith(w))))
    return "\n".join(out) + "\n"


def t47():
    r = random.Random(147)
    return [lines(7, "INSERT apple", "INSERT app", "INSERT app", "PREFIX ap", "ERASE app", "PREFIX app", "ERASE zoo"),
            lines(3, "PREFIX a", "ERASE a", "INSERT a"), gen_trie(r, 12), gen_trie(r, 60), gen_trie(r, 300)]


P("字典樹前綴統計", 3,
  "請實作字典樹（Trie）資料結構，儲存的是一個「多重集合」：同一個單字可以被加入多次，各算一個。指令：\n"
  "INSERT w：加入單字 w（不輸出）。\n"
  "ERASE w：若 w 目前至少出現一次，移除其中一個並輸出 OK；否則輸出 NONE。\n"
  "PREFIX p：輸出目前儲存的單字中（含重複次數）以 p 為前綴的個數；單字本身等於 p 也算以 p 為前綴。",
  "第一行為整數 m，代表指令數。接下來 m 行各一個指令。單字與前綴只含小寫英文字母，長度 1 ~ 10。",
  "依序輸出 ERASE 與 PREFIX 指令的結果，每個結果一行。",
  "1 ≤ m ≤ 500；保證至少有一個會輸出的指令。",
  r'''
import sys
L = sys.stdin.read().split('\n')
m = int(L[0])
nxt = [{}]   # 每個節點：字元 -> 子節點索引
cnt = [0]    # 通過該節點的單字數（含重複）
end = [0]    # 恰在該節點結束的單字數
def walk(w):
    u = 0
    for ch in w:
        if ch not in nxt[u]:
            return -1
        u = nxt[u][ch]
    return u
for i in range(1, m + 1):
    c, w = L[i].split()
    if c == 'INSERT':
        u = 0
        cnt[0] += 1
        for ch in w:
            if ch not in nxt[u]:
                nxt.append({})
                cnt.append(0)
                end.append(0)
                nxt[u][ch] = len(nxt) - 1
            u = nxt[u][ch]
            cnt[u] += 1
        end[u] += 1
    elif c == 'ERASE':
        u = walk(w)
        if u < 0 or end[u] == 0:
            print('NONE')
        else:
            end[u] -= 1
            u = 0
            cnt[0] -= 1
            for ch in w:
                u = nxt[u][ch]
                cnt[u] -= 1
            print('OK')
    else:
        u = walk(w)
        print(0 if u < 0 else cnt[u])
''', t47(), alt=alt47)


# 48
def t48():
    r = random.Random(148)

    def g(n, S, lo, hi):
        return lines("%d %d" % (n, S), jn(r.randint(lo, hi) for _ in range(n)))
    return [lines("5 7", "2 -1 2 3 4"), lines("2 100", "1 2"), g(10, 8, -5, 9), g(100, 30, -10, 10), g(1000, 200, -20, 25)]


def alt48(s):
    d = list(map(int, s.split()))
    n, S = d[0], d[1]
    a = d[2:2 + n]
    best = -1
    for i in range(n):
        t = 0
        for j in range(i, n):
            t += a[j]
            if t >= S:
                if best < 0 or j - i + 1 < best:
                    best = j - i + 1
                break
    return str(best) + "\n"


P("和至少為 S 的最短子陣列", 3,
  "給定整數序列（可含負數）與目標值 S，請找出「連續子陣列」中總和 ≥ S 的最短長度；若不存在，輸出 -1。"
  "（提示：因為有負數，不能用一般的雙指標；請對前綴和使用雙端佇列維護遞增的候選索引。）",
  "第一行為兩個整數 n S。第二行有 n 個整數。",
  "輸出一個整數，為最短長度或 -1。",
  "1 ≤ n ≤ 1000；1 ≤ S ≤ 10^6；元素介於 −20 ~ 25。",
  r'''
import sys
from collections import deque
d = sys.stdin.read().split()
n, S = int(d[0]), int(d[1])
a = list(map(int, d[2:2 + n]))
pre = [0]
for x in a:
    pre.append(pre[-1] + x)
dq = deque()
best = n + 1
for i in range(n + 1):
    while dq and pre[i] - pre[dq[0]] >= S:
        best = min(best, i - dq.popleft())
    while dq and pre[dq[-1]] >= pre[i]:
        dq.pop()
    dq.append(i)
print(best if best <= n else -1)
''', t48(), alt=alt48)


# 49
def t49():
    r = random.Random(149)

    def dag(n, m, cyc=False):
        perm = list(range(1, n + 1))
        r.shuffle(perm)
        es = set()
        for _ in range(m):
            i, j = sorted(r.sample(range(n), 2))
            es.add((perm[i], perm[j]))
        es = sorted(es)
        if cyc and es:
            u, v = es[0]
            es.append((v, u))
        return lines("%d %d" % (n, len(es)), *["%d %d" % e for e in es])
    return [lines("4 3", "3 1", "1 2", "3 4"), lines("3 3", "1 2", "2 3", "3 1"), dag(6, 7), dag(15, 25),
            dag(30, 60, True), dag(60, 150)]


def alt49(s):
    d = list(map(int, s.split()))
    n, m = d[0], d[1]
    pre = {i: [] for i in range(1, n + 1)}
    for i in range(m):
        pre[d[3 + 2 * i]].append(d[2 + 2 * i])
    done, order = set(), []
    while len(done) < n:
        for v in range(1, n + 1):
            if v not in done and all(u in done for u in pre[v]):
                done.add(v)
                order.append(v)
                break
        else:
            return "CYCLE\n"
    return jn(order) + "\n"


P("最小字典序拓撲排序", 3,
  "有 n 項工作（編號 1 ~ n）與 m 條先後關係「u v」，代表工作 u 必須在工作 v 之前完成。"
  "請輸出一個合法的完成順序；若有多種，輸出「字典序最小」的那一種（比較順序時，從第一個位置起，第一個不同的位置上編號較小者為優）。"
  "若先後關係形成循環，無法完成所有工作，輸出 CYCLE。（提示：每次從入度為 0 的節點中以最小堆積取出編號最小者。）",
  "第一行為兩個整數 n m。接下來 m 行，每行兩個整數 u v。不會有完全重複的邊，但可能有自我環（u = v，此時視為循環）。",
  "輸出一行 n 個整數（以單一空格分隔），或輸出 CYCLE。",
  "1 ≤ n ≤ 100；0 ≤ m ≤ 300。",
  r'''
import sys
import heapq
d = list(map(int, sys.stdin.read().split()))
n, m = d[0], d[1]
adj = [[] for _ in range(n + 1)]
deg = [0] * (n + 1)
for i in range(m):
    u, v = d[2 + 2 * i], d[3 + 2 * i]
    adj[u].append(v)
    deg[v] += 1
h = [v for v in range(1, n + 1) if deg[v] == 0]
heapq.heapify(h)
res = []
while h:
    u = heapq.heappop(h)
    res.append(u)
    for v in adj[u]:
        deg[v] -= 1
        if deg[v] == 0:
            heapq.heappush(h, v)
print(' '.join(map(str, res)) if len(res) == n else 'CYCLE')
''', t49(), alt=alt49)


# 50
def t50():
    r = random.Random(150)

    def g(k, n, gap, mx):
        t = 0
        tasks = []
        for _ in range(n):
            t += r.randint(0, gap)
            tasks.append("%d %d" % (t, r.randint(1, mx)))
        return lines("%d %d" % (k, n), *tasks)
    return [lines("2 5", "0 5", "1 3", "2 4", "3 1", "10 2"), lines("1 2", "0 3", "0 3"), g(3, 8, 3, 6),
            g(4, 40, 4, 12), g(5, 500, 3, 20)]


def alt50(s):
    d = list(map(int, s.split()))
    k, n = d[0], d[1]
    free = [0] * k
    out, mk = [], 0
    for i in range(n):
        a, dur = d[2 + 2 * i], d[3 + 2 * i]
        j = min(range(k), key=lambda x: (free[x], x))
        st = max(a, free[j])
        free[j] = st + dur
        mk = max(mk, free[j])
        out.append("%d %d %d" % (j + 1, st, free[j]))
    out.append(str(mk))
    return "\n".join(out) + "\n"


P("多機器任務排程模擬", 3,
  "工廠有 k 台機器（編號 1 ~ k，一開始都空閒，空閒時間為 0）。共有 n 個任務依「到達時間」非遞減的順序輸入，必須依輸入順序逐一處理。"
  "處理一個任務時：選擇「目前最早可用（完成上一件工作的時間最小）」的機器，若有多台並列，選編號最小者；"
  "任務開始時間 = max(到達時間, 該機器的可用時間)；完成時間 = 開始時間 + 工時；該機器的可用時間更新為完成時間。"
  "（提示：用以 (可用時間, 編號) 為鍵的最小堆積。）",
  "第一行為兩個整數 k n。接下來 n 行，每行兩個整數：到達時間與工時。",
  "對每個任務依輸入順序輸出一行「機器編號 開始時間 完成時間」；最後再輸出一行全部任務的最晚完成時間。",
  "1 ≤ k ≤ 10；1 ≤ n ≤ 1000；到達時間 0 ~ 10^5；工時 1 ~ 100。",
  r'''
import sys
import heapq
d = list(map(int, sys.stdin.read().split()))
k, n = d[0], d[1]
h = [(0, i) for i in range(1, k + 1)]
heapq.heapify(h)
mk = 0
for i in range(n):
    a, dur = d[2 + 2 * i], d[3 + 2 * i]
    free, j = heapq.heappop(h)
    st = max(a, free)
    fin = st + dur
    heapq.heappush(h, (fin, j))
    mk = max(mk, fin)
    print(j, st, fin)
print(mk)
''', t50(), alt=alt50)


# ================================================================ 產生與驗證
def norm(text):
    ls = [" ".join(x.split()) for x in text.replace("\r\n", "\n").split("\n")]
    while ls and ls[-1] == "":
        ls.pop()
    return "\n".join(ls)


def run_code(path, inp):
    env = dict(os.environ, PYTHONUTF8="1")
    t0 = time.time()
    p = subprocess.run([sys.executable, path], input=inp.encode("utf-8"), capture_output=True, env=env, timeout=10)
    dt = time.time() - t0
    return p.returncode, p.stdout.decode("utf-8"), p.stderr.decode("utf-8"), dt


def build_description(pb, ex_in, ex_out):
    return ("【題目描述】\n%s\n\n【輸入格式】\n%s\n\n【輸出格式】\n%s\n\n【限制】\n%s\n\n"
            "【範例輸入】\n%s\n\n【範例輸出】\n%s") % (
        pb["intro"], pb["inp"], pb["out"], pb["limits"], ex_in.strip("\n"), ex_out.strip("\n"))


def txt_text(code, pb, rows):
    o = ["EZCS 原創 資料結構 %s  %s" % (code, pb["title"]), "", "難度：%s" % DIFF_NAME[pb["diff"]], "",
         "== 題目 ==", pb["desc"], "", "== 參考解法 (Python) ==", pb["sol"].rstrip("\n"), ""]
    for i, (ti, to) in enumerate(rows, 1):
        o += ["== 範例 %d 輸入 ==" % i, ti.strip("\n"), "== 範例 %d 輸出 ==" % i, to.strip("\n"), ""]
    return "\n".join(o).rstrip("\n") + "\n"


def main():
    assert len(PROBLEMS) == 50, len(PROBLEMS)
    dc = Counter(p["diff"] for p in PROBLEMS)
    assert dict(dc) == {1: 15, 2: 20, 3: 15}, dc
    os.makedirs(OUT_DIR, exist_ok=True)
    for f in os.listdir(OUT_DIR):
        if f.startswith("EZDS") and f.endswith(".txt"):
            os.remove(os.path.join(OUT_DIR, f))
    tmp = tempfile.mkdtemp(prefix="ezds_")
    rows_csv, readme_rows = [], []
    maxt = 0.0
    for idx, pb in enumerate(PROBLEMS, 1):
        code = "EZDS%03d" % idx
        path = os.path.join(tmp, code + ".py")
        with open(path, "w", encoding="utf-8", newline="\n") as fh:
            fh.write(pb["sol"])
        assert 4 <= len(pb["tests"]) <= 6, (code, len(pb["tests"]))
        assert len(set(pb["tests"])) == len(pb["tests"]), code + " 測資重複"
        res = []
        for ti, inp in enumerate(pb["tests"]):
            rc, out, err, dt = run_code(path, inp)
            assert rc == 0, "%s 測資%d 執行失敗: %s" % (code, ti, err[-300:])
            assert dt < 2.0, "%s 測資%d 過慢 %.2fs" % (code, ti, dt)
            maxt = max(maxt, dt)
            out = out.replace("\r\n", "\n").rstrip("\n")
            assert out.strip(), "%s 測資%d 輸出為空" % (code, ti)
            assert all(x.strip() for x in out.split("\n")), "%s 測資%d 輸出含空行" % (code, ti)
            if idx in ALT:  # 第二套獨立實作交叉驗證
                a = norm(ALT[idx](inp))
                assert a == norm(out), "%s 測資%d 與第二實作不一致\n%s\n---\n%s" % (code, ti, a[:300], out[:300])
            res.append((inp.rstrip("\n"), out))
        pb["desc"] = build_description(pb, res[0][0], res[0][1])
        for ti, (inp, out) in enumerate(res):
            is_ex = ti == 0 or (ti == 1 and pb["diff"] == 1)
            rows_csv.append([code, EXAM_TYPE, pb["title"], pb["desc"], pb["diff"], "Active", "Python", pb["sol"],
                             ti, "True" if is_ex else "False", inp, out])
        with open(os.path.join(OUT_DIR, code + ".txt"), "w", encoding="utf-8", newline="\n") as fh:
            fh.write(txt_text(code, pb, res))
        readme_rows.append((code, pb["title"], pb["diff"], len(res)))
    with open(CSV_PATH, "w", encoding="utf-8", newline="") as fh:
        w = csv.writer(fh, quoting=csv.QUOTE_MINIMAL, lineterminator="\n")
        w.writerow(HEADER)
        w.writerows(rows_csv)
    write_readme(readme_rows, dc)
    verify(len(rows_csv))
    print("alt 交叉驗證題數:", len(ALT), " 最長單次執行: %.2fs" % maxt)


def write_readme(rows, dc):
    o = ["# EZCS 原創題庫：資料結構", "",
         "本資料夾收錄 **50 題 EZCS 原創資料結構練習題**（堆疊、佇列、雙端佇列、鏈結串列式操作、雜湊表／集合、堆積／優先佇列、"
         "陣列表示的樹、區間、矩陣／二維格子、位元運算），適合準備程式設計相關證照的學習者。"
         "輸入輸出皆採標準輸入／標準輸出，許多題目為「讀入指令清單、輸出各指令結果」的指令模擬型。", "",
         "## 難度分布", "",
         "| 難度 | 題數 |", "|---|---|",
         "| 1（簡單） | %d |" % dc[1], "| 2（中等） | %d |" % dc[2], "| 3（困難） | %d |" % dc[3],
         "| 合計 | %d |" % sum(dc.values()), "",
         "題目代碼為 EZDS001 ~ EZDS050，ExamType 為「EZCS 原創」，每題 4 ~ 6 筆測資（前 1 ~ 2 筆為範例）。", "",
         "## 題目目錄", "", "| 代碼 | 題目 | 難度 | 測資數 |", "|---|---|---|---|"]
    for c, t, d, n in rows:
        o.append("| %s | %s | %d | %d |" % (c, t, d, n))
    o += ["", "## 匯入方式", "",
          "開啟程式的「匯入」頁面 →「表單匯入」→ 選擇本資料夾的 `EZCS-Original-DataStructures-problems.csv` → 預覽 / 驗證 → 匯入。", "",
          "## 檔案說明", "",
          "- `EZCS-Original-DataStructures-problems.csv`：匯入用 CSV（每筆測資一列，題目欄位重複）。",
          "- `EZDSxxx.txt`：每題一個文字檔，含題目、Python 參考解法與全部測資。",
          "- 重新產生：於專案根目錄執行 `PYTHONUTF8=1 python scripts/generate_original_datastructures_csv.py`"
          "（會實際執行每題參考解法產生預期輸出，並自動重新驗證）。", "",
          "## 判題規則", "",
          "輸出以「忽略空白差異」比對：每行去除頭尾空白、行內連續空白視為單一空白、忽略結尾空行。", "",
          "## 版權與授權", "",
          "本題庫所有題目（題敘、範例、測資與參考解法）皆為 **EZCS 專案原創作品**，非改編或轉載自任何既有考試或題庫。"
          "授權條款：MIT-NC，可自由使用、修改與分享，但不得作商業用途，詳見 [LICENSE-QUESTION-BANKS.md](../LICENSE-QUESTION-BANKS.md)。", ""]
    with open(os.path.join(OUT_DIR, "README.md"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write("\n".join(o))


def verify(expected_rows):
    """重新讀取 CSV，逐列重跑 SolutionCode 並以空白正規化規則比對。"""
    with open(CSV_PATH, encoding="utf-8", newline="") as fh:
        rd = csv.reader(fh)
        head = next(rd)
        assert head == HEADER, head
        rows = list(rd)
    assert len(rows) == expected_rows
    tmp = tempfile.mkdtemp(prefix="ezds_v_")
    fails = 0
    codes = []
    for n, row in enumerate(rows):
        rec = dict(zip(HEADER, row))
        for k in HEADER:
            if not rec[k].strip():
                print("空欄位:", rec["ProblemCode"], k)
                fails += 1
        assert rec["Status"] == "Active" and rec["SolutionLanguage"] == "Python" and rec["ExamType"] == EXAM_TYPE
        assert rec["Difficulty"] in ("1", "2", "3")
        p = os.path.join(tmp, "s%d.py" % n)
        with open(p, "w", encoding="utf-8", newline="\n") as fh:
            fh.write(rec["SolutionCode"])
        rc, out, err, dt = run_code(p, rec["TestInput"])
        if rc != 0 or dt >= 2.0 or norm(out) != norm(rec["ExpectedOutput"]):
            print("失敗:", rec["ProblemCode"], rec["OrderIndex"], rc, "%.2fs" % dt)
            fails += 1
        if rec["ProblemCode"] not in codes:
            codes.append(rec["ProblemCode"])
    per = Counter(r[0] for r in rows)
    assert len(codes) == 50 and all(4 <= v <= 6 for v in per.values())
    exs = Counter(r[0] for r in rows if r[9] == "True")
    assert all(1 <= exs[c] <= 2 for c in codes)
    dcount = Counter(rec[4] for rec in (r for r in rows if r[8] == "0"))
    print("驗證：%d 列、%d 題、難度分布 %s、失敗 %d" % (len(rows), len(codes), dict(sorted(dcount.items())), fails))
    if fails:
        sys.exit(1)


if __name__ == "__main__":
    main()
