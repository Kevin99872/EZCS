EN = "Buggy Rover"
TITLE = "探測車的方向順序"
DIFF = 2
STORY = """探測車在 r × c 的格子地圖上移動，地圖上有平地和岩石，北方是地圖的上方。
探測車內部有一個「方向順序」，是 N (北)、E (東)、S (南)、W (西) 四個方向的一種排列。
每走一步時，它會依照這個順序，選擇第一個「不會走出地圖、也不會撞上岩石」的方向，往那個方向走一格。

在任意兩步之間，方向順序可能會被宇宙射線改成另一種排列；第一步之前的方向順序則可以是任何一種。
已知探測車實際走過的路線，請求出方向順序最少被改變過幾次。"""
INP = """第一行兩個整數 r、c。
接下來 r 行，每行 c 個字元：# 是岩石，. 是平地，S 是起點 (也是平地，剛好一個)。
最後一行是一個由 N、E、S、W 組成的字串，依序表示每一步走的方向。保證每一步都走到平地。"""
OUT = "輸出方向順序最少改變的次數。"
LIM = "1 ≤ r, c ≤ 100；移動字串長度 1 到 9000。"
SOL = """
from itertools import permutations

r, c = map(int, input().split())
grid = [input().strip() for _ in range(r)]
path = input().strip()
STEP = {"N": (-1, 0), "E": (0, 1), "S": (1, 0), "W": (0, -1)}
orders = list(permutations("NESW"))

# fits[(可走的方向, 實際方向)] = 會做出這個選擇的所有方向順序
fits = {}
for i in range(1, 16):
    can = "".join(d for k, d in enumerate("NESW") if i >> k & 1)
    for o in orders:
        go = next(d for d in o if d in can)
        fits.setdefault((can, go), set()).add(o)

for y in range(r):
    if "S" in grid[y]:
        x = grid[y].index("S")
        break
alive = set(orders)
changes = 0
for go in path:
    can = ""
    for d in "NESW":
        a, b = y + STEP[d][0], x + STEP[d][1]
        if 0 <= a < r and 0 <= b < c and grid[a][b] != "#":
            can += d
    ok = fits[can, go]
    alive &= ok
    if not alive:                   # 拖到完全沒有順序能解釋時才改變，次數最少
        changes += 1
        alive = set(ok)
    y += STEP[go][0]
    x += STEP[go][1]
print(changes)
"""
FIXED = [
    "3 4\n..#.\n.S..\n....\nEENSWSNE\n",
    "1 2\nS.\nEWEW\n",
    "2 2\nS.\n..\nSNSN\n",
]
N_BIG = 2


def gen(r, big):
    h, w = (100, 100) if big else (r.randint(1, 4), r.randint(2, 4))
    rock = r.choice([0.05, 0.25, 0.4])
    step = {"N": (-1, 0), "E": (0, 1), "S": (1, 0), "W": (0, -1)}
    while True:
        g = [["#" if r.random() < rock else "." for _ in range(w)] for _ in range(h)]
        y, x = r.randrange(h), r.randrange(w)
        g[y][x] = "S"
        if any(0 <= y + a < h and 0 <= x + b < w and g[y + a][x + b] != "#" for a, b in step.values()):
            break
    order, path = list("NESW"), ""
    r.shuffle(order)
    rate = r.choice([0.02, 0.3]) if big else r.choice([0.05, 0.3, 0.9])
    for _ in range(9000 if big else r.randint(1, 20)):
        if r.random() < rate:
            r.shuffle(order)
        for d in order:
            a, b = y + step[d][0], x + step[d][1]
            if 0 <= a < h and 0 <= b < w and g[a][b] != "#":
                path += d
                y, x = a, b
                break
    return "\n".join([f"{h} {w}"] + ["".join(row) for row in g] + [path]) + "\n"


def brute(s):
    # 對 24 種方向順序做動態規劃：best[順序] = 目前使用該順序時的最少改變次數
    from itertools import permutations
    lines = s.split("\n")
    h, w = map(int, lines[0].split())
    g = lines[1:h + 1]
    step = {"N": (-1, 0), "E": (0, 1), "S": (1, 0), "W": (0, -1)}
    y, x = next((i, j) for i in range(h) for j in range(w) if g[i][j] == "S")
    best = {o: 0 for o in permutations("NESW")}
    for go in lines[h + 1]:
        low, new = min(best.values()), {}
        for o in best:
            for d in o:
                a, b = y + step[d][0], x + step[d][1]
                if 0 <= a < h and 0 <= b < w and g[a][b] != "#":
                    break
            new[o] = min(best[o], low + 1) if d == go else 10 ** 9
        best = new
        y, x = y + step[go][0], x + step[go][1]
    return str(min(best.values()))
