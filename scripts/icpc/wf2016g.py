EN = "Oil"
TITLE = "一口油井的最大產量"
DIFF = 3
STORY = """平面上有 n 條水平線段，每條代表一層油，油量等於線段的長度。
請畫一條不水平的直線 (可以垂直，也可以斜向任何角度，兩端無限延伸)，取得所有和它相交的線段的油量。只碰到線段的端點也算相交。
請求出一條直線最多可以取得多少油量。"""
INP = """第一行一個整數 n。
接下來 n 行，每行三個整數 x0、x1、y，代表端點為 (x0, y) 和 (x1, y) 的線段。x0 不一定小於 x1，兩者也可能相等，這時油量是 0。
任兩條線段都不相交，也不會碰在一起。"""
OUT = "輸出最大油量。"
LIM = "1 ≤ n ≤ 250；-1000000 ≤ x0, x1 ≤ 1000000；1 ≤ y ≤ 1000000。"
SOL = """
n = int(input())
seg = []
for _ in range(n):
    a, b, y = map(int, input().split())
    seg.append((min(a, b), max(a, b), y))
best = 0
# 最佳直線可以往左平移到碰到某條線段的左端點，因此枚舉左端點當作旋轉中心
for px, q, py in seg:
    ev = []
    for a, b, y in seg:
        if y != py and a != b:
            s, t = (a - px) / (y - py), (b - px) / (y - py)   # 每上升 1 單位的水平位移
            if s > t:
                s, t = t, s
            ev.append((s, a - b))                             # 負值代表進入，同位置時先處理
            ev.append((t, b - a))
    ev.sort()
    now = q - px
    best = max(best, now)
    for _, w in ev:
        now -= w
        if now > best:
            best = now
print(best)
"""
FIXED = [
    "4\n0 6 3\n9 12 6\n20 15 9\n2 5 12\n",
    "1\n-3 -10 5\n",
    "3\n0 4 7\n5 11 7\n12 14 7\n",
    "2\n3 3 1\n8 8 2\n",
    "3\n0 10 1\n10 20 2\n20 30 3\n",
]


def gen(r, big):
    n = r.randint(240, 250) if big else r.randint(1, 6)
    wide, high = (1000000, r.choice([60, 1000000])) if big else (r.choice([6, 15]), r.choice([3, 8]))
    lo = -wide if big else -(wide // 3)
    longest = r.choice([20000, 300000]) if big else wide
    seg, used = [], {}
    while len(seg) < n:
        y = r.randint(1, high)
        a = r.randint(lo, wide)
        b = max(lo, min(wide, a + r.randint(-longest, longest)))
        p, q = min(a, b), max(a, b)
        if all(q < c or d < p for c, d in used.get(y, [])):
            used.setdefault(y, []).append((p, q))
            seg.append(f"{a} {b} {y}\n")
        elif not big and r.random() < 0.2:
            n = max(1, min(n, len(seg)))
    return f"{n}\n" + "".join(seg)


N_BIG = 3


def brute(s):
    # 枚舉通過任兩個不同高度端點的直線，用整數外積判斷相交
    v = list(map(int, s.split()))[1:]
    seg = [(v[i], v[i + 1], v[i + 2]) for i in range(0, len(v), 3)]
    best = max(abs(a - b) for a, b, _ in seg)
    ends = [(x, y) for a, b, y in seg for x in (a, b)]
    for x1, y1 in ends:
        for x2, y2 in ends:
            if y1 < y2:
                total = 0
                for a, b, y in seg:
                    f, g = ((x2 - x1) * (y - y1) - (y2 - y1) * (x - x1) for x in (a, b))
                    if f == 0 or g == 0 or (f > 0) != (g > 0):
                        total += abs(a - b)
                best = max(best, total)
    return str(best)
