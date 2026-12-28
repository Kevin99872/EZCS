EN = "Internet Bandwidth"
TITLE = "網路頻寬"
DIFF = 2
STORY = """有 n 台電腦與 c 條雙向線路，每條線路有自己的頻寬。資料可以同時分散走很多條路徑，但每條線路上兩個方向的傳輸量加起來不能超過它的頻寬。電腦本身沒有流量限制，也不會留下資料。
請求出從電腦 s 到電腦 t 每單位時間最多能傳多少資料。"""
INP = """第一行一個整數 n。
第二行三個整數 s、t、c。
接下來 c 行，每行三個整數 a b w，表示 a 與 b 之間有一條頻寬為 w 的線路。同一對電腦之間可能有多條線路，但線路不會連到自己。"""
OUT = "輸出最大傳輸量；無法從 s 傳到 t 時輸出 0。"
LIM = "2 ≤ n ≤ 100；1 ≤ s, t ≤ n 且 s ≠ t；1 ≤ c ≤ 1000；0 ≤ w ≤ 1000。"
SOL = """
n = int(input())
s, t, c = map(int, input().split())
cap = [{} for _ in range(n + 1)]
for _ in range(c):
    a, b, w = map(int, input().split())
    cap[a][b] = cap[a].get(b, 0) + w
    cap[b][a] = cap[b].get(a, 0) + w

flow = 0
while True:
    # 每次用廣度優先搜尋找一條最短的可增加路徑
    prev = {s: s}
    queue = [s]
    for u in queue:
        for v, w in cap[u].items():
            if w > 0 and v not in prev:
                prev[v] = u
                queue.append(v)
        if t in prev:
            break
    if t not in prev:
        break
    path = [t]
    while path[-1] != s:
        path.append(prev[path[-1]])
    add = min(cap[u][v] for v, u in zip(path, path[1:]))
    for v, u in zip(path, path[1:]):
        cap[u][v] -= add
        cap[v][u] += add
    flow += add
print(flow)
"""
FIXED = [
    "5\n1 5 7\n1 2 9\n1 3 6\n2 3 4\n2 5 3\n3 4 12\n4 5 8\n2 5 2\n",
    "3\n3 1 2\n1 2 7\n2 1 5\n",
    "2\n2 1 3\n1 2 1000\n2 1 1000\n1 2 0\n",
]


def gen(r, big):
    n = 100 if big else r.randint(2, 6)
    c = 1000 if big else r.randint(1, 10)
    w = 1000 if big else r.choice([2, 10])
    s, t = r.sample(range(1, n + 1), 2)
    out = [str(n), f"{s} {t} {c}"]
    for _ in range(c):
        a, b = r.sample(range(1, n + 1), 2)
        out.append(f"{a} {b} {r.randint(0, w)}")
    return "\n".join(out) + "\n"


def brute(s):
    # 最大流等於最小割：列舉所有把 s 與 t 分開的方法
    rows = [list(map(int, line.split())) for line in s.strip().split("\n")]
    n, (src, dst, _) = rows[0][0], rows[1]
    best = None
    for mask in range(1 << n):
        if mask >> (src - 1) & 1 and not mask >> (dst - 1) & 1:
            cut = sum(w for a, b, w in rows[2:] if (mask >> (a - 1) & 1) != (mask >> (b - 1) & 1))
            best = cut if best is None else min(best, cut)
    return str(best)
