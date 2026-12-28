EN = "Tree-Lined Streets"
TITLE = "街道最多種幾棵樹"
DIFF = 2
STORY = """平面上有 n 條街道，每條都是一條線段。要沿著街道種樹 (樹種在線段上，可以種在端點)，規則如下：
1. 同一條街道上，任兩棵樹的距離至少 50 公尺。
2. 樹與同一條街道上的任何路口，距離至少 25 公尺。路口就是兩條街道相交的點。
不同街道上的樹互不影響。請求出最多能種幾棵樹。"""
INP = """第一行一個整數 n。
接下來 n 行，每行四個整數 x1 y1 x2 y2，表示一條街道的兩個端點，單位是公尺。
輸入保證：街道長度大於 0；任何街道的端點都不在其他街道上；每個路口恰好是兩條街道相交；每條街道被路口切成的每一小段 (沒有路口時就是整條街道)，長度與最接近的 25 的倍數至少相差 0.001 公尺。"""
OUT = "輸出最多能種的棵數。"
LIM = "1 ≤ n ≤ 100；0 ≤ 座標 ≤ 100000。"
SOL = """
from math import dist

n = int(input())
road = [tuple(map(int, input().split())) for _ in range(n)]
cuts = [[] for _ in range(n)]
for i in range(n):
    ax, ay, bx, by = road[i]
    dx, dy = bx - ax, by - ay
    for j in range(i):
        cx, cy, ex, ey = road[j]
        fx, fy = ex - cx, ey - cy
        det = dx * fy - dy * fx
        if det == 0:
            continue
        # 交點在兩條線段上的比例位置
        t = (cx - ax) * fy - (cy - ay) * fx
        u = (cx - ax) * dy - (cy - ay) * dx
        if det < 0:
            det, t, u = -det, -t, -u
        if 0 <= t <= det and 0 <= u <= det:
            cuts[i].append(t / det)
            cuts[j].append(u / det)
trees = 0
for (ax, ay, bx, by), cut in zip(road, cuts):
    size = dist((ax, ay), (bx, by))
    if not cut:
        trees += int(size // 50) + 1
        continue
    cut.sort()
    for gap in (cut[0], 1 - cut[-1]):
        trees += int((gap * size + 25) // 50)
    for p, q in zip(cut, cut[1:]):
        trees += int((q - p) * size // 50)
print(trees)
"""
FIXED = [
    "3\n0 10 130 10\n40 0 40 90\n200 0 200 49\n",
    "1\n3 4 3 5\n",
    "4\n10 0 10 140\n70 0 70 160\n0 20 90 20\n0 130 110 130\n",
    "2\n0 0 300 400\n0 390 310 0\n",
]


def _split(road):
    # 以精確分數求出每條街道上的路口位置 (距離起點的比例)；不合法時回傳 None
    from fractions import Fraction

    def side(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])

    cuts = [[] for _ in road]
    for i, (a, b) in enumerate(road):
        for j, (c, d) in enumerate(road):
            if i == j:
                continue
            p, q = side(c, d, a), side(c, d, b)
            u, v = side(a, b, c), side(a, b, d)
            for z, e, (g, h) in ((p, a, (c, d)), (q, b, (c, d))):
                if z == 0 and min(g[0], h[0]) <= e[0] <= max(g[0], h[0]) and min(g[1], h[1]) <= e[1] <= max(g[1], h[1]):
                    return None
            if (p > 0) != (q > 0) and (u > 0) != (v > 0) and p * q < 0 and u * v < 0:
                cuts[i].append(Fraction(p, p - q))
    return cuts


def gen(r, big):
    while True:
        n = 100 if big else r.randint(1, 5)
        c = 100000 if big else r.choice([60, 200, 400])
        road = []
        while len(road) < n:
            a, b = (r.randint(0, c), r.randint(0, c)), (r.randint(0, c), r.randint(0, c))
            if not big and r.random() < 0.5:
                b = r.choice([(a[0], b[1]), (b[0], a[1])])
            if a != b:
                road.append((a, b))
        cuts = _split(road)
        if cuts is None:
            continue
        good = True
        for (a, b), cut in zip(road, cuts):
            size = ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** 0.5
            marks = [0] + sorted(cut) + [1]
            for p, q in zip(marks, marks[1:]):
                rest = float(q - p) * size % 25
                good = good and 0.0011 < rest < 24.9989
        if good:
            return "\n".join([str(n)] + ["%d %d %d %d" % (a + b) for a, b in road]) + "\n"


def brute(s):
    # 從街道起點開始，每次把樹種在最早的合法位置
    v = [list(map(int, line.split())) for line in s.strip().split("\n")[1:]]
    road = [((a, b), (c, d)) for a, b, c, d in v]
    total = 0
    for (a, b), cut in zip(road, _split(road)):
        size = ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** 0.5
        marks = sorted(float(t) * size for t in cut)
        at = 0.0
        while True:
            for m in marks:
                if m - 25 + 1e-7 < at < m + 25:
                    at = m + 25
            if at > size + 1e-7:
                break
            total += 1
            at += 50
    return str(total)
