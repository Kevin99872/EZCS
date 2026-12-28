EN = "Golygons"
TITLE = "逐段加長的轉彎路線"
DIFF = 2
STORY = """在無限大的方格路網上，從 (0, 0) 出發，走 n 段直線：第 1 段走 1 格，第 2 段走 2 格，……，第 n 段走 n 格。
方向有四種：n 使 y 加 1，s 使 y 減 1，e 使 x 加 1，w 使 x 減 1。第一段方向任意；之後每一段開始前都必須左轉或右轉 90 度，不能直走也不能回頭。

有 k 個路口被封閉，路線不能經過或停在這些路口。路線可以和自己交叉或重疊，也可以中途經過 (0, 0)，但走完第 n 段時必須剛好回到 (0, 0)。
請找出所有可行的路線。每條路線寫成長度 n 的字串，第 i 個字元是第 i 段的方向。"""
INP = """第一行兩個整數 n、k。
接下來 k 行，每行兩個整數 x y，為被封閉的路口。這些路口都不相同，也不會是 (0, 0)。"""
OUT = """第一行輸出可行路線的數量。
接下來依字典順序 (e < n < s < w) 每行輸出一條路線；數量是 0 時只輸出第一行。"""
LIM = "1 ≤ n ≤ 20；0 ≤ k ≤ 50；-200 ≤ x, y ≤ 200。"
SOL = """
from itertools import product

n, k = map(int, input().split())
bad = {tuple(map(int, input().split())) for _ in range(k)}

def balanced(lengths):
    # 同一軸上的各段加上正負號後總和必須是 0
    for signs in product((1, -1), repeat=len(lengths)):
        if sum(a * b for a, b in zip(signs, lengths)) == 0:
            yield signs

def clear(steps):
    x = y = 0
    for i, (dx, dy) in enumerate(steps):
        for _ in range(i + 1):
            x += dx
            y += dy
            if (x, y) in bad:
                return False
    return True

odd = list(balanced(range(1, n + 1, 2)))
even = list(balanced(range(2, n + 1, 2)))
name = {(1, 0): "e", (-1, 0): "w", (0, 1): "n", (0, -1): "s"}
ans = []
for a in odd:
    for b in even:
        signs = [0] * n
        signs[::2] = a
        signs[1::2] = b
        for first in (0, 1):
            steps = [(v, 0) if i % 2 == first else (0, v) for i, v in enumerate(signs)]
            if clear(steps):
                ans.append("".join(name[t] for t in steps))
print(len(ans))
for t in sorted(ans):
    print(t)
"""
FIXED = [
    "7 2\n1 0\n0 -2\n",
    "8 0\n",
    "9 1\n5 5\n",
    "16 4\n5 5\n-7 2\n0 9\n3 -4\n",
    "20 0\n",
]


def gen(r, big):
    n = 16 if big else r.choice([1, 3, 5, 6, 7, 7, 7, 7, 8, 8, 8, 8])
    k = r.randint(5, 12) if big else r.choice([0, 1, 1, 2, 2, 3, 4, 6])
    size = 30 if big else 5
    cells = [(x, y) for x in range(-size, size + 1) for y in range(-size, size + 1) if (x, y) != (0, 0)]
    if big:
        cells = [c for c in cells if abs(c[0]) + abs(c[1]) > 6]
    return "\n".join([f"{n} {k}"] + [f"{x} {y}" for x, y in r.sample(cells, k)]) + "\n"


def brute(s):
    # 一格一格走，試遍所有轉彎方式
    v = list(map(int, s.split()))
    n, bad = v[0], set(zip(v[2::2], v[3::2]))
    move, res = {"e": (1, 0), "n": (0, 1), "s": (0, -1), "w": (-1, 0)}, []

    def go(x, y, path):
        if len(path) == n:
            if x == y == 0:
                res.append(path)
            return
        if len(path) >= 9 and (abs(x) + abs(y) > sum(range(len(path) + 1, n + 1)) or sum(range(n + 1)) % 2):
            return
        for c in "ensw":
            if path and (c in "ew") == (path[-1] in "ew"):
                continue
            p, q = x, y
            for _ in range(len(path) + 1):
                p, q = p + move[c][0], q + move[c][1]
                if (p, q) in bad:
                    break
            else:
                go(p, q, path + c)

    go(0, 0, "")
    return "\n".join([str(len(res))] + res)
