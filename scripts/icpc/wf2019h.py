EN = "Hobson's Trains"
TITLE = "單向列車的可達站數"
DIFF = 2
STORY = """有 n 個車站，編號 1 到 n。每個車站只有一班單向列車，從車站 i 出發只能到車站 d_i。
一張車票最多可以連續搭 k 班車 (也可以一班都不搭)。
請對每個車站 A 計算：有幾個車站可以用一張車票到達 A。A 自己也要算在內。"""
INP = """第一行兩個整數 n、k。
接下來 n 行，第 i 行一個整數 d_i，表示車站 i 的列車開往的車站。"""
OUT = "共 n 行，第 i 行輸出能在 k 班車以內到達車站 i 的車站數量 (包含 i 自己)。"
LIM = "2 ≤ n ≤ 3000；1 ≤ k ≤ n − 1；1 ≤ d_i ≤ n，且 d_i ≠ i。"
SOL = """
n, k = map(int, input().split())
to = [int(input()) - 1 for _ in range(n)]

# size[v] = 從 v 出發一共會經過幾個不同的車站
size = [0] * n
state = [0] * n
for s in range(n):
    path = []
    v = s
    while state[v] == 0:
        state[v] = 1
        path.append(v)
        v = to[v]
    if state[v] == 1:               # 這次找到新的環
        at = path.index(v)
        for u in path[at:]:
            size[u] = len(path) - at
            state[u] = 2
        path = path[:at]
    for u in reversed(path):
        size[u] = size[to[u]] + 1
        state[u] = 2

# 每個起點要讓路徑上前 L 個車站各加 1，用倍增把整段加值拆開，再由大到小往下推
up = [to]
while 2 ** len(up) <= n:
    p = up[-1]
    up.append([p[p[v]] for v in range(n)])
add = [[0] * n for _ in up]
for v in range(n):
    L = min(k + 1, size[v])
    u = v
    for j in range(len(up)):
        if L >> j & 1:
            add[j][u] += 1
            u = up[j][u]
for j in range(len(up) - 1, 0, -1):
    for v in range(n):
        c = add[j][v]
        if c:
            add[j - 1][v] += c
            add[j - 1][up[j - 1][v]] += c
print("\\n".join(map(str, add[0])))
"""
FIXED = [
    "7 2\n3\n3\n4\n5\n6\n4\n1\n",
    "2 1\n2\n1\n",
    "6 5\n2\n3\n4\n5\n6\n1\n",
]
N_BIG = 2


def gen(r, big):
    n = 3000 if big else r.randint(2, 9)
    k = r.choice([n // 2, n - 1, 300]) if big else r.randint(1, n - 1)
    near = r.random() < 0.5         # 一半的測資做成長鏈，另一半完全隨機
    d = []
    for i in range(1, n + 1):
        x = r.randint(max(1, i - 3), min(n, i + 3)) if near and r.random() < 0.02 else i % n + 1 if near else r.randint(1, n)
        while x == i:
            x = r.randint(1, n)
        d.append(x)
    p = list(range(1, n + 1))
    r.shuffle(p)
    e = [0] * n
    for i in range(n):
        e[p[i] - 1] = p[d[i] - 1]
    return "\n".join(map(str, [f"{n} {k}"] + e)) + "\n"


def brute(s):
    n, k, *d = map(int, s.split())
    cnt = [0] * n
    for i in range(n):
        seen, v = {i + 1}, i + 1
        for _ in range(k):
            v = d[v - 1]
            seen.add(v)
        for v in seen:
            cnt[v - 1] += 1
    return "\n".join(map(str, cnt))
