EN = "Airport Configuration"
TITLE = "登機門配置的人流量"
DIFF = 1
STORY = """一條走廊的北側有 n 個入口門，南側有 n 個出口門，兩側的第 1 到第 n 個門由左到右等距排列，北側第 i 個門正對南側第 i 個門。相鄰兩門的距離是 1，走廊的寬度也是 1，而且不能斜著穿越，所以從北側第 i 個門走到南側第 j 個門的距離是 |i - j| + 1。
有 n 個城市，每個城市分配到一個入口門與一個出口門。從城市 a 轉往城市 b 的旅客，會從 a 的入口門走到 b 的出口門。
一種配置的總負荷，是所有城市配對的「人數 × 距離」總和。給定多種配置，請依總負荷由小到大排列；總負荷相同時，配置編號小的在前。"""
INP = """第一行一個整數 n。
接下來 n 行描述轉乘人數，每行開頭兩個整數 a k，後面接著 k 組「b p」，表示有 p 人從城市 a 轉往城市 b。每個城市 a 恰好出現一行，同一行的 b 不重複且不等於 a，沒有列出的配對代表沒有人。
下一行一個整數 m，是配置的數量。
接下來每種配置三行：第一行是配置編號；第二行 n 個整數，依序是北側第 1 到第 n 個門分配到的城市；第三行 n 個整數，依序是南側各門分配到的城市。兩者都是 1 到 n 的排列。"""
OUT = "共 m 行，每行輸出配置編號與總負荷，以一個空白分隔。"
LIM = "2 ≤ n ≤ 24；0 ≤ k ≤ n-1；1 ≤ p ≤ 500；1 ≤ m ≤ 20；配置編號 1 到 1000，互不相同。"
SOL = """
n = int(input())
flow = []
for _ in range(n):
    a, k, *rest = map(int, input().split())
    for i in range(k):
        flow.append((a, rest[2 * i], rest[2 * i + 1]))
res = []
for _ in range(int(input())):
    name = int(input())
    north = {c: i for i, c in enumerate(input().split())}
    south = {c: i for i, c in enumerate(input().split())}
    load = sum(p * (abs(north[str(a)] - south[str(b)]) + 1) for a, b, p in flow)
    res.append((load, name))
for load, name in sorted(res):
    print(name, load)
"""
FIXED = [
    "3\n2 2 1 4 3 7\n1 1 3 5\n3 0\n3\n8\n1 2 3\n3 1 2\n5\n3 2 1\n1 3 2\n2\n2 1 3\n1 3 2\n",
    "2\n1 1 2 1\n2 1 1 1\n2\n9\n2 1\n1 2\n4\n1 2\n2 1\n",
    "2\n1 0\n2 0\n1\n6\n1 2\n1 2\n",
]


def gen(r, big):
    n = 24 if big else r.randint(2, 5)
    m = 20 if big else r.randint(1, 5)
    cities = list(range(1, n + 1))
    out = [str(n)]
    for a in r.sample(cities, n):
        others = [c for c in cities if c != a]
        ds = r.sample(others, n - 1 if big else r.randint(0, n - 1))
        out.append(" ".join(map(str, [a, len(ds)] + [v for d in ds for v in (d, r.randint(1, 500 if big else 3))])))
    out.append(str(m))
    for name in r.sample(range(1, 1001 if big else 10), m):
        out += [str(name), " ".join(map(str, r.sample(cities, n))), " ".join(map(str, r.sample(cities, n)))]
    return "\n".join(out) + "\n"


def brute(s):
    # 在門與門相連的圖上實際走出最短路
    it = iter(s.split("\n"))
    n = int(next(it))
    want = [[0] * (n + 1) for _ in range(n + 1)]
    for _ in range(n):
        v = list(map(int, next(it).split()))
        for i in range(2, len(v), 2):
            want[v[0]][v[i]] = v[i + 1]

    def walk(i, j):
        seen, layer, step = {(0, i)}, [(0, i)], 0
        while (1, j) not in seen:
            layer = [c for y, x in layer for c in ((1 - y, x), (y, x - 1), (y, x + 1)) if 0 <= c[1] < n]
            seen |= set(layer)
            step += 1
        return step

    left = []
    for _ in range(int(next(it))):
        name = int(next(it))
        a, b = (list(map(int, next(it).split())) for _ in range(2))
        left.append([name, sum(want[a[i]][b[j]] * walk(i, j) for i in range(n) for j in range(n))])
    left.sort()
    left.sort(key=lambda x: x[1])
    return "\n".join(f"{x} {y}" for x, y in left)
