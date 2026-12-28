EN = "The Domino Effect"
TITLE = "還原骨牌擺法"
DIFF = 2
STORY = """一套 n 點骨牌包含所有數字對 (a, b)，0 ≤ a ≤ b ≤ n，每種恰好一張。
把骨牌依 a 由小到大、a 相同時依 b 由小到大排好，從 1 開始編號，例如 n = 6 時 (0,0) 是 1 號、(0,6) 是 7 號、(1,1) 是 8 號、(6,6) 是 28 號。

整套骨牌剛好鋪滿一個 n+1 列、n+2 行的方格，每張橫放或直放，蓋住相鄰的兩格，兩格各顯示骨牌的一個數字 (可以任意旋轉)。
已知每一格顯示的數字，請找出所有可能的擺法。一種擺法用一張「編號圖」表示，也就是把每格換成蓋住它的骨牌編號。
請輸出擺法總數，以及字典順序最小的編號圖 (由上到下、由左到右逐格比較，第一個不同的格子編號較小者為小)。"""
INP = """第一行一個整數 n。
接下來 n+1 行，每行 n+2 個 0 到 n 的整數，為每格顯示的數字。保證至少有一種擺法。"""
OUT = """第一行輸出擺法總數。
接下來 n+1 行，每行 n+2 個整數，以一個空白分隔，為字典順序最小的編號圖。"""
LIM = "1 ≤ n ≤ 6。"
SOL = """
n = int(input())
R, C = n + 1, n + 2
g = [list(map(int, input().split())) for _ in range(R)]
bone = {}
for a in range(n + 1):
    for b in range(a, n + 1):
        bone[a, b] = bone[b, a] = len(set(bone.values())) + 1
m = [[0] * C for _ in range(R)]
used = [False] * (len(bone) + 1)
count = 0
best = None

def solve(p):
    global count, best
    while p < R * C and m[p // C][p % C]:
        p += 1
    if p == R * C:
        count += 1
        if best is None or m < best:
            best = [row[:] for row in m]
        return
    y, x = divmod(p, C)
    # 最前面的空格只能往右或往下配對
    for v, u in ((y, x + 1), (y + 1, x)):
        if v < R and u < C and not m[v][u]:
            k = bone[g[y][x], g[v][u]]
            if not used[k]:
                used[k] = True
                m[y][x] = m[v][u] = k
                solve(p + 1)
                m[y][x] = m[v][u] = 0
                used[k] = False

solve(0)
print(count)
for row in best:
    print(*row)
"""
FIXED = [
    "2\n0 1 1 1\n0 0 2 2\n2 0 1 2\n",
    "1\n0 0 1\n0 1 1\n",
    "1\n1 1 0\n0 1 0\n",
]
N_BIG = 3


def gen(r, big):
    n = 6 if big else r.randint(1, 3)
    R, C = n + 1, n + 2
    bones = [(a, b) for a in range(n + 1) for b in range(a, n + 1)]
    r.shuffle(bones)
    g = [[None] * C for _ in range(R)]

    def fill():
        free = [(y, x) for y in range(R) for x in range(C) if g[y][x] is None]
        if not free:
            return True
        y, x = free[0]
        a, b = bones[len(free) // 2 - 1]
        if r.random() < 0.5:
            a, b = b, a
        opts = [(y, x + 1), (y + 1, x)]
        r.shuffle(opts)
        for v, u in opts:
            if v < R and u < C and g[v][u] is None:
                g[y][x], g[v][u] = a, b
                if fill():
                    return True
                g[y][x] = g[v][u] = None
        return False

    fill()
    return f"{n}\n" + "\n".join(" ".join(map(str, row)) for row in g) + "\n"


_tilings = {}


def _all_tilings(R, C):
    # 不看數字，列出方格的所有鋪法
    if (R, C) not in _tilings:
        done, todo = [], [()]
        while todo:
            t = todo.pop()
            covered = {c for d in t for c in d}
            free = [(y, x) for y in range(R) for x in range(C) if (y, x) not in covered]
            if not free:
                done.append(t)
                continue
            y, x = free[0]
            for c in ((y, x + 1), (y + 1, x)):
                if c in free:
                    todo.append(t + (((y, x), c),))
        _tilings[R, C] = done
    return _tilings[R, C]


def brute(s):
    v = list(map(int, s.split()))
    n, R, C = v[0], v[0] + 1, v[0] + 2
    order = [(a, b) for a in range(n + 1) for b in range(a, n + 1)]
    maps = []
    for t in _all_tilings(R, C):
        ids = [order.index(tuple(sorted(v[1 + y * C + x] for y, x in d))) + 1 for d in t]
        if len(set(ids)) == len(ids):
            m = [0] * (R * C)
            for d, k in zip(t, ids):
                for y, x in d:
                    m[y * C + x] = k
            maps.append(m)
    b = min(maps)
    return "\n".join([str(len(maps))] + [" ".join(map(str, b[i * C:i * C + C])) for i in range(R)])
