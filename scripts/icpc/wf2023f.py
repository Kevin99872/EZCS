EN = "Tilting Tiles"
TITLE = "傾斜盤面的彩色方塊"
DIFF = 3
STORY = """h × w 的盤面上，有些格子放著一個彩色方塊，其餘是空格。
每一步可以把盤面往上、下、左、右其中一個方向傾斜，所有方塊會同時往那個方向滑動，直到碰到盤面邊界或被其他方塊擋住為止。
同色的方塊沒有分別。

給定起始盤面和 q 個目標盤面，請分別判斷：從起始盤面開始，經過若干步 (可以是 0 步) 之後，能不能變成該目標盤面。"""
INP = """第一行三個整數 h、w、q。
接下來 h 行是起始盤面，每行 w 個字元：. 表示空格，小寫字母表示該顏色的方塊。
再接下來是 q 個目標盤面，每個 h 行，格式相同，盤面之間沒有空行。"""
OUT = "共 q 行，依序對每個目標盤面輸出 yes 或 no。每個目標都是從起始盤面重新開始，彼此獨立。"
LIM = "1 ≤ h, w ≤ 50；1 ≤ q ≤ 5。"
SOL = """
from math import gcd

h, w, q = map(int, input().split())
start = "".join(input().strip() for _ in range(h))
goals = ["".join(input().strip() for _ in range(h)) for _ in range(q)]

# 每個方向的滑動線：由要貼齊的那一端開始列出格子
rows = [[i * w + j for j in range(w)] for i in range(h)]
cols = [[i * w + j for i in range(h)] for j in range(w)]
LINES = {"L": rows, "R": [x[::-1] for x in rows], "U": cols, "D": [x[::-1] for x in cols]}
OPP = {"L": "R", "R": "L", "U": "D", "D": "U"}


def tilt(cells, way):
    # cells[格子] = 方塊編號，-1 表示空格
    res = [-1] * (h * w)
    for line in LINES[way]:
        for to, x in zip(line, [cells[c] for c in line if cells[c] >= 0]):
            res[to] = x
    return res


def show(cells):
    return "".join("." if x < 0 else start[x] for x in cells)


def solvable(cycles, goal, spots):
    # 找 t，使每個輪換 (循環) 轉 t 次後都符合目標：各循環得到一條同餘式，再合併
    r, m = 0, 1
    for cyc in cycles:
        a = "".join(start[x] for x in cyc)
        b = "".join(goal[spots[x]] for x in cyc)
        t = (b + b).find(a)
        if t < 0:
            return False
        p = (a + a).find(a, 1)
        g = gcd(m, p)
        if (t - r) % g:
            return False
        if p > g:
            r += m * ((t - r) // g * pow(m // g, -1, p // g) % (p // g))
        m = m // g * p
        r %= m
    return True


ids = [i if ch != "." else -1 for i, ch in enumerate(start)]
seen = {start}
orbits = []
for a in "LRUD":
    one = tilt(ids, a)
    seen.add(show(one))
    for b in ("UD" if a in "LR" else "LR"):
        # 傾斜兩個垂直方向後，方塊會集中在一個角落，之後只剩下繞圈這種有意義的走法
        s0 = tilt(one, b)
        phases = [s0]
        for way in (OPP[a], OPP[b], a, b):
            phases.append(tilt(phases[-1], way))
        last = phases.pop()
        # 位置 c 的方塊繞完一圈後會到哪裡，用方塊編號表示位置
        goes = [-1] * (h * w)
        for x, y in zip(last, s0):
            if x >= 0:
                goes[x] = y         # x 會走到 y 原本的位置
        done = [False] * (h * w)
        cycles = []
        for x in s0:
            if x >= 0 and not done[x]:
                cyc = []
                while not done[x]:
                    done[x] = True
                    cyc.append(x)
                    x = goes[x]
                cycles.append(cyc)
        for ph in phases:
            spots = [-1] * (h * w)
            for c, x in enumerate(ph):
                if x >= 0:
                    spots[x] = c
            orbits.append((cycles, [x >= 0 for x in ph], spots))

for goal in goals:
    ok = goal in seen
    if not ok and sorted(goal) == sorted(start):
        mask = [ch != "." for ch in goal]
        ok = any(mask == shape and solvable(cycles, goal, spots) for cycles, shape, spots in orbits)
    print("yes" if ok else "no")
"""
FIXED = [
    "3 3 3\nab.\n..c\n.b.\n...\n..a\ncbb\nba.\nb..\nc..\nbab\n..c\n...\n",
    "1 4 3\n.a.b\n.a.b\nab..\n.ab.\n",
    "2 2 2\nxy\nyx\nxy\nyx\nyx\nxy\n",
]
N_BIG = 2


def _tilt(g, way):
    if way in "UD":
        return ["".join(x) for x in zip(*_tilt(["".join(x) for x in zip(*g)], "L" if way == "U" else "R"))]
    w = len(g[0])
    return [x.replace(".", "").ljust(w, ".") if way == "L" else x.replace(".", "").rjust(w, ".") for x in g]


def gen(r, big):
    h, w, q = (50, 50, 5) if big else (r.randint(1, 4), r.randint(1, 4), r.randint(3, 5))
    kinds = "abcdefghijklmnopqrstuvwxyz"[:r.choice([2, 26] if big else [1, 2, 3, 8])]
    fill = r.choice([0.3, 0.6, 0.9])
    g = ["".join(r.choice(kinds) if r.random() < fill else "." for _ in range(w)) for _ in range(h)]
    out = [f"{h} {w} {q}"] + g
    for _ in range(q):
        t = g
        for _ in range(r.randint(100, 400) if big else r.randint(0, 12)):
            t = _tilt(t, r.choice("LRUD"))
        if r.random() < 0.5:        # 交換兩格，多半會變成到不了的盤面
            c = list("".join(t))
            tiles = [i for i in range(h * w) if c[i] != "."] if r.random() < 0.8 else range(h * w)
            if len(tiles) > 1:
                i, j = r.sample(tiles, 2)
                c[i], c[j] = c[j], c[i]
            t = ["".join(c[i * w:i * w + w]) for i in range(h)]
        out += t
    return "\n".join(out) + "\n"


def brute(s):
    # 對盤面直接做廣度優先搜尋
    d = s.split()
    h, w, q = map(int, d[:3])
    g = tuple(d[3:3 + h])
    seen, todo = {g}, [g]
    for t in todo:
        for way in "LRUD":
            u = tuple(_tilt(list(t), way))
            if u not in seen:
                seen.add(u)
                todo.append(u)
    return "\n".join("yes" if tuple(d[3 + h * (i + 1):3 + h * (i + 2)]) in seen else "no" for i in range(q))
