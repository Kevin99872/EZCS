EN = "Fair Division"
TITLE = "無限輪流分配的比例"
DIFF = 2
STORY = """n 個人圍成一圈，要分配總值 m 的財物。先選定一個比例 f = p/q，其中 0 < f < 1。
從第 1 個人開始依序輪流，每個人都拿走「目前剩下的財物」的 f 倍，其餘傳給下一個人；第 n 個人之後又輪到第 1 個人，這樣無限進行下去。

過程中每次拿走的量可以是分數，但是無限進行後，每個人累計拿到的總量都必須是整數。
請找出符合條件的 p、q：先讓 q 最小，q 相同時再讓 p 最小。"""
INP = "一行兩個整數 n m。"
OUT = "輸出兩個正整數 p q，以空白分隔。如果沒有符合條件的比例，輸出 impossible。"
LIM = "6 ≤ n ≤ 1000000；1 ≤ m ≤ 10^15。"
SOL = """
def solve(n, m):
    # 令 a = q - p，條件等同 (q^n - a^n) / (q - a) 整除 m
    if n > 60:                      # q 至少是 2，此時上式一定超過 m
        return "impossible"
    q = 2
    while q ** (n - 1) < m:
        top = q ** n
        found = 0
        for a in range(1, q):
            s = (top - a ** n) // (q - a)
            if s > m:
                break
            if m % s == 0:
                found = a           # a 越大，p 越小
        if found:
            return f"{q - found} {q}"
        q += 1
    return "impossible"


n, m = map(int, input().split())
print(solve(n, m))
"""
FIXED = [
    "6 1330\n",
    "7 127\n",
    "6 62\n",
    "1000000 1000000000000000\n",
]
N_BIG = 3


def gen(r, big):
    if big:
        q = r.randint(300, 700)
        a = r.randint(1, q // 2)
        s = (q ** 6 - a ** 6) // (q - a)
        return f"6 {r.choice([s, s, r.randint(9 * 10 ** 14, 10 ** 15)])}\n"
    n = r.choice([6, 6, 6, 7, 8])
    q = r.randint(2, 6 if n == 6 else 4)
    a = r.randint(1, q - 1)
    s = (q ** n - a ** n) // (q - a)
    return f"{n} {s * r.randint(1, 3) + (r.random() < 0.2)}\n"


def brute(s):
    # 用分數算出每個人的等比級數總和，逐一檢查是不是整數
    from fractions import Fraction
    n, m = map(int, s.split())
    q = 2
    while q ** (n - 1) <= m:        # 第 1 個人和第 n 個人的差距使更大的 q 不可能成立
        for p in range(1, q):
            f = Fraction(p, q)
            share = m * f / (1 - (1 - f) ** n)
            ok = True
            for _ in range(n):
                if share.denominator != 1:
                    ok = False
                    break
                share *= 1 - f
            if ok:
                return f"{p} {q}"
        q += 1
    return "impossible"
