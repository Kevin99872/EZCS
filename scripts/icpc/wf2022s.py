EN = "Bridging the Gap"
TITLE = "限載人數的夜間過橋"
DIFF = 3
STORY = """n 個人晚上要從橋的一邊走到另一邊，橋上同時最多只能有 c 個人。大家只有一支手電筒，每次過橋 (不論去程或回程) 都必須帶著它，
所以每次只能有一組人一起走，而且手電筒要靠人走回來才能給下一組用。
第 i 個人單獨過橋要 t_i 分鐘；一組人一起走時，花的時間等於其中最慢的人的時間。
請求出讓所有人都到達對岸的最短總時間。"""
INP = """第一行兩個整數 n、c。
第二行 n 個整數 t_1 … t_n。"""
OUT = "輸出最短總時間。"
LIM = "2 ≤ n ≤ 250；2 ≤ c ≤ 10000；1 ≤ t_i ≤ 10^9。"
SOL = """
n, c = map(int, input().split())
t = sorted(map(int, input().split()))
if n <= c:
    print(t[-1])
else:
    INF = float("inf")
    back = [0]                      # back[k] = 最快的 k 個人各走回來一次的時間
    for x in t[:c]:
        back.append(back[-1] + x)
    # 每一趟去程由「k 個最快的人」加上「還沒安排的人之中最慢的幾個」組成，那 k 個人之後各走回來一次。
    # 每趟之後都要有一個人送手電筒回來，所以一趟的盈餘是 k - 1，盈餘總和不能是負的 (趟次順序可以事後重排)。
    # dp[i][j]：還沒安排的是最快的 i 個人，目前盈餘是 j - mid
    mid = n // c + 2
    top = 2 * mid
    dp = [[INF] * (top + 1) for _ in range(n + 1)]
    dp[n][mid] = 0
    ans = INF
    for i in range(n, 0, -1):
        row = dp[i]
        if i <= c:
            ans = min(ans, min(row[mid:]) + t[i - 1])
            continue
        for j in range(top + 1):
            cur = row[j]
            if cur == INF:
                continue
            for k in range(0 if j else 1, c):
                nj = min(top, j + k - 1)
                cost = cur + back[k] + t[i - 1]
                if cost < dp[i - c + k][nj]:
                    dp[i - c + k][nj] = cost
            for k in range(2, c + 1):       # 只有 k 個最快的人的一趟
                nj = min(top, j + k - 1)
                cost = cur + back[k] + t[k - 1]
                if cost < row[nj]:
                    row[nj] = cost
    print(ans)
"""
FIXED = [
    "5 3\n9 1 8 2 7\n",
    "2 2\n6 3\n",
    "7 3\n30 1 2 26 1 24 4\n",
    "6 2\n4 4 4 4 4 4\n",
    "7 3\n1 20 21 22 23 24 25\n",
]
N_BIG = 3


def gen(r, big):
    if big:
        n, c = 250, r.choice([2, 3, 7, 25, 120])
        lo = r.choice([1, 10 ** 8])
        t = [r.randint(lo, 10 ** 9) for _ in range(n)]
        for i in range(c + 3):
            t[i] = r.randint(lo, lo + 10 ** 8)
        r.shuffle(t)
    else:
        n, c = r.choice([2, 3, 4, 5, 6, 7, 7]), r.randint(2, 4)
        m = r.choice([3, 10, 40])
        t = [r.randint(1, m) for _ in range(n)]
    return f"{n} {c}\n" + " ".join(map(str, t)) + "\n"


def brute(s):
    # 對 (還在起點的人, 手電筒在哪邊) 做最短路徑搜尋，每次任選一組人過橋
    import heapq
    n, c, *t = map(int, s.split())
    full = (1 << n) - 1
    slow = [max([t[i] for i in range(n) if g >> i & 1], default=0) for g in range(full + 1)]
    groups = [g for g in range(1, full + 1) if bin(g).count("1") <= c]
    heap, done = [(0, full, 0)], set()
    while heap:
        d, left, side = heapq.heappop(heap)
        if left == 0:
            return str(d)
        if (left, side) in done:
            continue
        done.add((left, side))
        here = full ^ left if side else left
        for g in groups:
            if g & here == g and (left ^ g, 1 - side) not in done:
                heapq.heappush(heap, (d + slow[g], left ^ g, 1 - side))
