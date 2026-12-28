EN = "Trade on Verweggistan"
TITLE = "由上往下買箱子"
DIFF = 2
STORY = """有 w 堆箱子，每個箱子標有進價，買下後都能以 10 元賣出。每一堆只能從最上面開始依序往下買，可以在任何位置停下，也可以完全不買；各堆之間互不影響。
請求出最大總利潤 (賣出總額減去進價總額)，以及達到最大利潤時，總共可能買了幾個箱子。"""
INP = """第一行一個整數 w。
接下來 w 行，每行第一個整數 b 是這堆的箱子數，後面接著 b 個正整數，是由上到下各箱子的進價。b 為 0 時該行只有一個 0。"""
OUT = """第一行輸出最大總利潤。
第二行由小到大輸出所有可能的購買總數，以空白分隔；超過 10 種時，只輸出最小的 10 種。"""
LIM = "1 ≤ w ≤ 50；0 ≤ b ≤ 20；進價 1 到 100。"
SOL = """
total = 0
counts = {0}
for _ in range(int(input())):
    prices = list(map(int, input().split()))[1:]
    gain = [0]
    for p in prices:
        gain.append(gain[-1] + 10 - p)
    best = max(gain)
    total += best
    stops = [k for k, g in enumerate(gain) if g == best]
    counts = {c + k for c in counts for k in stops}
print(total)
print(*sorted(counts)[:10])
"""
FIXED = [
    "3\n4 9 11 8 12\n0\n3 10 7 10\n",
    "2\n2 11 9\n1 30\n",
    "2\n12 10 10 10 10 10 10 10 10 10 10 10 10\n1 4\n",
]


def gen(r, big):
    w = 50 if big else r.randint(1, 3)
    out = [str(w)]
    for _ in range(w):
        b = 20 if big else r.randint(0, 5)
        out.append(" ".join(map(str, [b] + [r.choice([10, 10, 9, 11, r.randint(1, 20)]) for _ in range(b)])))
    return "\n".join(out) + "\n"


def brute(s):
    from itertools import product
    piles = [list(map(int, line.split()))[1:] for line in s.strip().split("\n")[1:]]
    found = {}
    for pick in product(*(range(len(p) + 1) for p in piles)):
        profit = sum(10 * k - sum(p[:k]) for k, p in zip(pick, piles))
        found.setdefault(profit, set()).add(sum(pick))
    best = max(found)
    return f"{best}\n" + " ".join(map(str, sorted(found[best])[:10]))
