EN = "Bee Breeding"
TITLE = "螺旋編號的蜂巢距離"
DIFF = 2
STORY = """平面上鋪滿正六邊形的格子，每格有 6 個相鄰的格子，方向分別是：上、右上、右下、下、左下、左上。
任選一格編號為 1，其他格子由內往外一圈一圈編號。第 k 圈 (k = 1, 2, 3, ...) 有 6k 格，從前一圈的最後一格 (第 1 圈則從 1 號格) 開始，依序這樣走，每走一步就把到達的格子編上下一個號碼：
往下 1 步、往左下 k-1 步、往左上 k 步、往上 k 步、往右上 k 步、往右下 k 步、往下 k 步。
例如 2 號在 1 號的下方，3 到 7 號依序在 1 號的左下、左上、上、右上、右下；8 號在 7 號的下方，9 號在 2 號的下方。
每次可以移動到相鄰的格子，求從 D 號格走到 E 號格最少要移動幾次。"""
INP = "一行兩個整數 D、E。"
OUT = "輸出最少的移動次數。"
LIM = "1 ≤ D, E ≤ 10000；D 與 E 可以相同。"
SOL = """
D, E = map(int, input().split())
# 斜座標：下 (0,1)、左下 (-1,1)、左上 (-1,0)、上 (0,-1)、右上 (1,-1)、右下 (1,0)
pos = [None, (0, 0)]
x = y = 0
k = 0
while len(pos) <= max(D, E):
    k += 1
    for dx, dy, steps in ((0, 1, 1), (-1, 1, k - 1), (-1, 0, k), (0, -1, k), (1, -1, k), (1, 0, k), (0, 1, k)):
        for _ in range(steps):
            x += dx
            y += dy
            pos.append((x, y))
dx = pos[D][0] - pos[E][0]
dy = pos[D][1] - pos[E][1]
print(max(abs(dx), abs(dy), abs(dx + dy)))
"""
FIXED = ["9 5\n", "6 6\n", "1 10000\n", "12 18\n", "8 21\n"]
N_BIG = 2


def gen(r, big):
    top = 10000 if big else r.choice([7, 19, 40, 90])
    return f"{r.randint(1, top)} {r.randint(1, top)}\n"


def brute(s):
    # 用另一種座標 (每格欄距 1、上下相鄰差 2) 建圖後做廣度優先搜尋
    a, b = map(int, s.split())
    dirs = {"D": (0, -2), "DL": (-1, -1), "UL": (-1, 1), "U": (0, 2), "UR": (1, 1), "DR": (1, -1)}
    cells = [(0, 0)]
    k = 1
    while len(cells) < max(a, b):
        path = ["D"] + ["DL"] * (k - 1)
        for d in ("UL", "U", "UR", "DR", "D"):
            path += [d] * k
        for d in path:
            cells.append((cells[-1][0] + dirs[d][0], cells[-1][1] + dirs[d][1]))
        k += 1
    start, goal = cells[a - 1], cells[b - 1]
    seen, layer, step = {start}, [start], 0
    while goal not in seen:
        step += 1
        nxt = []
        for x, y in layer:
            for u, v in dirs.values():
                c = (x + u, y + v)
                if c not in seen:
                    seen.add(c)
                    nxt.append(c)
        layer = nxt
    return str(step)
