EN = "Waterworld"
TITLE = "球面星球的含水比例"
DIFF = 1
STORY = """有一顆完美球形的星球，把它的表面切成 n × m 塊來測量含水量：
沿著自轉軸的方向，從北極到南極的直線高度平均切成 n 段 (每一段的垂直高度相同，不是緯度間隔相同)；
再沿著經線把整圈 360 度平均切成 m 份。

已知每一塊表面積中水所占的百分比，請求出整顆星球表面的含水百分比，並以最簡分數表示。"""
INP = """第一行兩個整數 n、m。
接下來 n 行，每行 m 個整數。第 i 行第 j 個數是由北往南第 i 段、第 j 份經度的那一塊的含水百分比。"""
OUT = "輸出兩個整數 p q，表示答案是百分之 p/q，且 p/q 是最簡分數、q > 0。答案是整數時 q 為 1；答案是 0 時輸出 0 1。"
LIM = "2 ≤ n, m ≤ 70；每個百分比是 0 到 100 的整數。"
SOL = """
from math import gcd

n, m = map(int, input().split())
total = sum(sum(map(int, input().split())) for _ in range(n))
# 球面上高度相同的環帶面積都相同，所以每一塊的面積一樣大，直接取平均即可
g = gcd(total, n * m)
print(total // g, n * m // g)
"""
FIXED = [
    "2 3\n10 20 45\n0 100 5\n",
    "3 2\n0 0\n0 0\n0 0\n",
    "2 2\n100 100\n100 100\n",
]


def gen(r, big):
    n, m = (70, 70) if big else (r.randint(2, 5), r.randint(2, 5))
    top = r.choice([5, 100])
    rows = [" ".join(str(r.randint(0, 100 if big else top)) for _ in range(m)) for _ in range(n)]
    return "\n".join([f"{n} {m}"] + rows) + "\n"


def brute(s):
    # 用數值積分算出每個環帶的面積，再依面積加權，最後還原成分數
    from fractions import Fraction
    from math import asin, cos
    v = list(map(int, s.split()))
    n, m = v[:2]
    area = []
    for i in range(n):
        lo, hi, k = asin(2 * i / n - 1), asin(min(1, 2 * (i + 1) / n - 1)), 200
        h = (hi - lo) / k
        area.append(sum(cos(lo + j * h) * (1 if j in (0, k) else 4 if j % 2 else 2) for j in range(k + 1)) * h / 3)
    wet = sum(area[i] * v[2 + i * m + j] for i in range(n) for j in range(m))
    f = Fraction(wet / sum(area) / m).limit_denominator(n * m)
    return f"{f.numerator} {f.denominator}"
