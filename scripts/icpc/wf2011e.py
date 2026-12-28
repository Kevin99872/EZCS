EN = "Coffee Central"
TITLE = "咖啡店最多的路口"
DIFF = 2
STORY = """城市是一個棋盤，路口座標為 (x, y)，1 ≤ x ≤ dx、1 ≤ y ≤ dy。其中 n 個路口有咖啡店。
兩個路口 (a, b) 與 (c, d) 的步行距離是 |a - c| + |b - d|。
有 q 個詢問，每個詢問給定最遠願意走的距離 m。請找出一個路口，讓步行距離不超過 m 的咖啡店最多 (路口本身的咖啡店也算)。
如果有好幾個路口並列最多，選 y 最小的；還是並列時，選 x 最小的。"""
INP = """第一行四個整數 dx、dy、n、q。
接下來 n 行，每行兩個整數 x y，為一間咖啡店的位置，位置都不相同。
最後 q 行，每行一個整數 m。"""
OUT = "每個詢問輸出一行三個整數：最多能走到的咖啡店數量、所選路口的 x、所選路口的 y，以空白分隔。"
LIM = "1 ≤ dx, dy ≤ 100；0 ≤ n ≤ 2000，且 n ≤ dx × dy；1 ≤ q ≤ 10；0 ≤ m ≤ 10^6。"
SOL = """
dx, dy, n, q = map(int, input().split())
# 令 u = x+y、v = x-y+dy，步行距離不超過 m 的菱形就變成 (u, v) 上的正方形
S = dx + dy
total = [[0] * (S + 1) for _ in range(S + 1)]
for _ in range(n):
    x, y = map(int, input().split())
    total[x + y][x - y + dy] += 1
for u in range(1, S + 1):
    run = 0
    for v in range(1, S + 1):
        run += total[u][v]
        total[u][v] = run + total[u - 1][v]

for _ in range(q):
    m = int(input())
    best = (-1, 0, 0)
    for y in range(1, dy + 1):
        for x in range(1, dx + 1):
            u, v = x + y, x - y + dy
            top = total[min(S, u + m)]
            low = total[max(0, u - m - 1)]
            a, b = max(0, v - m - 1), min(S, v + m)
            c = top[b] - top[a] - low[b] + low[a]
            if c > best[0]:
                best = (c, x, y)
    print(*best)
"""
FIXED = [
    "5 3 4 3\n1 3\n3 1\n5 2\n5 3\n0\n1\n3\n",
    "4 6 0 1\n2\n",
    "1 1 1 2\n1 1\n0\n1000000\n",
]


def gen(r, big):
    dx, dy = (r.randint(95, 100), r.randint(95, 100)) if big else (r.randint(1, 7), r.randint(1, 7))
    cells = [(x, y) for x in range(1, dx + 1) for y in range(1, dy + 1)]
    n = 2000 if big else r.randint(0, min(len(cells), 9))
    q = 10 if big else r.randint(1, 4)
    out = [f"{dx} {dy} {n} {q}"] + [f"{x} {y}" for x, y in r.sample(cells, n)]
    top = 60 if big else 8
    out += [str(r.randint(0, top)) for _ in range(q - 1)] + [str(r.choice([0, 1, top, 10 ** 6]))]
    return "\n".join(out) + "\n"


def brute(s):
    rows = [tuple(map(int, line.split())) for line in s.strip().split("\n")]
    dx, dy, n, q = rows[0]
    shops = rows[1:n + 1]
    res = []
    for (m,) in rows[n + 1:]:
        spots = [(-sum(abs(x - a) + abs(y - b) <= m for a, b in shops), y, x)
                 for x in range(1, dx + 1) for y in range(1, dy + 1)]
        c, y, x = min(spots)
        res.append(f"{-c} {x} {y}")
    return "\n".join(res)
