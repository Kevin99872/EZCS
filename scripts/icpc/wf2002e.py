EN = "Island Hopping"
TITLE = "海底電纜的平均等待時間"
DIFF = 2
STORY = """有 n 座島，第 i 座島在座標 (x, y)，有 m 位居民。1 號島是主島，一開始就有網路。
現在要鋪設電纜連接所有的島，每條電纜以直線連接兩座島，長度是兩島的距離，並選用電纜總長度最小的方案。
所有電纜同時開始施工，長度為 d 的電纜需要 d 天完成。一座島只要能經由已完成的電纜連到主島，就立刻有網路。
請求出所有居民 (包含主島的居民，等待時間為 0) 平均要等幾天，也就是「各島等待天數 × 該島居民數」的總和除以居民總數。
如果有多種總長度最小的方案，它們算出的答案都相同。"""
INP = """第一行一個整數 n。
接下來 n 行，每行三個整數 x y m，依序描述 1 到 n 號島。任兩座島的座標都不同。"""
OUT = "輸出平均天數，四捨五入到小數點後 2 位，一定要印出 2 位小數。測資保證不會落在進位邊界附近。"
LIM = "1 ≤ n ≤ 50；0 ≤ x, y ≤ 1000；1 ≤ m ≤ 10000。"
SOL = """
from math import dist

n = int(input())
isle = [tuple(map(int, input().split())) for _ in range(n)]
# Prim 演算法：wait[v] 是主島到 v 的路徑上最長的一條電纜
wait = {0: 0.0}
near = {v: (dist(isle[0][:2], isle[v][:2]), 0) for v in range(1, n)}
while near:
    v = min(near, key=lambda i: near[i][0])
    d, u = near.pop(v)
    wait[v] = max(wait[u], d)
    for w in near:
        near[w] = min(near[w], (dist(isle[v][:2], isle[w][:2]), v))
total = sum(wait[i] * isle[i][2] for i in range(n))
print(f"{total / sum(p[2] for p in isle):.2f}")
"""
FIXED = [
    "4\n0 0 10\n3 4 20\n3 6 5\n9 6 15\n",
    "1\n5 5 100\n",
    "5\n10 10 1\n13 10 2\n10 14 3\n20 14 1\n20 20 1\n",
]


def _average(s):
    # 等待時間是所有路徑中「最長一段」的最小值，用 Floyd 的方式計算
    rows = [tuple(map(int, line.split())) for line in s.strip().split("\n")[1:]]
    n = len(rows)
    d = [[((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) for b in rows] for a in rows]
    for k in range(n):
        for i in range(n):
            for j in range(n):
                d[i][j] = min(d[i][j], max(d[i][k], d[k][j]))
    return sum(d[0][i] ** 0.5 * rows[i][2] for i in range(n)) / sum(p[2] for p in rows)


def gen(r, big):
    while True:
        n = 50 if big else r.randint(1, 7)
        c = 1000 if big else r.choice([3, 10])
        spots = set()
        while len(spots) < n:
            spots.add((r.randint(0, c), r.randint(0, c)))
        spots = sorted(spots)
        r.shuffle(spots)
        s = "\n".join([str(n)] + [f"{x} {y} {r.randint(1, 10000 if big else 9)}" for x, y in spots]) + "\n"
        if abs(_average(s) * 100 % 1 - 0.5) > 1e-6:
            return s


def brute(s):
    return "%.2f" % _average(s)
