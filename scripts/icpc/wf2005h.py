EN = "The Great Wall Game"
TITLE = "棋子排成一直線"
DIFF = 2
STORY = """n × n 的方格棋盤上有 n 顆棋子，每格最多放一顆。
每一步可以把任意一顆棋子往上、下、左、右移動一格，目標格必須是空的，也不能離開棋盤。
請問最少要幾步，才能讓 n 顆棋子剛好佔滿某一整列、某一整行，或兩條主對角線的其中一條？"""
INP = """第一行一個整數 n。
接下來 n 行，每行兩個整數 r c，表示一顆棋子在第 r 列第 c 行 (從 1 開始編號)。"""
OUT = "輸出一個整數，代表最少步數；一開始就排好時為 0。"
LIM = "1 ≤ n ≤ 15；棋子的位置互不相同。"
SOL = """
n = int(input())
stones = [tuple(map(int, input().split())) for _ in range(n)]


def match(targets):
    # 匈牙利演算法：棋子與目標格的最小成本配對
    INF = 10 ** 9
    u, v, own = [0] * (n + 1), [0] * (n + 1), [0] * (n + 1)
    for i in range(1, n + 1):
        own[0], j0 = i, 0
        low, prev, used = [INF] * (n + 1), [0] * (n + 1), [False] * (n + 1)
        while own[j0]:
            used[j0] = True
            r, c = stones[own[j0] - 1]
            delta, j1 = INF, 0
            for j in range(1, n + 1):
                if not used[j]:
                    x, y = targets[j - 1]
                    cur = abs(r - x) + abs(c - y) - u[own[j0]] - v[j]
                    if cur < low[j]:
                        low[j], prev[j] = cur, j0
                    if low[j] < delta:
                        delta, j1 = low[j], j
            for j in range(n + 1):
                if used[j]:
                    u[own[j]] += delta
                    v[j] -= delta
                else:
                    low[j] -= delta
            j0 = j1
        while j0:
            own[j0] = own[prev[j0]]
            j0 = prev[j0]
    return -v[0]


k = range(1, n + 1)
walls = [[(i, j) for j in k] for i in k] + [[(j, i) for j in k] for i in k]
walls += [[(i, i) for i in k], [(i, n + 1 - i) for i in k]]
print(min(match(w) for w in walls))
"""
FIXED = [
    "3\n1 1\n2 3\n3 3\n",
    "1\n1 1\n",
    "4\n1 4\n2 3\n3 2\n4 1\n",
    "4\n1 1\n1 2\n2 1\n2 2\n",
]


def gen(r, big):
    n = 15 if big else r.choice([1, 2, 3, 3, 3, 4, 4, 4, 4, 4])
    cells = [(i, j) for i in range(1, n + 1) for j in range(1, n + 1)]
    if big or r.random() < 0.6:
        pick = r.sample(cells, n)
    else:                                      # 棋子集中在一角，步數較多
        cells.sort(key=lambda p: (max(p), r.random()))
        pick = cells[:n]
        r.shuffle(pick)
    return f"{n}\n" + "".join(f"{a} {b}\n" for a, b in pick)


def brute(s):
    v = list(map(int, s.split()))
    n = v[0]
    start = frozenset(zip(v[1::2], v[2::2]))
    k = range(1, n + 1)
    goal = {frozenset((i, j) for j in k) for i in k} | {frozenset((j, i) for j in k) for i in k}
    goal |= {frozenset((i, i) for i in k), frozenset((i, n + 1 - i) for i in k)}
    seen, layer, step = {start}, [start], 0
    while True:                                # 直接對整個盤面做 BFS
        if any(b in goal for b in layer):
            return str(step)
        nxt = []
        for b in layer:
            for x, y in b:
                for p in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                    if 1 <= p[0] <= n and 1 <= p[1] <= n and p not in b:
                        c = b - {(x, y)} | {p}
                        if c not in seen:
                            seen.add(c)
                            nxt.append(c)
        layer, step = nxt, step + 1
