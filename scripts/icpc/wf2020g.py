EN = "Opportunity Cost"
TITLE = "最小遺憾值的選擇"
DIFF = 1
STORY = """有 n 個方案，第 i 個方案有三項分數 x_i、y_i、z_i，分數越高越好。
如果選了方案 p，拿它和方案 i 比較時，每一項「方案 i 比 p 多出來的分數」加起來就是差距；某一項沒有比 p 高時，那一項算 0。
方案 p 的遺憾值，是它和所有方案比較後最大的差距。
請找出遺憾值最小的方案。"""
INP = """第一行一個整數 n。
接下來 n 行，第 i 行三個整數 x_i y_i z_i。"""
OUT = "輸出一行兩個整數：最小的遺憾值，以及達到該值的方案編號 (從 1 開始)。有多個方案同時最小時，輸出編號最小的。"
LIM = "2 ≤ n ≤ 1000；1 ≤ x_i, y_i, z_i ≤ 100000。"
SOL = """
n = int(input())
p = [tuple(map(int, input().split())) for _ in range(n)]
# 只取正的差值再相加，等於對「要計算哪幾項」的 7 種組合取最大值
masks = [(a, b, c) for a in (0, 1) for b in (0, 1) for c in (0, 1) if a + b + c]
top = [max(a * x + b * y + c * z for x, y, z in p) for a, b, c in masks]
best = None
for i, (x, y, z) in enumerate(p):
    cost = max(t - a * x - b * y - c * z for t, (a, b, c) in zip(top, masks))
    if best is None or cost < best[0]:
        best = (cost, i + 1)
print(*best)
"""
FIXED = [
    "3\n9 1 4\n6 6 3\n2 8 7\n",
    "2\n5 5 5\n5 5 5\n",
    "3\n1 1 1\n100000 100000 100000\n100000 1 100000\n",
]


def gen(r, big):
    n = 1000 if big else r.randint(2, 7)
    m = 100000 if big else r.choice([3, 10, 50])
    rows = []
    for _ in range(n):
        if big:                     # 總和固定，讓各方案互有優劣
            a, b = sorted(r.sample(range(1, m), 2))
            rows.append((a, b - a, m - b))
        else:
            rows.append(tuple(r.randint(1, m) for _ in range(3)))
    return "\n".join([str(n)] + [f"{a} {b} {c}" for a, b, c in rows]) + "\n"


def brute(s):
    v = list(map(int, s.split()))
    p = [v[i:i + 3] for i in range(1, len(v), 3)]
    cost = [max(sum(max(a - b, 0) for a, b in zip(q, me)) for q in p) for me in p]
    return f"{min(cost)} {cost.index(min(cost)) + 1}"
