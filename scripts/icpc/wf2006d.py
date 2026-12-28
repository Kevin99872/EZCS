EN = "Bipartite Numbers"
TITLE = "兩段數字的倍數"
DIFF = 2
STORY = """如果一個正整數是由 m 個數字 s 後面接著 n 個數字 t 組成 (m ≥ 1、n ≥ 1、s ≠ t、s 不是 0)，就稱它為「兩段數」。
例如 7770 和 25 是兩段數，但 777、2502 都不是。
給定正整數 k，請找出嚴格大於 k 而且是 k 的倍數的最小兩段數。題目保證的範圍內一定找得到。"""
INP = "一行一個整數 k。"
OUT = "輸出一行四個整數 m s n t，依序為前段的長度、前段的數字、後段的長度、後段的數字。"
LIM = "1 ≤ k ≤ 99999。答案的總位數可能多達數千位。"
SOL = """
k = int(input())
# 兩段數 = (s*10^L - (s-t)*10^n - t) / 9，其中 L 是總長度
mod = 9 * k
where = {d: {} for d in range(-9, 10) if d}      # where[d][d*10^n 的餘數] = 所有的 n
size, power = 1, 10 % mod                        # power = 10^size
answer = None
while answer is None:
    for d in where:
        where[d].setdefault(d * power % mod, []).append(size)
    size += 1
    power = power * 10 % mod
    for s in range(1, 10):
        for t in range(10):
            if s == t:
                continue
            for n in where[s - t].get((s * power - t) % mod, []):
                value = str(s) * (size - n) + str(t) * n
                if (size, value) > (len(str(k)), str(k)) and (answer is None or value < answer[0]):
                    answer = (value, size - n, s, n, t)
print(*answer[1:])
"""
FIXED = ["36\n", "1\n", "98\n", "99999\n", "65536\n"]


def gen(r, big):
    if big:                                    # 20 的倍數常常需要很長的兩段數
        return f"{r.choice([r.randint(90000, 99999), r.randint(4500, 4999) * 20])}\n"
    return f"{r.randint(1, 260)}\n"


N_BIG = 3


def brute(s):
    from itertools import groupby
    k = int(s)
    v = k
    while v < 3 * 10 ** 6:                     # 逐一檢查倍數
        v += k
        g = [(len(list(b)), a) for a, b in groupby(str(v))]
        if len(g) == 2:
            return f"{g[0][0]} {g[0][1]} {g[1][0]} {g[1][1]}"
    size = 7
    while True:                                # 倍數太多時，改為由小到大列出兩段數
        for w in sorted(int(str(a) * m + str(b) * (size - m)) for a in range(1, 10) for b in range(10)
                        if a != b for m in range(1, size)):
            if w > v and w % k == 0:
                w = str(w)
                m = w.count(w[0])
                return f"{m} {w[0]} {size - m} {w[-1]}"
        size += 1
