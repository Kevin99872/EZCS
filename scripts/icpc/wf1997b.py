EN = "Jill Rides Again"
TITLE = "總和最大的連續路段"
DIFF = 1
STORY = """一條路線依序有 s 個站，編號 1 到 s。第 i 站和第 i+1 站之間的路段有一個整數分數，可能是負的。
請選出起點站 i 與終點站 j (i < j)，使得兩站之間所有路段的分數總和最大。
總和一樣大時，選經過路段最多的 (j - i 最大)；還是一樣時，選起點站 i 最小的。
如果最大的總和不是正數，表示沒有值得選的路段。"""
INP = """第一行一個整數 s。
第二行 s-1 個整數，依序是各路段的分數。"""
OUT = "輸出一行兩個整數 i j，以一個空白分隔；如果最大的總和不是正數，輸出 none。"
LIM = "2 ≤ s ≤ 3000；分數的絕對值不超過 1000。"
SOL = """
s = int(input())
a = list(map(int, input().split()))
best = (0, 0, 0)
low, start = 0, 0       # 最小的前綴和，以及它最早出現的位置
total = 0
for j, x in enumerate(a, 1):
    total += x
    best = max(best, (total - low, j - start, -start))
    if total < low:
        low, start = total, j
if best[0] > 0:
    i = -best[2]
    print(i + 1, i + best[1] + 1)
else:
    print("none")
"""
FIXED = [
    "8\n3 -4 2 -1 5 -6 6\n",
    "4\n-5 0 -1\n",
    "7\n2 -2 2 -9 1 1\n",
    "2\n1\n",
]
N_BIG = 3


def gen(r, big):
    n = 2999 if big else r.randint(1, 10)
    if big:
        top = r.choice([3, 1000])
        a = [r.randint(-top, top) for _ in range(n)]
    else:
        lo, hi = r.choice([(-3, 3), (-1, 1), (-4, 1), (-2, 0)])
        a = [r.randint(lo, hi) for _ in range(n)]
    return f"{n + 1}\n" + " ".join(map(str, a)) + "\n"


def brute(s):
    a = list(map(int, s.split()))[1:]
    n = len(a) + 1
    pairs = [(i, j) for i in range(1, n) for j in range(i + 1, n + 1)]
    top = max(sum(a[i - 1:j - 1]) for i, j in pairs)
    if top <= 0:
        return "none"
    pairs = [(i, j) for i, j in pairs if sum(a[i - 1:j - 1]) == top]
    far = max(j - i for i, j in pairs)
    return "%d %d" % min(p for p in pairs if p[1] - p[0] == far)
