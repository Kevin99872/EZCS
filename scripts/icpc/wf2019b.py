EN = "Beautiful Bridges"
TITLE = "半圓拱橋的最低造價"
DIFF = 3
STORY = """要在一段地形上方蓋一座水平的橋，橋面高度固定為 h。地形由 n 個關鍵點由左到右用直線段連成，第 i 點的位置是 x_i、地面高度是 y_i。

橋柱只能立在關鍵點上，從地面一路頂到橋面，所以立在第 i 點的橋柱高度是 h − y_i。第一點和最後一點一定要立柱，其他點可立可不立。
相鄰兩根橋柱之間有一個半圓形的拱：如果兩柱的水平距離是 d，拱就是直徑為 d 的上半圓，最高點剛好碰到橋面，
左右兩端落在兩根橋柱上、高度為 h − d/2 的位置。拱可以碰到地面，但任何一處都不能低於地面 (包含兩端)。

總造價 = α × (所有橋柱高度的總和) + β × (每個拱的 d 的平方的總和)。請求出最低的總造價。"""
INP = """第一行四個整數 n、h、α、β。
接下來 n 行，每行兩個整數 x_i y_i，依 x_i 由小到大排列，而且 x_i 都不相同。"""
OUT = "輸出最低總造價 (整數)。如果無論怎麼立柱都不合規定，輸出 impossible。"
LIM = "2 ≤ n ≤ 1000；1 ≤ h ≤ 100000；1 ≤ α, β ≤ 10000；0 ≤ x_i ≤ 100000；0 ≤ y_i < h。"
SOL = """
from math import isqrt

n, h, alpha, beta = map(int, input().split())
pts = [tuple(map(int, input().split())) for _ in range(n)]
INF = float("inf")
best = [INF] * n
best[0] = alpha * (h - pts[0][1])
for i in range(n - 1):
    if best[i] == INF:
        continue
    xi, yi = pts[i]
    # 左柱固定時，每個地面點會限制直徑 d 的範圍：low <= d <= high
    low, high = 0, 2 * (h - yi)
    base = best[i]
    for j in range(i + 1, n):
        x, y = pts[j]
        d = x - xi
        if d > high:
            break
        t = h - y
        if low <= d <= 2 * t:
            c = base + alpha * t + beta * d * d
            if c < best[j]:
                best[j] = c
        # 第 j 點改當作拱下方的地面：點在圓內的條件是 |2(d_j + t) - d| <= sqrt(8 * d_j * t)
        root = isqrt(8 * d * t)
        mid = 2 * (d + t)
        if mid + root < high:
            high = mid + root
        if d > 2 * t and mid - root > low:
            low = mid - root
print(best[-1] if best[-1] < INF else "impossible")
"""
FIXED = [
    "4 30 3 1\n0 5\n12 10\n20 24\n40 0\n",
    "3 5 2 7\n0 0\n10 4\n12 0\n",
    "2 7 10 3\n4 0\n18 0\n",
]


def gen(r, big):
    if big:
        n, h = 1000, 40000
        xs = sorted(r.sample(range(100001), n))
        ys = [r.randint(0, 25000) if r.random() < 0.9 else r.randint(25000, 38000) for _ in xs]
        ys[0] = ys[-1] = 0
        a, b = r.randint(5000, 10000), 1
    else:
        n, h = r.randint(2, 7), r.randint(1, 20)
        xs = sorted(r.sample(range(r.choice([8, 15, 30])), n))
        top = r.choice([h - 1, h // 2, h // 4])
        ys = [r.randint(0, top) for _ in xs]
        a, b = r.randint(1, 30), r.randint(1, 4)
    return "\n".join([f"{n} {h} {a} {b}"] + [f"{x} {y}" for x, y in zip(xs, ys)]) + "\n"


def brute(s):
    # 列舉所有立柱方式，逐點用整數檢查拱的高度 (全部放大兩倍避免小數)
    v = list(map(int, s.split()))
    n, h, a, b = v[:4]
    p = [(v[4 + 2 * i], v[5 + 2 * i]) for i in range(n)]

    def ok(i, j):
        d = p[j][0] - p[i][0]
        for x, y in p[i:j + 1]:
            over = 2 * (y - h) + d
            if over > 0 and over ** 2 > d * d - (2 * x - p[i][0] - p[j][0]) ** 2:
                return False
        return True

    good = {(i, j) for i in range(n) for j in range(i + 1, n) if ok(i, j)}
    res = None
    for mask in range(1 << (n - 2)):
        use = [0] + [i for i in range(1, n - 1) if mask >> (i - 1) & 1] + [n - 1]
        if all(q in good for q in zip(use, use[1:])):
            c = a * sum(h - p[i][1] for i in use) + b * sum((p[j][0] - p[i][0]) ** 2 for i, j in zip(use, use[1:]))
            res = c if res is None else min(res, c)
    return "impossible" if res is None else str(res)
