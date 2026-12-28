EN = "Package Pricing"
TITLE = "用套裝湊齊燈泡"
DIFF = 2
STORY = """燈泡有 a、b、c、d 四種尺寸，只以套裝販售。共有 n 種套裝，每種套裝有固定的價格與各尺寸的數量，每種都可以買任意多份，也可以不買。
顧客需要四種尺寸各若干個。買到的數量可以比需要的多，但每種尺寸都不能少。請算出最少要花多少錢。"""
INP = """第一行一個整數 n。
接下來 n 行，每行五個整數 p a b c d：套裝價格，以及裡面四種尺寸的數量。
最後一行四個整數，依序是顧客需要的 a、b、c、d 數量。"""
OUT = "輸出一個整數，最少的總價。"
LIM = """1 ≤ n ≤ 50；1 ≤ p ≤ 100000；套裝內每種尺寸 0 到 20 個，而且至少有一個燈泡。
顧客每種尺寸需要 0 到 6 個，總數至少 1 個。保證一定湊得齊。"""
SOL = """
from itertools import product

n = int(input())
packs = [tuple(map(int, input().split())) for _ in range(n)]
need = tuple(map(int, input().split()))
# best[狀態] = 還缺這些數量時的最少花費；由缺得少的算到缺得多的
best = {(0, 0, 0, 0): 0}
for s in product(*(range(x + 1) for x in need)):
    if s in best:
        continue
    a, b, c, d = s
    low = float("inf")
    for p, x, y, z, w in packs:
        t = (a - x if a > x else 0, b - y if b > y else 0, c - z if c > z else 0, d - w if d > w else 0)
        if t != s and best[t] + p < low:
            low = best[t] + p
    best[s] = low
print(best[need])
"""
FIXED = [
    "4\n30 1 0 0 0\n45 1 2 0 0\n50 0 0 3 1\n70 0 1 1 1\n2 3 1 0\n",
    "2\n100 1 1 1 1\n1 0 0 0 1\n0 0 0 5\n",
    "3\n9 0 0 2 0\n5 0 0 1 0\n8 20 0 0 0\n1 0 3 0\n",
]
N_BIG = 3


def gen(r, big):
    n, top = (50, 6) if big else (r.randint(1, 5), 2)
    while True:
        packs = []
        for _ in range(n):
            q = [r.randint(1, 4 if big else 2) if r.random() < 0.45 else 0 for _ in range(4)]
            if not any(q):
                q[r.randrange(4)] = 1
            packs.append([max(1, sum(q) * r.randint(80, 120) + r.randint(-30, 30)) if big else r.randint(1, 20)] + q)
        need = [r.randint(5, 6) if big else r.randint(0, top) for _ in range(4)]
        if any(need) and all(not need[i] or any(p[i + 1] for p in packs) for i in range(4)):
            break
    return "\n".join([str(n)] + [" ".join(map(str, p)) for p in packs + [need]]) + "\n"


def brute(s):
    # 枚舉每種套裝買幾份；買超過最大需求量的份數沒有意義
    from itertools import product
    rows = [list(map(int, x.split())) for x in s.strip().split("\n")]
    packs, need = rows[1:-1], rows[-1]
    return str(min(sum(k * p[0] for k, p in zip(num, packs))
                   for num in product(range(max(need) + 1), repeat=len(packs))
                   if all(sum(k * p[i + 1] for k, p in zip(num, packs)) >= need[i] for i in range(4))))
