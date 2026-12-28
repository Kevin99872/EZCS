EN = "Catering"
TITLE = "外燴設備的搬運"
DIFF = 3
STORY = """公司在地點 1，另外有 n 張訂單，依時間先後分別在地點 2、3、...、n+1。公司有 k 組設備，一開始都放在公司。
每張訂單都要有一組設備送到現場。送到的設備可以來自公司 (之前沒用過的那幾組)，也可以是前面某張訂單用完之後直接搬過來的；時間一定來得及，但不能往回搬去更早的訂單。
每組設備同一時間只會在一個地點，所以每張訂單用完的設備最多只能再搬去另一張訂單。不必把 k 組都用上。
已知任兩個地點之間的搬運費用，請求出完成所有訂單的最少總搬運費。最後把設備運回公司的費用不用算。"""
INP = """第一行兩個整數 n、k。
接下來 n 行，第 i 行有 n-i+1 個整數，其中第 j 個是把設備從地點 i 搬到地點 i+j 的費用。"""
OUT = "輸出最少的總搬運費。"
LIM = "1 ≤ n, k ≤ 60；0 ≤ 費用 ≤ 1000000。費用不保證滿足三角不等式。"
SOL = """
n, k = map(int, input().split())
k = min(k, n)
c = [list(map(int, input().split())) for _ in range(n)]
BAD = 10 ** 12
# 指派問題：每張訂單 (列) 選一個設備來源 (欄)，來源是 k 組公司設備或更早的訂單
rows = []
for j in range(n):
    rows.append([0] + [c[0][j]] * k + [c[i + 1][j - i - 1] if i < j else BAD for i in range(n)])
m = k + n
u, v = [0] * (n + 1), [0] * (m + 1)
match, way = [0] * (m + 1), [0] * (m + 1)
for i in range(1, n + 1):
    match[0], j0 = i, 0
    low = [float("inf")] * (m + 1)
    free = set(range(1, m + 1))
    used = [0]
    while match[j0]:
        i0, step, j1 = match[j0], float("inf"), 0
        row, ui = rows[i0 - 1], u[i0]
        for j in free:
            cur = row[j] - ui - v[j]
            if cur < low[j]:
                low[j], way[j] = cur, j0
            if low[j] < step:
                step, j1 = low[j], j
        for j in used:
            u[match[j]] += step
            v[j] -= step
        for j in free:
            low[j] -= step
        free.discard(j1)
        used.append(j1)
        j0 = j1
    while j0:
        match[j0] = match[way[j0]]
        j0 = way[j0]
print(sum(rows[match[j] - 1][j] for j in range(1, m + 1) if match[j]))
"""
FIXED = [
    "3 2\n5 9 20\n3 7\n4\n",
    "1 3\n8\n",
    "4 1\n1 1 1 1\n10 0 0\n20 0\n30\n",
    "4 4\n6 2 9 5\n1 1 1\n8 8\n0\n",
]


def gen(r, big):
    n = 60 if big else r.randint(1, 5)
    k = r.randint(2, 60) if big else r.randint(1, 4)
    top = 99999 if big else r.choice([5, 30, 100])
    far = r.choice([1, 3])
    out = [f"{n} {k}"]
    for i in range(n):
        out.append(" ".join(str(r.randint(0, top) * (far if i == 0 else 1)) for _ in range(n - i)))
    return "\n".join(out) + "\n"


N_BIG = 3


def brute(s):
    # 枚舉每張訂單由哪一組設備負責
    from itertools import product
    lines = s.strip().split("\n")
    n, k = map(int, lines[0].split())
    c = [list(map(int, t.split())) for t in lines[1:]]
    best = None
    for team in product(range(min(n, k)), repeat=n):
        at, total = [0] * k, 0
        for j, t in enumerate(team, 1):
            total += c[at[t]][j - at[t] - 1]
            at[t] = j
        best = total if best is None else min(best, total)
    return str(best)
