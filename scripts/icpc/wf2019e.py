EN = "Dead-End Detector"
TITLE = "死路標誌的最少設置"
DIFF = 2
STORY = """有 n 個路口和 m 條雙向道路。行走時不准迴轉，也就是走完一條道路到達路口後，不能立刻從同一條道路折返。
對一條連接 v 和 w 的道路，「從 v 端進入」是指從 v 沿這條路走向 w。
如果從 v 端進入之後，在不迴轉的前提下再也無法回到 v，這個入口就是「死路入口」，記為 (v, w)。

並不是每個死路入口都要立標誌：如果先從另一條道路的死路入口進入，不迴轉就能走到 v，接著再從 v 端進入這條路，
那麼駕駛早就看過標誌了，(v, w) 就是多餘的，不用設置。
請列出所有「是死路入口而且不多餘」的入口。"""
INP = """第一行兩個整數 n、m。
接下來 m 行，每行兩個整數 v w (v < w)，表示路口 v 和 w 之間有一條雙向道路。兩個路口之間最多一條道路。整張圖不一定連通。"""
OUT = """第一行輸出要設置的標誌數量 k。
接下來 k 行，每行輸出 v w，表示標誌設在連接 v 和 w 的道路的 v 端。依 v 由小到大排列，v 相同時依 w 由小到大排列。
k 為 0 時只輸出一行 0。"""
LIM = "1 ≤ n ≤ 1500；0 ≤ m ≤ 1500；1 ≤ v < w ≤ n。"
SOL = """
n, m = map(int, input().split())
adj = [set() for _ in range(n + 1)]
for _ in range(m):
    v, w = map(int, input().split())
    adj[v].add(w)
    adj[w].add(v)

# 反覆剝掉度數為 1 的路口，剩下仍有邊的部分就是含有環的核心
deg = [len(a) for a in adj]
gone = [False] * (n + 1)
stack = [v for v in range(1, n + 1) if deg[v] == 1]
while stack:
    v = stack.pop()
    if gone[v] or deg[v] != 1:
        continue
    gone[v] = True
    for w in adj[v]:
        if not gone[w]:
            deg[w] -= 1
            if deg[w] == 1:
                stack.append(w)

# 找出哪些路口所在的連通塊有環
cyclic = [False] * (n + 1)
stack = [v for v in range(1, n + 1) if deg[v] >= 2 and not gone[v]]
for v in stack:
    cyclic[v] = True
core = stack[:]
while stack:
    v = stack.pop()
    for w in adj[v]:
        if not cyclic[w]:
            cyclic[w] = True
            stack.append(w)

ans = []
for v in core:                      # 有環：從核心走進樹枝的入口
    ans += [(v, w) for w in adj[v] if gone[w]]
for v in range(1, n + 1):           # 整塊是樹：每個端點的唯一入口
    if not cyclic[v] and len(adj[v]) == 1:
        ans += [(v, w) for w in adj[v]]
ans.sort()
print(len(ans))
for v, w in ans:
    print(v, w)
"""
FIXED = [
    "7 6\n1 2\n2 3\n2 4\n5 6\n5 7\n6 7\n",
    "9 9\n1 2\n1 4\n2 3\n3 4\n3 5\n5 6\n5 7\n1 8\n8 9\n",
    "3 0\n",
]


def gen(r, big):
    n = 1500 if big else r.randint(1, 8)
    pairs = set()
    if big:
        for v in range(2, 1200):
            if v not in (500, 900):
                pairs.add((r.randint(max(1, v - 40), v - 1), v))
        while len(pairs) < 1230:
            v = r.randint(1, 890)
            pairs.add((v, r.randint(v + 1, 895)))
    else:
        every = [(a, b) for a in range(1, n + 1) for b in range(a + 1, n + 1)]
        pairs = set(r.sample(every, r.randint(0, min(len(every), n + 1))))
    p = list(range(1, n + 1))
    r.shuffle(p)
    edges = sorted(tuple(sorted((p[a - 1], p[b - 1]))) for a, b in sorted(pairs))
    r.shuffle(edges)
    return "\n".join([f"{n} {len(edges)}"] + [f"{a} {b}" for a, b in edges]) + "\n"


def brute(s):
    # 直接在「有方向的道路」上搜尋，照定義檢查
    d = list(map(int, s.split()))
    m = d[1]
    arcs = []
    for i in range(m):
        a, b = d[2 + 2 * i], d[3 + 2 * i]
        arcs += [(a, b), (b, a)]

    def reach(e):
        seen, todo = {e}, [e]
        while todo:
            a, b = todo.pop()
            for f in arcs:
                if f[0] == b and f[1] != a and f not in seen:
                    seen.add(f)
                    todo.append(f)
        return seen

    go = {e: reach(e) for e in arcs}
    dead = [e for e in arcs if all(f[1] != e[0] for f in go[e])]
    res = [e for e in dead if not any(f != e and f != e[::-1] and e in go[f] for f in dead)]
    return "\n".join([str(len(res))] + [f"{a} {b}" for a, b in sorted(res)])
