EN = "Switching Channels"
TITLE = "節目排序與對齊時刻"
DIFF = 2
STORY = """有 p 個節目要從時刻 0 開始連續播出，中間沒有空檔，順序可以自由安排。每個節目開始與結束的時刻都稱為「切換點」(時刻 0 與最後一個節目結束的時刻也算)。

另外有 a 個希望對齊的時刻，各有重要性 1 到 5，1 最重要。一個對齊時刻的誤差，是它與最近的切換點相差的時間。
比較兩種播出順序時，先比重要性 1 的誤差總和，較小的較好；相同時再比重要性 2 的總和，依此類推到重要性 5。
請找出最好的播出順序；如果有好幾種一樣好，選節目長度數列字典順序最小的 (從第一個節目開始比，第一個不同處長度較小者為小)。"""
INP = """第一行先是整數 p，接著 p 個整數，是各節目的長度。
第二行一個整數 a。
接下來 a 行，每行兩個整數 i t：重要性與時刻。"""
OUT = """第一行依播出順序輸出 p 個節目長度，以一個空白分隔。
第二行輸出所有對齊時刻的誤差總和 (不分重要性)。"""
LIM = "1 ≤ p ≤ 7；0 ≤ a ≤ 8；節目長度 1 到 200；1 ≤ i ≤ 5；0 ≤ t ≤ 2000，t 都不相同，而且可能晚於最後一個節目結束的時刻。"
SOL = """
from itertools import permutations

p, *length = map(int, input().split())
marks = [tuple(map(int, input().split())) for _ in range(int(input()))]
best = None
for order in set(permutations(length)):
    cuts = [0]
    for x in order:
        cuts.append(cuts[-1] + x)
    miss = [0] * 6
    for level, t in marks:
        miss[level] += min(abs(t - c) for c in cuts)
    if best is None or (miss, order) < best:
        best = (miss, order)
print(*best[1])
print(sum(best[0]))
"""
FIXED = [
    "3 20 50 30\n2\n2 45\n1 80\n",
    "5 60 30 90 30 60\n0\n",
    "2 10 25\n3\n1 100\n5 0\n3 24\n",
]
N_BIG = 3


def gen(r, big):
    p, a = (7, 8) if big else (r.randint(1, 5), r.randint(0, 4))
    top = 200 if big else 12
    length = [r.randint(5 if big else 1, top) for _ in range(p)]
    times = r.sample(range(0, sum(length) + (100 if big else 6)), a)
    return "\n".join([" ".join(map(str, [p] + length)), str(a)] + [f"{r.randint(1, 5 if big else 3)} {t}" for t in times]) + "\n"


def brute(s):
    # 用時間軸標出切換點，誤差由對齊時刻往兩側逐分鐘尋找；順序用遞迴插入產生
    v = list(map(int, s.split()))
    p = v[0]
    length, rest = v[1:p + 1], v[p + 2:]
    marks = list(zip(rest[::2], rest[1::2]))
    orders = [[]]
    for x in length:
        orders = [o[:i] + [x] + o[i:] for o in orders for i in range(len(o) + 1)]
    results = []
    for o in orders:
        line = [True]
        for x in o:
            line += [False] * (x - 1) + [True]
        errors = []
        for level, t in marks:
            d = 0
            while not any(0 <= u < len(line) and line[u] for u in (t - d, t + d)):
                d += 1
            errors.append((level, d))
        results.append(([sum(d for k, d in errors if k == q) for q in (1, 2, 3, 4, 5)], o))
    score, o = min(results)
    return " ".join(map(str, o)) + f"\n{sum(score)}"
