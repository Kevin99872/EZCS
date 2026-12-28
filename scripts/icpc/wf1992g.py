EN = "Urban Elevations"
TITLE = "從南面看得到的大樓"
DIFF = 2
STORY = """平面上有 n 棟長方體大樓，編號 1 到 n，底面的邊都平行座標軸。x 軸正向是東，y 軸正向是北。
從正南方極遠處往北看 (正投影)，南邊的大樓會擋住北邊的大樓。看不到大樓的側面，只看得到每棟大樓朝南的長方形牆面。

如果一棟大樓的南面牆，至少有一塊面積大於 0 的部分沒有被南邊的大樓擋住，它就是看得到的。
注意：高度相同時，北邊那棟在重疊的範圍內會完全被擋住；幾棟較小的大樓也可能合起來擋住一棟大樓。請列出所有看得到的大樓。"""
INP = """第一行一個整數 n。
接下來 n 行，每行五個整數 x y w d h：(x, y) 是底面西南角的座標，w 是東西向寬度，d 是南北向深度，h 是高度。
大樓的底面不會重疊，但可以相鄰。"""
OUT = "輸出一行，列出看得到的大樓編號，以一個空白分隔。順序依西南角的 x 由小到大；x 相同時依 y 由小到大。"
LIM = "1 ≤ n ≤ 100；0 ≤ x, y ≤ 1000；1 ≤ w, d, h ≤ 1000。"
SOL = """
n = int(input())
b = []
for i in range(n):
    x, y, w, d, h = map(int, input().split())
    b.append((x, y, x + w, h, i + 1))
b.sort()
xs = sorted({t[0] for t in b} | {t[2] for t in b})
seen = set()
for left, right in zip(xs, xs[1:]):
    # 這個區間內每棟大樓都是整段涵蓋或完全沒有
    top = 0
    for x, y, e, h, i in sorted(b, key=lambda t: t[1]):
        if x <= left and right <= e and h > top:
            top = h
            seen.add(i)
print(*(t[4] for t in b if t[4] in seen))
"""
FIXED = [
    "4\n4 0 3 2 5\n0 1 4 2 3\n2 5 4 1 3\n2 8 5 2 4\n",
    "3\n0 0 5 5 7\n0 5 5 5 7\n0 10 6 1 1\n",
    "1\n1000 1000 1 1 1\n",
]
N_BIG = 3


def gen(r, big):
    n = 100 if big else r.randint(1, 7)
    size, top, hi = (1000, 220, 1000) if big else (7, 4, 4)
    b, tries = [], 0
    while len(b) < n and tries < 20000:
        tries += 1
        x, y = r.randint(0, size), r.randint(0, size)
        w, d = r.randint(1, top), r.randint(1, max(1, top // 3))
        if all(x + w <= p or p + pw <= x or y + d <= q or q + qd <= y for p, q, pw, qd, _ in b):
            b.append((x, y, w, d, r.randint(1, hi)))
    return "\n".join([str(len(b))] + [" ".join(map(str, t)) for t in b]) + "\n"


def brute(s):
    # 把南面投影切成單位方格，逐格找最南邊的大樓
    v = list(map(int, s.split()))
    b = [v[i:i + 5] for i in range(1, len(v), 5)]
    seen = set()
    for x in range(max(t[0] + t[2] for t in b)):
        for z in range(max(t[4] for t in b)):
            hit = [(t[1], i) for i, t in enumerate(b) if t[0] <= x < t[0] + t[2] and z < t[4]]
            if hit:
                seen.add(min(hit)[1])
    return " ".join(str(i + 1) for i in sorted(seen, key=lambda i: b[i][:2]))
