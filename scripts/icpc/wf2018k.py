EN = "Wireless is the New Fiber"
TITLE = "改建成樹狀網路"
DIFF = 2
STORY = """現有的網路有 n 個節點和 m 條線路，每條線路連接兩個不同的節點，同一對節點之間可以有多條線路。任兩個節點之間都有路徑相通。
現在要拆掉所有線路重新設計。新網路的任兩個節點之間必須恰好只有一條路徑 (也就是一棵樹)，要連接哪些節點可以自由決定，和舊線路無關。
如果一個節點在新網路中連接的線路數和舊網路不同，就需要改裝。請求出最少有幾個節點需要改裝。"""
INP = """第一行兩個整數 n、m。
接下來 m 行，每行兩個不同的整數 a、b，代表一條連接節點 a 和 b 的舊線路。節點編號為 0 到 n-1。"""
OUT = "輸出一個整數，代表最少需要改裝的節點數。不必輸出新網路的樣子。"
LIM = "2 ≤ n ≤ 1000；1 ≤ m ≤ 2000。"
SOL = """
n, m = map(int, input().split())
deg = [0] * n
for _ in range(m):
    a, b = map(int, input().split())
    deg[a] += 1
    deg[b] += 1
deg.sort()
if m == n - 1:                        # 原本就是一棵樹
    print(0)
else:
    # 樹的線路數總和是 2(n-1)。盡量保留線路數少的節點，要改裝的節點先各算 1 條
    left = 2 * (n - 1) - n
    keep = 0
    for d in deg:
        if d - 1 > left:
            break
        left -= d - 1
        keep += 1
    print(n - keep)
"""
FIXED = [
    "5 7\n0 1\n1 2\n2 0\n0 3\n3 1\n0 4\n0 1\n",
    "2 1\n1 0\n",
    "2 3\n0 1\n1 0\n0 1\n",
    "4 4\n0 1\n1 2\n2 3\n3 0\n",
    "5 4\n4 2\n2 0\n2 1\n1 3\n",
]


def gen(r, big):
    n = r.randint(800, 1000) if big else r.randint(2, 6)
    m = r.randint(1500, 2000) if big else n - 1 + r.choice([0, 1, 2, 3, 5, 8, 12])
    name = list(range(n))
    r.shuffle(name)
    near = r.choice([3, 50, n])
    edges = [(v, r.randrange(max(0, v - near), v)) for v in range(1, n)]
    hub = r.randint(1, n)
    while len(edges) < m:
        a, b = r.randrange(n), r.randrange(hub)
        if a != b:
            edges.append((a, b))
    r.shuffle(edges)
    return f"{n} {m}\n" + "".join(f"{name[a]} {name[b]}\n" for a, b in edges)


N_BIG = 3


def brute(s):
    # 用 Prüfer 序列枚舉所有的樹：節點的線路數等於它在序列中出現的次數加 1
    from itertools import product
    n, m, *v = map(int, s.split())
    old = [v.count(i) for i in range(n)]
    return str(min(sum(p.count(i) + 1 != old[i] for i in range(n)) for p in product(range(n), repeat=n - 2)))
