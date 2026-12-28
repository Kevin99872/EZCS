EN = "Surveillance"
TITLE = "環狀圍牆的監視器"
DIFF = 2
STORY = """一棟建築有 n 面牆圍成一圈，依序編號 1 到 n，第 n 面和第 1 面相鄰。
有 k 個可以裝監視器的地點，第 i 個地點能看到的牆用 a、b 表示：
・a ≤ b 時，看得到第 a 到第 b 面牆。
・a > b 時，看得到第 a 到第 n 面，以及第 1 到第 b 面牆。
請求出最少要裝幾台監視器，才能讓每面牆都至少被一台看到。看到的範圍可以重疊。"""
INP = """第一行兩個整數 n、k。
接下來 k 行，每行兩個整數 a、b，代表一個地點。"""
OUT = "輸出最少的監視器數量；全部裝上也無法看到每面牆時，輸出 impossible。"
LIM = "3 ≤ n ≤ 100000；1 ≤ k ≤ 1400；1 ≤ a, b ≤ n。"
SOL = """
n, k = map(int, input().split())
far = [0] * (2 * n + 2)      # 把環展開成兩圈，far[i]：從第 i 面以前開始的範圍最遠看到哪裡
starts = set()
for _ in range(k):
    a, b = map(int, input().split())
    if b < a:
        b += n
    starts.add(a)
    far[a] = max(far[a], b)
    far[a + n] = max(far[a + n], b + n)
    far[1] = max(far[1], b - n)          # 從前一圈跨過來的部分
for i in range(1, 2 * n + 2):
    far[i] = max(far[i], far[i - 1])
best = k + 1
for s in starts:
    pos, used = s - 1, 0
    while pos < s + n - 1 and used < best:
        if far[pos + 1] <= pos:
            print("impossible")
            raise SystemExit
        pos = far[pos + 1]
        used += 1
    best = min(best, used)
print(best)
"""
FIXED = [
    "10 5\n9 3\n4 6\n3 7\n6 9\n1 2\n",
    "5 2\n2 4\n5 5\n",
    "6 1\n4 3\n",
    "3 3\n1 1\n2 2\n3 3\n",
]


def gen(r, big):
    if big:
        n, k = 100000, r.randint(1300, 1400)
        span = r.choice([300, 1500, 9000])
        # 先放一圈一定蓋得滿的範圍，其餘隨機
        cams, a = [], r.randint(1, n)
        for _ in range(-(-n // span)):
            cams.append((a, span + r.randint(0, 5)))
            a = (a + span - 1) % n + 1
        while len(cams) < k:
            cams.append((r.randint(1, n), r.randint(1, span * 2)))
        r.shuffle(cams)
        rows = [(a, (a + w - 2) % n + 1) for a, w in cams]
    else:
        n, k = r.randint(3, 9), r.randint(1, 7)
        top = r.randint(2, n)
        rows = []
        for _ in range(k):
            a = r.randint(1, n)
            rows.append((a, (a + r.randint(1, top) - 2) % n + 1))
    return f"{n} {k}\n" + "".join(f"{a} {b}\n" for a, b in rows)


N_BIG = 3


def brute(s):
    # 依個數由少到多枚舉所有選法
    from itertools import combinations
    n, k, *v = map(int, s.split())
    sees = []
    for a, b in zip(v[::2], v[1::2]):
        sees.append({j for j in range(1, n + 1) if (a <= j <= b if a <= b else j >= a or j <= b)})
    for m in range(1, k + 1):
        for pick in combinations(sees, m):
            if len(set().union(*pick)) == n:
                return str(m)
    return "impossible"
