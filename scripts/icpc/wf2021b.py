EN = "Dungeon Crawler"
TITLE = "先拿鑰匙再過陷阱的探索路線"
DIFF = 3
STORY = """有 n 個房間，由 n − 1 條雙向通道連成一棵樹，走過每條通道都要花固定的時間。
其中一間有鑰匙，另一間有陷阱：還沒到過鑰匙房間就踏進陷阱房間，會永遠被困住；到過鑰匙房間之後，陷阱房間就可以自由進出。

現在有 q 個互相獨立的情境，每個情境指定起點 s、鑰匙房間 k、陷阱房間 t。
請求出從 s 出發、每個房間都至少到過一次、而且沒有被困住的最短時間。不需要回到起點，走完最後一個新房間就結束。"""
INP = """第一行兩個整數 n、q。
接下來 n − 1 行，每行三個整數 u v w，表示房間 u 和 v 之間有通道，走一次要花時間 w。
再接下來 q 行，每行三個互不相同的整數 s k t。"""
OUT = "共 q 行，依序輸出每個情境的最短時間；不可能走完所有房間時輸出 impossible。"
LIM = "3 ≤ n ≤ 500；1 ≤ q ≤ 500；1 ≤ w ≤ 1000000。"
SOL = """
n, q = map(int, input().split())
adj = [[] for _ in range(n + 1)]
total = 0
for _ in range(n - 1):
    u, v, w = map(int, input().split())
    adj[u].append((v, w))
    adj[v].append((u, w))
    total += 2 * w

cache = {}


def rooted(s):
    # 以 s 為根，求父節點、深度、子樹內的最大深度
    if s not in cache:
        par, dep = [0] * (n + 1), [0] * (n + 1)
        order = [s]
        for v in order:
            for u, w in adj[v]:
                if u != par[v]:
                    par[u] = v
                    dep[u] = dep[v] + w
                    order.append(u)
        far = dep[:]
        for v in reversed(order):
            p = par[v]
            if far[v] > far[p]:
                far[p] = far[v]
        cache[s] = par, dep, far
    return cache[s]


for _ in range(q):
    s, k, t = map(int, input().split())
    par, dep, far = rooted(s)
    path = [k]
    while path[-1] != s:
        path.append(par[path[-1]])
    if t in path:
        print("impossible")
        continue
    on = set(path)
    c = t
    while c not in on:              # c 是前往鑰匙和前往陷阱的分岔點
        c = par[c]
    # 走遍全部並回到起點要 total，停在終點 e 可以省下 s 到 e 的距離。
    # 但若 e 和鑰匙在分岔點之後有共同路段，那一段得多來回一次
    save = 0
    below = 0
    for v in path:
        deepest = dep[v]
        for u, w in adj[v]:
            if u != par[v] and u != below and far[u] > deepest:
                deepest = far[u]
        save = max(save, deepest - 2 * max(0, dep[v] - dep[c]))
        below = v
    print(total - save)
"""
FIXED = [
    "6 4\n1 2 2\n2 3 5\n2 4 1\n4 5 6\n1 6 3\n1 3 5\n1 5 3\n3 6 2\n6 1 5\n",
    "3 2\n1 2 1000000\n2 3 1000000\n1 2 3\n2 1 3\n",
]
N_BIG = 2


def gen(r, big):
    n, q = (500, 500) if big else (r.randint(3, 6), r.randint(1, 3))
    m = 1000000 if big else r.choice([1, 9])
    span = r.choice([3, 20, n])     # 控制樹的深淺
    p = list(range(1, n + 1))
    r.shuffle(p)
    edges = []
    for i in range(1, n):
        a, b = p[i], p[r.randint(max(0, i - span), i - 1)]
        edges.append(f"{a} {b} {r.randint(1, m)}" if r.random() < 0.5 else f"{b} {a} {r.randint(1, m)}")
    r.shuffle(edges)
    ask = [" ".join(map(str, r.sample(range(1, n + 1), 3))) for _ in range(q)]
    return "\n".join([f"{n} {q}"] + edges + ask) + "\n"


def brute(s):
    # 對 (到過的房間集合, 目前房間) 做最短路徑搜尋
    import heapq
    d = list(map(int, s.split()))
    n, q = d[:2]
    e = [tuple(d[2 + 3 * i:5 + 3 * i]) for i in range(n - 1)]
    e += [(v, u, w) for u, v, w in e]
    res = []
    for i in range(q):
        a, k, t = d[2 + 3 * (n - 1 + i):5 + 3 * (n - 1 + i)]
        heap, done, ans = [(0, 1 << a, a)], set(), "impossible"
        while heap:
            c, mask, v = heapq.heappop(heap)
            if (mask, v) in done:
                continue
            done.add((mask, v))
            if mask == (2 << n) - 2:
                ans = str(c)
                break
            for x, y, w in e:
                if x == v and (y != t or mask >> k & 1):
                    heapq.heappush(heap, (c + w, mask | 1 << y, y))
        res.append(ans)
    return "\n".join(res)
