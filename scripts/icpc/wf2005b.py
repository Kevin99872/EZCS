EN = "Simplified GSM Network"
TITLE = "最少換基地台的路線"
DIFF = 3
STORY = """平面上有 B 座基地台與 C 座城市，都視為一個點。手機在任何位置都會連到直線距離最近的基地台。
有 R 條道路，每條道路是連接兩座城市的直線段，可以雙向通行。
沿著道路移動時，最近的基地台一改變，手機就要切換一次。
回答 Q 個詢問：從城市 s 走到城市 d，最少要切換幾次？只能沿道路移動，而且只能在城市換到另一條道路。"""
INP = """第一行四個整數 B、C、R、Q。
接下來 B 行，每行兩個整數，為一座基地台的 x、y 座標。
接下來 C 行，每行兩個整數，依序為城市 1 到城市 C 的 x、y 座標。
接下來 R 行，每行兩個不同的城市編號，代表這兩座城市之間有一條道路。
最後 Q 行，每行兩個城市編號 s d，可能相同。"""
OUT = "每個詢問輸出一行：最少切換次數；無法到達時輸出 Impossible。s 與 d 相同時答案是 0。"
LIM = """1 ≤ B ≤ 50；1 ≤ C ≤ 50；0 ≤ R ≤ 250；1 ≤ Q ≤ 10；座標絕對值不超過 1000。
基地台的位置互不相同，城市的位置互不相同，同一對城市之間最多一條道路。
保證每座城市的最近基地台只有一座；道路上任何一點的最近基地台最多兩座同時並列，而且道路不會有一整段都是並列的情形。"""
SOL = """
import sys
data = iter(map(int, sys.stdin.read().split()))
B, C, R, Q = (next(data) for _ in range(4))
towers = [(next(data), next(data)) for _ in range(B)]
cities = [(next(data), next(data)) for _ in range(C)]


def switches(p, q):
    # 到各基地台的距離平方扣掉共同的部分後，是 t 的一次函數 a*t+b (0<=t<=1)
    dx, dy = q[0] - p[0], q[1] - p[1]
    line = [(-2 * (dx * x + dy * y), (p[0] - x) ** 2 + (p[1] - y) ** 2) for x, y in towers]
    a, b = min(line, key=lambda v: v[1])
    count = 0
    while True:
        best = None
        for c, d in line:
            num, den = d - b, a - c
            if den > 0 and num < den:          # 在走完之前會變得更近
                if best is None or num * best[1] < best[0] * den:
                    best = (num, den, c, d)
        if best is None:
            return count
        a, b = best[2], best[3]
        count += 1


INF = 10 ** 9
dist = [[0 if i == j else INF for j in range(C)] for i in range(C)]
for _ in range(R):
    u, v = next(data) - 1, next(data) - 1
    dist[u][v] = dist[v][u] = switches(cities[u], cities[v])
for k in range(C):
    for i in range(C):
        for j in range(C):
            if dist[i][k] + dist[k][j] < dist[i][j]:
                dist[i][j] = dist[i][k] + dist[k][j]
for _ in range(Q):
    s, d = next(data) - 1, next(data) - 1
    print(dist[s][d] if dist[s][d] < INF else "Impossible")
"""
FIXED = [
    "3 4 3 3\n0 0\n10 0\n4 9\n1 1\n9 1\n5 8\n-3 -4\n1 2\n1 3\n3 2\n1 2\n2 3\n1 4\n",
    "1 1 0 1\n0 0\n5 5\n1 1\n",
    "4 5 5 3\n0 0\n20 0\n40 0\n20 30\n1 -2\n39 -3\n-1 3\n18 25\n41 2\n1 2\n1 3\n3 4\n4 5\n5 2\n1 2\n3 5\n4 2\n",
]


