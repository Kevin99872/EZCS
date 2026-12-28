EN = "A Spy in the Metro"
TITLE = "地鐵上的最少等待"
DIFF = 2
STORY = """一條地鐵線有 n 個車站，依序編號 1 到 n。列車有兩種：從 1 號站開往 n 號站，以及從 n 號站開往 1 號站，每站都停，停車時間忽略不計。相鄰兩站之間的行車時間固定，兩個方向相同。
你在時刻 0 位於 1 號站，必須在時刻 T 位於 n 號站。可以提早到，但提早到之後在 n 號站等到時刻 T 的時間也算等待。
你可以在任何車站上下車或換車，換車不花時間：同一時刻到達某站的列車，可以立刻換搭同一時刻從該站開出的另一班車。沒有搭車的時間都算等待時間。
請求出總等待時間的最小值。"""
INP = """第一行一個整數 n。
第二行一個整數 T。
第三行 n-1 個整數，第 i 個是第 i 站與第 i+1 站之間的行車時間。
第四行一個整數 a，是從 1 號站發車的列車數。
第五行 a 個遞增的整數，是這些列車從 1 號站出發的時刻。
第六行一個整數 b，是從 n 號站發車的列車數。
第七行 b 個遞增的整數，是這些列車從 n 號站出發的時刻。"""
OUT = "輸出最少的總等待時間；時刻 T 無法位於 n 號站時輸出 impossible。"
LIM = "2 ≤ n ≤ 50；0 ≤ T ≤ 200；行車時間 1 到 20；1 ≤ a, b ≤ 50；發車時刻 0 到 250。"
SOL = """
n = int(input())
T = int(input())
ride = list(map(int, input().split()))
input()
up = list(map(int, input().split()))
input()
down = list(map(int, input().split()))
# go[t] 記錄時刻 t 有哪些車離開：(出發站, 到達站, 行車時間)
go = [[] for _ in range(T + 1)]
for starts, stations in ((up, range(n - 1)), (down, range(n - 1, 0, -1))):
    for t in starts:
        for s in stations:
            if t > T:
                break
            if starts is up:
                go[t].append((s, s + 1, ride[s]))
                t += ride[s]
            else:
                go[t].append((s, s - 1, ride[s - 1]))
                t += ride[s - 1]
INF = 10 ** 9
best = [[INF] * n for _ in range(T + 1)]
best[0][0] = 0
for t in range(T + 1):
    row = best[t]
    for a, b, d in go[t]:
        if t + d <= T:
            best[t + d][b] = min(best[t + d][b], row[a])
    if t < T:
        for s in range(n):
            best[t + 1][s] = min(best[t + 1][s], row[s] + 1)
print(best[T][n - 1] if best[T][n - 1] < INF else "impossible")
"""
FIXED = [
    "3\n20\n4 3\n2\n1 11\n2\n2 6\n",
    "2\n0\n5\n1\n0\n1\n0\n",
    "3\n12\n4 2\n2\n0 5\n2\n6 20\n",
    "4\n30\n7 2 6\n3\n0 9 15\n2\n1 14\n",
]
N_BIG = 2


def gen(r, big):
    if big:
        n, T = r.choice([(50, 200), (10, 200)])
        ride = [r.randint(1, 3 if n == 50 else 20) for _ in range(n - 1)]
        a, b = (sorted(r.sample(range(251), 50)) for _ in range(2))
    else:
        n, T = r.randint(2, 4), r.randint(0, 16)
        ride = [r.randint(1, 4) for _ in range(n - 1)]
        a, b = (sorted(r.sample(range(16), r.randint(1, 4))) for _ in range(2))
    return "\n".join([str(n), str(T)] + [" ".join(map(str, x)) for x in (ride, [len(a)], a, [len(b)], b)]) + "\n"


def brute(s):
    # 直接列舉所有搭車順序，每次整段搭到某一站再下車
    v = [list(map(int, line.split())) for line in s.strip().split("\n")]
    n, T, ride = v[0][0], v[1][0], v[2]
    trips = set()
    for starts, order, step in ((v[4], list(range(n)), ride), (v[6], list(range(n))[::-1], ride[::-1])):
        for t in starts:
            stops = [(t + sum(step[:i]), order[i]) for i in range(n)]
            trips |= {(p, q) for i, p in enumerate(stops) for q in stops[i + 1:] if q[0] <= T}
    best = [None]

    def search(now, at, waited):
        if at == n - 1:
            total = waited + T - now
            if best[0] is None or total < best[0]:
                best[0] = total
        if best[0] is not None and waited >= best[0]:
            return
        for (t, a), (u, b) in trips:
            if a == at and t >= now:
                search(u, b, waited + t - now)

    search(0, 0, 0)
    return "impossible" if best[0] is None else str(best[0])
