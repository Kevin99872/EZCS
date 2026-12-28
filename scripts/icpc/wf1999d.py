EN = "The Fortified Forest"
TITLE = "砍樹圍籬笆"
DIFF = 2
STORY = """平面上有 n 棵樹，編號 1 到 n，樹的粗細忽略不計。第 i 棵樹在座標 (x, y)，價值是 v，砍下後的木材可以做成總長 l 的籬笆。
要砍掉其中一些樹，用砍下的木材做一圈封閉的籬笆，把所有沒砍的樹都圍在裡面 (樹可以剛好在籬笆上)。所需的最短長度就是剩下的樹的凸包周長：只剩一棵樹時是 0；剩下的樹都在同一直線上時，是最遠兩棵樹距離的 2 倍。木材總長大於或等於這個長度就算可行。
至少要留下一棵樹。請找出被砍的樹總價值最小的方案；總價值相同時選砍的棵數較少的；還是相同時，把被砍的編號由小到大排好，選字典序最小的 (從第一個不同的編號比較，較小者優先)。"""
INP = """第一行一個整數 n。
接下來 n 行，每行四個整數 x y v l。任兩棵樹的座標都不同。"""
OUT = """第一行輸出被砍的樹的總價值。
第二行由小到大輸出被砍的樹的編號，以空白分隔。(因為樹的座標都不同，一定至少要砍一棵。)"""
LIM = "2 ≤ n ≤ 12；-100 ≤ x, y ≤ 100；0 ≤ v, l ≤ 10000。"
SOL = """
from itertools import combinations
from math import dist

n = int(input())
trees = [tuple(map(int, input().split())) for _ in range(n)]
order = sorted(range(n), key=lambda i: trees[i][:2])

def half(points):
    h = []
    for p in points:
        while len(h) > 1 and ((h[-1][0] - h[-2][0]) * (p[1] - h[-2][1])
                              - (h[-1][1] - h[-2][1]) * (p[0] - h[-2][0])) <= 0:
            h.pop()
        h.append(p)
    return sum(dist(a, b) for a, b in zip(h, h[1:]))

plans = []
for size in range(1, n):
    for cut in combinations(range(n), size):
        plans.append((sum(trees[i][2] for i in cut), size, cut))
plans.sort()
for value, _, cut in plans:
    wood = sum(trees[i][3] for i in cut)
    keep = [trees[i][:2] for i in order if i not in cut]
    if wood + 1e-9 >= half(keep) + half(keep[::-1]):
        print(value)
        print(*(i + 1 for i in cut))
        break
"""
FIXED = [
    "4\n0 0 5 3\n3 0 6 12\n3 4 9 20\n10 10 4 2\n",
    "2\n0 0 7 0\n1 1 7 0\n",
    "4\n0 0 1 12\n3 0 9 1\n3 4 9 1\n0 4 9 1\n",
    "5\n0 0 9 0\n2 0 9 0\n6 0 9 0\n4 0 3 12\n9 9 3 11\n",
]


def gen(r, big):
    n = 12 if big else r.randint(2, 6)
    c = 100 if big else r.choice([1, 3, 6])
    n = min(n, (c + 1) ** 2)
    spots = set()
    while len(spots) < n:
        spots.add((r.randint(-c if big else 0, c), r.randint(-c if big else 0, c)))
    spots = sorted(spots)
    r.shuffle(spots)
    v, w = (10000, 90) if big else (r.choice([0, 2, 9]), r.choice([1, 4, 12, 20]))
    return "\n".join([str(n)] + [f"{x} {y} {r.randint(0, v)} {r.randint(0, w)}" for x, y in spots]) + "\n"


def brute(s):
    # 凸包周長改用定義計算：一條連線的同側有全部的點，才是邊界
    rows = [tuple(map(int, line.split())) for line in s.strip().split("\n")[1:]]
    n = len(rows)

    def around(pts):
        total = 0.0
        flat = all((b[0] - a[0]) * (c[1] - a[1]) == (b[1] - a[1]) * (c[0] - a[0]) for a in pts for b in pts for c in pts)
        if flat:
            return 2 * max(((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** 0.5 for a in pts for b in pts)
        for a in pts:
            for b in pts:
                if a == b:
                    continue
                ok = True
                for c in pts:
                    z = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
                    t = (c[0] - a[0]) * (b[0] - a[0]) + (c[1] - a[1]) * (b[1] - a[1])
                    if z < 0 or (z == 0 and not 0 <= t <= (b[0] - a[0]) ** 2 + (b[1] - a[1]) ** 2):
                        ok = False
                if ok:
                    total += ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2) ** 0.5
        return total

    best = None
    for mask in range(2 ** n - 1):
        cut = [i for i in range(n) if mask >> i & 1]
        stay = [rows[i][:2] for i in range(n) if not mask >> i & 1]
        if sum(rows[i][3] for i in cut) >= around(stay) - 1e-9:
            plan = (sum(rows[i][2] for i in cut), len(cut), [i + 1 for i in cut])
            if best is None or plan < best:
                best = plan
    return f"{best[0]}\n" + " ".join(map(str, best[2]))
