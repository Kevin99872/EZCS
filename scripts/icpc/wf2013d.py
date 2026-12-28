EN = "Factors"
TITLE = "質因數的排列數"
DIFF = 2
STORY = """把一個大於 1 的整數 k 分解成質因數的連乘，相同的質因數要重複寫出來。把這些質因數排成一列，不同的排法共有 f(k) 種 (相同的質數互換不算不同)。
例如 12 = 2×2×3，有 2,2,3、2,3,2、3,2,2 三種排法，所以 f(12) = 3。
給定正整數 n，請找出最小的 k，使得 k > 1 且 f(k) = n。"""
INP = "一行，一個正整數 n。"
OUT = "輸出最小的 k。"
LIM = "1 ≤ n < 2^63，且輸入保證答案 k < 2^63。"
SOL = """
from math import comb

n = int(input())
primes = [2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47, 53]
best = 1 << 63


# 要讓 k 最小，指數必須由小質數到大質數不遞增
def dfs(i, most, k, total, ways):
    global best
    if ways == n and k > 1:
        best = min(best, k)
    if i == len(primes):
        return
    for e in range(1, most + 1):
        k *= primes[i]
        if k >= best:
            break
        w = ways * comb(total + e, e)
        if w > n:
            break
        if n % w == 0:
            dfs(i + 1, e, k, total + e, w)


dfs(0, 62, 1, 0, 1)
print(best)
"""
FIXED = [
    "4\n",
    "6\n",
    "120\n",
    "35\n",
]


def _ways(k):
    from math import factorial
    exps, p = [], 2
    while k > 1:
        e = 0
        while k % p == 0:
            k //= p
            e += 1
        if e:
            exps.append(e)
        p += 1
    n = factorial(sum(exps))
    for e in exps:
        n //= factorial(e)
    return n


def gen(r, big):
    if not big:
        a, b, c = r.choice([(6, 3, 2), (4, 2, 1), (2, 2, 2), (11, 0, 0)])
        while True:
            k = 2 ** r.randint(0, a) * 3 ** r.randint(0, b) * 5 ** r.randint(0, c)
            if 1 < k <= 3000:
                return f"{_ways(k)}\n"
    while True:
        k = 1
        for p in (2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31):
            k *= p ** r.choice([1, 1, 1, 2, 2, 3, 4])
            if 2 ** 55 < k < 2 ** 63 and 2 ** 40 < _ways(k) < 2 ** 63:
                return f"{_ways(k)}\n"


N_BIG = 3
_seen = {}


def brute(s):
    # 從 2 開始逐一計算 f(k)，記下每個值第一次出現的 k
    n = int(s)
    if not _seen:
        for k in range(2, 3001):
            _seen.setdefault(_ways(k), k)
    return str(_seen[n])
