EN = "Sharing Chocolate"
TITLE = "分巧克力"
DIFF = 3
STORY = """一片巧克力由 x × y 個小方格組成。每次可以選一塊長方形的巧克力，沿著格線橫向或直向折斷，變成兩塊較小的長方形，之後可以繼續折其中任何一塊。
有 n 位朋友，每人要拿到剛好一塊長方形，而且第 i 位的那一塊必須剛好有 p_i 個小方格，形狀不限。整片巧克力要全部分完，不能有剩。
現在有 Q 種不同尺寸的巧克力可以選，請對每一種尺寸分別判斷能不能滿足所有朋友。"""
INP = """第一行兩個整數 n、Q。
第二行 n 個正整數 p_1 到 p_n。
接下來 Q 行，每行兩個整數 x y，代表一種尺寸。"""
OUT = "共 Q 行，依序對每一種尺寸輸出 Yes 或 No。"
LIM = "1 ≤ n ≤ 10；1 ≤ Q ≤ 8；1 ≤ x, y ≤ 100；1 ≤ p_i ≤ 10000。"
SOL = """
import sys
from functools import lru_cache
sys.setrecursionlimit(10000)
n, Q = map(int, input().split())
part = list(map(int, input().split()))
size = [0] * (1 << n)
for mask in range(1, 1 << n):
    low = mask & -mask
    size[mask] = size[mask ^ low] + part[low.bit_length() - 1]


@lru_cache(None)
def can(mask, w):
    # 一邊長為 w、面積剛好是 size[mask] 的巧克力，能不能分給 mask 裡的朋友
    if mask & (mask - 1) == 0:
        return True
    h = size[mask] // w
    low = mask & -mask
    sub = (mask - 1) & mask
    while sub:
        if sub & low:                  # 固定第一位朋友在其中一邊，避免重複
            rest = mask ^ sub
            for side in {w, h}:
                if size[sub] % side == 0:
                    a, b = size[sub] // side, size[rest] // side
                    if can(sub, min(side, a)) and can(rest, min(side, b)):
                        return True
        sub = (sub - 1) & mask
    return False


for _ in range(Q):
    x, y = map(int, input().split())
    full = (1 << n) - 1
    print("Yes" if size[full] == x * y and can(full, min(x, y)) else "No")
"""
FIXED = [
    "3 3\n4 3 5\n3 4\n2 6\n12 1\n",
    "1 2\n9\n3 3\n2 4\n",
    "5 2\n2 2 2 2 1\n3 3\n9 1\n",
]
N_BIG = 3


def _break(r, x, y, n):
    """從 x × y 隨機折成 n 塊，回傳各塊的面積"""
    bars = [(x, y)]
    while len(bars) < n:
        i = r.randrange(len(bars))
        a, b = bars[i]
        if a * b == 1:
            continue
        if b == 1 or (a > 1 and r.random() < 0.5):
            a, b = b, a
        k = r.randint(1, b - 1)
        bars[i] = (a, k)
        bars.append((a, b - k))
    return [a * b for a, b in bars]


def gen(r, big):
    if big:
        area, n = r.choice([3600, 5040, 2520, 7200]), 10
    else:
        area = r.choice([4, 6, 8, 9, 12, 12, 16, 18, 24])
        n = r.randint(1, min(area, 5))
    top = 100 if big else 24
    shapes = [(a, area // a) for a in range(1, top + 1) if area % a == 0 and area // a <= top]
    if r.random() < 0.7:
        part = _break(r, *r.choice(shapes), n)
    else:                                      # 隨便切成總和相同的 n 份
        cut = sorted(r.sample(range(1, area), n - 1))
        part = [b - a for a, b in zip([0] + cut, cut + [area])]
    r.shuffle(part)
    ask = r.sample(shapes, r.randint(1, min(len(shapes), 8 if big else 5)))
    if not big and r.random() < 0.2:
        ask.append((r.randint(1, 5), r.randint(1, 5)))
    if big:
        ask = r.sample(shapes, min(len(shapes), 8))
    return f"{n} {len(ask)}\n{' '.join(map(str, part))}\n" + "".join(f"{a} {b}\n" for a, b in ask)


_memo = {}


def _ways(x, y, k):
    """x × y 用任意折法折成剛好 k 塊時，所有可能的面積組合"""
    if x > y:
        x, y = y, x
    if (x, y, k) not in _memo:
        res = {(x * y,)} if k == 1 else set()
        if 1 < k <= x * y:
            halves = [((i, y), (x - i, y)) for i in range(1, x)] + [((x, i), (x, y - i)) for i in range(1, y)]
            for a, b in halves:
                for j in range(1, k):
                    for p in _ways(*a, j):
                        for q in _ways(*b, k - j):
                            res.add(tuple(sorted(p + q)))
        _memo[x, y, k] = res
    return _memo[x, y, k]


def brute(s):
    rows = [tuple(map(int, line.split())) for line in s.strip().split("\n")]
    want = tuple(sorted(rows[1]))
    return "\n".join("Yes" if want in _ways(x, y, len(want)) else "No" for x, y in rows[2:])
