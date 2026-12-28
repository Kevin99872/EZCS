EN = "Posterize"
TITLE = "減少色階的最小誤差"
DIFF = 2
STORY = """一張灰階圖裡出現 d 種不同的亮度，已知每種亮度 r 各有 p 個像素。
現在只能保留 k 種亮度，這 k 個值可以是 0 到 255 之間的任何整數，不一定要是圖中原本有的。每個像素都改成保留值之中最接近自己的那一個。
一個像素的誤差是改變前後亮度差的平方。請適當選擇 k 個保留值，讓所有像素的誤差總和最小，並求出這個最小值。"""
INP = """第一行兩個整數 d、k。
接下來 d 行，每行兩個整數 r、p，依 r 由小到大排列，r 不會重複。"""
OUT = "輸出最小的誤差總和。"
LIM = "1 ≤ k ≤ d ≤ 100；0 ≤ r ≤ 255；1 ≤ p ≤ 2^26。"
SOL = """
d, k = map(int, input().split())
cnt, s1, s2 = [0], [0], [0]            # 個數、總和、平方和的前綴和
for _ in range(d):
    r, p = map(int, input().split())
    cnt.append(cnt[-1] + p)
    s1.append(s1[-1] + r * p)
    s2.append(s2[-1] + r * r * p)


# 第 i 到第 j-1 種亮度共用一個值時的誤差，最佳值是平均數四捨五入
def cost(i, j):
    n, a, b = cnt[j] - cnt[i], s1[j] - s1[i], s2[j] - s2[i]
    v = (2 * a + n) // (2 * n)
    return b - 2 * v * a + v * v * n


c = [[cost(i, j) for i in range(j)] for j in range(d + 1)]
best = [0] + [c[j][0] for j in range(1, d + 1)]
for _ in range(k - 1):
    best = [0] + [min(best[i] + c[j][i] for i in range(j)) for j in range(1, d + 1)]
print(best[d])
"""
FIXED = [
    "4 2\n10 3\n12 1\n40 2\n45 2\n",
    "1 1\n255 9\n",
    "3 1\n0 1\n1 1\n255 1\n",
    "3 3\n7 5\n8 67108864\n9 1\n",
]


def gen(r, big):
    d = r.randint(95, 100) if big else r.randint(1, 6)
    k = r.randint(2, d // 2) if big else r.randint(1, min(d, 3))
    rs = sorted(r.sample(range(256 if big else 10), d))
    most = 2 ** 26 if big else r.choice([2, 20])
    return f"{d} {k}\n" + "".join(f"{x} {r.randint(1, most)}\n" for x in rs)


N_BIG = 2


def brute(s):
    # 枚舉所有 k 個保留值 (小測資的亮度都不超過 9，用到更大的值不會更好)
    from itertools import combinations
    v = list(map(int, s.split()))
    k, px = v[1], list(zip(v[2::2], v[3::2]))
    lo, hi = min(x for x, _ in px), max(x for x, _ in px)
    if hi - lo > 40:                       # 手寫測資範圍較大時 k 都是 1
        assert k == 1
    vals = range(lo, max(hi, lo + k - 1) + 1)
    return str(min(sum(p * min((x - a) ** 2 for a in pick) for x, p in px) for pick in combinations(vals, k)))