def _valid(p, q, towers):
    """城市與道路是否符合 LIM 的保證"""
    dx, dy = q[0] - p[0], q[1] - p[1]
    line = [(-2 * (dx * x + dy * y), (p[0] - x) ** 2 + (p[1] - y) ** 2) for x, y in towers]
    low = min(b for _, b in line)
    now = [v for v in line if v[1] == low]
    while True:
        if len(now) > 1:
            return False
        a, b = now[0]
        nxt = [(d - b, a - c, c, d) for c, d in line if c < a and d - b <= a - c]
        if not nxt:
            return True
        m = nxt[0]
        for v in nxt:
            if v[0] * m[1] < m[0] * v[1]:
                m = v
        if m[0] == m[1]:
            return False
        now = [(v[2], v[3]) for v in nxt if v[0] * m[1] == m[0] * v[1]]


def gen(r, big):
    lim = 1000 if big else 12
    B, C = (50, 50) if big else (r.randint(1, 6), r.randint(2, 5))
    want, Q = (120, 10) if big else (r.randint(0, 6), r.randint(1, 3))
    pt = lambda: (r.randint(-lim, lim), r.randint(-lim, lim))
    towers = set()
    while len(towers) < B:
        towers.add(pt())
    towers = sorted(towers)
    r.shuffle(towers)
    cities = []
    while len(cities) < C:
        c = pt()
        ds = sorted((c[0] - x) ** 2 + (c[1] - y) ** 2 for x, y in towers)
        if c not in cities and (B == 1 or ds[0] < ds[1]):
            cities.append(c)
    pairs = [(i, j) for i in range(C) for j in range(i + 1, C)]
    r.shuffle(pairs)
    roads = [e for e in pairs if _valid(cities[e[0]], cities[e[1]], towers)][:want]
    out = [f"{B} {C} {len(roads)} {Q}"] + [f"{x} {y}" for x, y in towers + cities]
    out += [f"{i + 1} {j + 1}" if r.random() < 0.5 else f"{j + 1} {i + 1}" for i, j in roads]
    out += [f"{r.randint(1, C)} {r.randint(1, C)}" for _ in range(Q)]
    return "\n".join(out) + "\n"


def brute(s):
    from fractions import Fraction as F
    rows = [tuple(map(int, line.split())) for line in s.split("\n") if line]
    B, C, R, Q = rows[0]
    towers, cities = rows[1:B + 1], rows[B + 1:B + C + 1]
    roads, asks = rows[B + C + 1:B + C + R + 1], rows[B + C + R + 1:]

    def near(p, q, t):
        x, y = p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t
        return min(range(B), key=lambda i: (towers[i][0] - x) ** 2 + (towers[i][1] - y) ** 2)

    cost = {}
    for u, v in roads:
        p, q = cities[u - 1], cities[v - 1]
        cuts = {F(0), F(1)}
        for i in range(B):                     # 所有中垂線與道路的交點
            for j in range(i):
                (ax, ay), (bx, by) = towers[i], towers[j]
                den = 2 * ((q[0] - p[0]) * (bx - ax) + (q[1] - p[1]) * (by - ay))
                num = bx * bx + by * by - ax * ax - ay * ay - 2 * (p[0] * (bx - ax) + p[1] * (by - ay))
                if den and 0 < F(num, den) < 1:
                    cuts.add(F(num, den))
        cuts = sorted(cuts)
        seq = [near(p, q, (a + b) / 2) for a, b in zip(cuts, cuts[1:])]
        cost[u, v] = cost[v, u] = sum(a != b for a, b in zip(seq, seq[1:]))

    def walk(u, d, seen):
        if u == d:
            return 0
        res = [cost[u, v] + w for v in range(1, C + 1) if v not in seen and (u, v) in cost
               for w in [walk(v, d, seen | {v})] if w is not None]
        return min(res) if res else None

    ans = [walk(a, b, {a}) for a, b in asks]
    return "\n".join("Impossible" if a is None else str(a) for a in ans)
