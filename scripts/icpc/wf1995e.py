EN = "Stamps"
TITLE = "郵票面額的連續涵蓋"
DIFF = 2
STORY = """一個信封最多可以貼 S 張郵票。有 N 組郵票面額方案，每組方案中的每種面額都可以重複使用。
一組方案的「連續涵蓋值」是最大的整數 M，使得 1 到 M 的每一個金額，都能用最多 S 張該方案的郵票剛好湊出來；如果連 1 都湊不出來，M 就是 0。

請找出連續涵蓋值最大的方案。相同時依序比較：
1. 面額種類較少的優先。
2. 最大面額較小的優先。
3. 輸入順序較前面的優先。"""
INP = """第一行兩個整數 S、N。
接下來 N 行，每行先是一個整數 k，接著 k 個由小到大的相異整數，是這組方案的面額。"""
OUT = """第一行輸出最大的連續涵蓋值。
第二行由小到大輸出選中方案的所有面額，以一個空白分隔。"""
LIM = "1 ≤ S ≤ 10；1 ≤ N ≤ 10；1 ≤ k ≤ S；面額 1 到 100。"
SOL = """
S, N = map(int, input().split())
best = None
for i in range(N):
    k, *d = map(int, input().split())
    # need[v] = 湊出 v 最少需要幾張
    need = [0]
    while True:
        v = len(need)
        low = min((need[v - x] + 1 for x in d if x <= v), default=S + 1)
        if low > S:
            break
        need.append(low)
    key = (-(len(need) - 1), k, d[-1], i)
    if best is None or key < best[0]:
        best = (key, d)
print(-best[0][0])
print(*best[1])
"""
FIXED = [
    "3 3\n2 1 4\n3 1 2 5\n2 1 3\n",
    "2 2\n1 7\n2 2 3\n",
    "4 4\n4 1 3 5 6\n3 1 5 8\n3 1 5 6\n2 1 100\n",
]
N_BIG = 3


def gen(r, big):
    S, N = (10, 10) if big else (r.randint(1, 4), r.randint(1, 5))
    top = 100 if big else 9
    rows = []
    for _ in range(N):
        k = r.randint(6, S) if big else r.randint(1, S)
        d = set(r.sample(range(1, top + 1), k))
        if r.random() < 0.8 and 1 not in d:
            d.remove(r.choice(sorted(d)))
            d.add(1)
        if big:
            # 讓面額成長得比較均勻，涵蓋值才會大
            d = {1}
            while len(d) < k:
                d.add(min(100, max(d) + r.randint(2, 13)) if max(d) < 100 else r.randint(2, 99))
        rows.append(" ".join(map(str, [len(d)] + sorted(d))))
    return "\n".join([f"{S} {N}"] + rows) + "\n"


def brute(s):
    # 列出所有貼法的總和，再依規則逐項比較
    from itertools import combinations_with_replacement
    head, *rows = s.strip().split("\n")
    S = int(head.split()[0])
    sets, cover = [list(map(int, x.split()))[1:] for x in rows], []
    for d in sets:
        sums = {sum(c) for c in combinations_with_replacement([0] + d, S)}
        m = 0
        while m + 1 in sums:
            m += 1
        cover.append(m)
    left = [d for d, m in zip(sets, cover) if m == max(cover)]
    left = [d for d in left if len(d) == min(map(len, left))]
    left = [d for d in left if max(d) == min(map(max, left))]
    return f"{max(cover)}\n" + " ".join(map(str, left[0]))
