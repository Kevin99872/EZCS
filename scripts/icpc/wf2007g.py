EN = "Network"
TITLE = "封包重組的緩衝區"
DIFF = 2
STORY = """有 N 則訊息被切成 M 個封包，封包依固定的順序一個一個送達。每個封包記錄它屬於哪一則訊息，以及涵蓋該訊息的第幾到第幾個位元組。
封包最後都要送到輸出區，而且輸出要符合：同一則訊息的封包必須連續輸出，並依位元組由前到後；訊息之間的先後順序可以自行決定。
封包送達時，如果正好輪到它，可以直接輸出，不佔緩衝區；否則要先放進緩衝區，佔用的空間等於它的位元組數。
緩衝區裡的封包一旦輪到就能隨時輸出，並立刻釋放空間。
事先知道所有封包的送達順序，請選擇最好的訊息順序，讓緩衝區曾經佔用的最大空間越小越好。"""
INP = """第一行兩個整數 N、M。
第二行 N 個整數，依序為訊息 1 到訊息 N 的位元組數。
接下來 M 行，依送達順序每行三個整數 k a b，表示這個封包是訊息 k 的第 a 到第 b 個位元組 (從 1 開始編號，包含兩端)。
每則訊息的每個位元組都恰好出現在一個封包裡。"""
OUT = "輸出一個整數，代表所需緩衝區大小的最小值 (位元組)；完全不需要緩衝時為 0。"
LIM = "1 ≤ N ≤ 5；N ≤ M ≤ 1000；每個封包有 1 到 64 個位元組。"
SOL = """
from itertools import permutations
N, M = map(int, input().split())
input()
parts = [[] for _ in range(N)]
for t in range(M):
    k, a, b = map(int, input().split())
    parts[k - 1].append((a, t, b - a + 1))
for p in parts:
    p.sort()

best = None
for order in permutations(range(N)):
    change = [0] * M                 # change[t]：第 t 個封包送達後緩衝區的變化
    ready = -1                       # 前面的封包全部到齊的時間
    for k in order:
        for a, t, size in parts[k]:
            if t > ready:
                ready = t            # 直接輸出
            else:
                change[t] += size
                change[ready] -= size
    now = peak = 0
    for c in change:
        now += c
        if now > peak:
            peak = now
    if best is None or peak < best:
        best = peak
print(best)
"""
FIXED = [
    "2 4\n8 6\n1 4 8\n2 1 2\n1 1 3\n2 3 6\n",
    "1 1\n64\n1 1 64\n",
    "1 3\n9\n1 7 9\n1 3 6\n1 1 2\n",
    "3 6\n5 5 5\n3 4 5\n2 2 5\n1 3 5\n1 1 2\n2 1 1\n3 1 3\n",
]


def gen(r, big):
    N = 5 if big else r.randint(1, 3)
    M = 1000 if big else r.randint(N, 6)
    count = [1] * N
    for _ in range(M - N):
        count[r.randrange(N)] += 1
    sizes, packs = [], []
    for k in range(N):
        at = 0
        for _ in range(count[k]):
            w = r.randint(1, 64 if big else 9)
            packs.append((k + 1, at + 1, at + w))
            at += w
        sizes.append(at)
    if big:                                    # 只在附近打亂，較接近真實網路
        packs = [p for _, p in sorted(((p[1] / sizes[p[0] - 1] + r.random() * 0.3, p) for p in packs))]
    else:
        r.shuffle(packs)
    return f"{N} {M}\n{' '.join(map(str, sizes))}\n" + "".join("%d %d %d\n" % p for p in packs)


def brute(s):
    from functools import lru_cache
    rows = [tuple(map(int, line.split())) for line in s.split("\n") if line]
    size, packs = rows[1], rows[2:]

    # 狀態：下一個送達的封包、緩衝區內容、已完成的訊息、正在輸出的訊息與已輸出的位元組數；試遍所有決定
    @lru_cache(None)
    def go(t, buf, done, cur, sent):
        if len(done) == len(size):
            return 0
        res = []

        def output(p):
            if p[0] in done or (cur and p[0] != cur) or p[1] != sent + 1:
                return None
            if p[2] == size[p[0] - 1]:
                return done | {p[0]}, 0, 0
            return done, p[0], p[2]

        for p in buf:
            o = output(p)
            if o:
                res.append(go(t, buf - {p}, *o))
        if t < len(packs):
            p = packs[t]
            o = output(p)
            if o:
                res.append(go(t + 1, buf, *o))
            more = buf | {p}
            res.append(max(sum(b - a + 1 for _, a, b in more), go(t + 1, more, done, cur, sent)))
        return min(res) if res else 10 ** 9

    return str(go(0, frozenset(), frozenset(), 0, 0))
