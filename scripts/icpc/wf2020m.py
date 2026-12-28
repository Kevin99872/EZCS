EN = "Trailing Digits"
TITLE = "總價的結尾數字"
DIFF = 2
STORY = """商品單價是 b 元。把 k 個商品 (k 是正整數) 包成一組，這一組的總價就是 k × b 元，而且總價不可以超過 a 元。
請選擇 k，讓總價 (十進位、沒有前導零) 的結尾連續出現最多個數字 d。例如總價 5277 的結尾有 2 個連續的 7。"""
INP = "一行三個整數 b d a。"
OUT = "輸出總價結尾最多可以有幾個連續的 d。如果沒有任何總價以 d 結尾，輸出 0。"
LIM = "1 ≤ b < 1000000；0 ≤ d ≤ 9；b ≤ a < 10^4000。"
SOL = """
from math import gcd

b, d, a = map(int, input().split())
best = 0
tail, power = 0, 1                  # tail 是 t 個 d 組成的數，power 是 10 的 t 次方
while True:
    tail = tail * 10 + d
    power *= 10
    if tail > a or power > a * 10:
        break
    # 找最小的 j >= 0，使 tail + power * j 是 b 的倍數
    g = gcd(power % b, b)
    rest = tail % b
    if rest % g:
        break
    m = b // g
    j = -(rest // g) * pow(power % b // g, -1, m) % m if m > 1 else 0
    if d == 0 and j == 0:           # 總價必須大於 0
        j = m
    if tail + power * j > a:
        break
    best += 1
print(best)
"""
FIXED = [
    "13 7 500\n",
    "4 3 1000000\n",
    "8 0 399\n",
    "7 5 555554\n",
]
N_BIG = 3


def gen(r, big):
    if big:
        b = r.choice([r.randrange(100001, 1000000, 10), r.randrange(100003, 1000000, 10)])
        return f"{b} {r.randint(1, 9)} {r.randint(1, 9)}" + "".join(r.choice("0123456789") for _ in range(3999)) + "\n"
    b = r.choice([r.randint(1, 9), r.randint(1, 60), r.choice([8, 16, 25, 40, 125])])
    return f"{b} {r.randint(0, 9)} {r.randint(b, r.choice([200, 2000, 20000]))}\n"


def brute(s):
    b, d, a = s.split()
    best = 0
    for price in range(int(b), int(a) + 1, int(b)):
        t = str(price)
        best = max(best, len(t) - len(t.rstrip(d)))
    return str(best)
