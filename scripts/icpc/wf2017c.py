EN = "Mission Improbable"
TITLE = "搬走最多的箱子"
DIFF = 3
STORY = """倉庫地面分成 r 列 c 行的格子，每一格疊著若干個大小相同的箱子 (可以是 0 個)。監視系統只記錄三種資訊：
・每一列中最高那一疊的高度。
・每一行中最高那一疊的高度。
・每一格是不是空的。
你可以拿走一些箱子，並把留下的箱子任意重新堆放在各格，但上面三種資訊都必須和原本完全相同。請求出最多可以拿走幾個箱子。"""
INP = """第一行兩個整數 r、c。
接下來 r 行，每行 c 個整數，為各格的箱子數。"""
OUT = "輸出最多可以拿走的箱子數。"
LIM = "1 ≤ r, c ≤ 40；0 ≤ 每格箱子數 ≤ 10^9。"
SOL = """
r, c = map(int, input().split())
g = [list(map(int, input().split())) for _ in range(r)]
row = [max(a) for a in g]
col = [max(a) for a in zip(*g)]
# 非空的格子至少留 1 個；每列、每行再各補一疊到最高高度
keep = sum(x > 0 for a in g for x in a)
keep += sum(h - 1 for h in row + col if h)
# 高度相同的列與行可以共用一疊，用二分圖匹配找最多能共用幾對 (不同高度互不影響)
owner = [-1] * c


def find(i, seen):
    for j in range(c):
        if g[i][j] and row[i] == col[j] and j not in seen:
            seen.add(j)
            if owner[j] < 0 or find(owner[j], seen):
                owner[j] = i
                return True
    return False


for i in range(r):
    if row[i] and find(i, set()):
        keep -= row[i] - 1
print(sum(map(sum, g)) - keep)
"""
FIXED = [
    "3 4\n3 1 0 2\n2 3 1 0\n0 2 2 4\n",
    "1 1\n0\n",
    "2 2\n5 5\n5 5\n",
    "1 5\n4 1 7 0 7\n",
    "3 3\n6 0 6\n0 6 0\n6 0 2\n",
]


def gen(r, big):
    if big:
        h, w = r.randint(36, 40), r.randint(36, 40)
        # 每列、每行的最高值取自少數幾種高度，才會有大量可以共用的組合
        top = [r.randint(5 * 10 ** 8, 10 ** 9) for _ in range(r.choice([2, 5]))]
        p, q = r.choice([(0.05, 0.6), (0.1, 0.3)])
        g = [[r.choice(top) if r.random() < p else 0 if r.random() < q else r.randint(1, 10 ** 6)
              for _ in range(w)] for _ in range(h)]
    else:
        h, w = r.choice([(1, 1), (1, 4), (2, 2), (2, 3), (3, 2), (3, 3), (3, 3), (3, 3), (2, 4)])
        top = r.randint(2, 4)
        g = [[r.randint(1, top) for _ in range(w)] for _ in range(h)]
        cells = [(i, j) for i in range(h) for j in range(w)]
        for i, j in r.sample(cells, max(h * w - 6, r.randint(0, h * w // 2))):
            g[i][j] = 0
    return f"{h} {w}\n" + "".join(" ".join(map(str, a)) + "\n" for a in g)


N_BIG = 2


def brute(s):
    # 枚舉所有非空格子留下的高度，直接比對三種資訊
    from itertools import product
    h, w, *v = map(int, s.split())

    def view(a):
        return [max(a[i * w:i * w + w]) for i in range(h)] + [max(a[j::w]) for j in range(w)]

    want, best = view(v), sum(v)
    used = [i for i in range(h * w) if v[i]]
    for hs in product(range(1, max(v) + 1), repeat=len(used)):
        if sum(hs) < best:
            a = [0] * (h * w)
            for i, x in zip(used, hs):
                a[i] = x
            if view(a) == want:
                best = sum(hs)
    return str(sum(v) - best)
