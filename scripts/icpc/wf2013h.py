EN = "Matryoshka"
TITLE = "重組套娃"
DIFF = 3
STORY = """一排有 n 個套娃，每個有一個整數尺寸。要把它們重新組成若干套，每一套的尺寸必須剛好是 1, 2, ..., m 各一個，各套的 m 可以不同，套數也不限。
一開始每個套娃自成一組。每一步可以把這一排中相鄰的兩組合併成一組，合併後的組留在原本的位置。同一組裡不能有相同的尺寸，因為套娃只能放進更大的套娃裡。組合併之後就不能再拆開或把成員換到別組。
合併兩組時，有些套娃必須打開一次：某個套娃要打開，若且唯若另一組裡有比它小的套娃。這次合併的代價就是要打開的套娃個數。
例如合併 {1,3,5} 和 {4} 的代價是 2 (要打開 5 和 4)，合併 {2,4} 和 {1,3} 的代價是 3 (要打開 2、4 和 3)。
請求出把整排都組成完整套組的最小總代價。"""
INP = """第一行一個整數 n。
第二行 n 個整數，為由左到右的尺寸。"""
OUT = "輸出最小總代價；如果無法全部組成完整的套組，輸出 impossible。"
LIM = "1 ≤ n ≤ 100；1 ≤ 尺寸 ≤ 100。"
SOL = """
n = int(input())
a = list(map(int, input().split()))
INF = 10 ** 9
top = max(a)
# less[v][i]：前 i 個之中小於 v 的個數
less = []
for v in range(top + 1):
    row = [0]
    for x in a:
        row.append(row[-1] + (x < v))
    less.append(row)
low = [[0] * n for _ in range(n)]
cost = [[INF] * n for _ in range(n)]
end = [INF] * (n + 1)      # end[i]：從第 i 個到最後都組好的最小代價
end[n] = 0
for l in range(n - 1, -1, -1):
    cost[l][l], low[l][l] = 0, a[l]
    seen, high = {a[l]}, a[l]
    for r in range(l, n):
        if r > l:
            if a[r] in seen:
                break
            seen.add(a[r])
            high = max(high, a[r])
            low[l][r] = min(low[l][r - 1], a[r])
            best = INF
            for k in range(l, r):
                x, y = less[low[k + 1][r]], less[low[l][k]]
                c = cost[l][k] + cost[k + 1][r] - (x[k + 1] - x[l]) - (y[r + 1] - y[k + 1])
                if c < best:
                    best = c
            cost[l][r] = best + r - l + 1
        if high == r - l + 1:
            end[l] = min(end[l], cost[l][r] + end[r + 1])
print(end[0] if end[0] < INF else "impossible")
"""
FIXED = [
    "5\n2 1 1 3 2\n",
    "3\n1 1 1\n",
    "4\n1 2 4 2\n",
    "6\n5 3 1 6 2 4\n",
    "1\n2\n",
]


def gen(r, big):
    left = r.randint(95, 100) if big else r.randint(1, 7)
    a = []
    while left:
        m = r.randint(left // 2 if big else 1, left)
        part = list(range(1, m + 1))
        r.shuffle(part)
        a += part
        left -= m
    if not big and r.random() < 0.15:
        a[r.randrange(len(a))] = r.randint(1, 7)
    return f"{len(a)}\n{' '.join(map(str, a))}\n"


N_BIG = 2


def brute(s):
    # 照規則模擬所有合併順序
    _, *a = map(int, s.split())
    memo = {}

    def go(row):
        if row in memo:
            return memo[row]
        best = 0 if all(sorted(g) == list(range(1, len(g) + 1)) for g in row) else None
        for i in range(len(row) - 1):
            p, q = row[i], row[i + 1]
            if set(p) & set(q):
                continue
            opened = sum(any(y < x for y in q) for x in p) + sum(any(y < x for y in p) for x in q)
            t = go(row[:i] + (p + q,) + row[i + 2:])
            if t is not None and (best is None or t + opened < best):
                best = t + opened
        memo[row] = best
        return best

    ans = go(tuple((x,) for x in a))
    return "impossible" if ans is None else str(ans)
