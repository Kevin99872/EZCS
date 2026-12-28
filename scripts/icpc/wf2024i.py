EN = "Steppe on It"
TITLE = "消防車的最佳部署"
DIFF = 2
STORY = """n 個村莊由 n − 1 條雙向道路連成一棵樹，每條道路有行車時間。
現在有 f 輛消防車，可以自由選擇停放在哪些村莊。村莊的反應時間，是離它最近的消防車開到該村莊的時間 (村莊本身有車就是 0)。
請安排停放位置，讓所有村莊之中最大的反應時間越小越好，並輸出這個最小值。"""
INP = """第一行兩個整數 n、f。
接下來 n − 1 行，依序描述村莊 2 到 n：第 i 個村莊的那一行有兩個整數 v_i t_i，表示村莊 i 和 v_i 之間有一條行車時間為 t_i 的道路。"""
OUT = "輸出一個整數，表示最大反應時間的最小可能值。"
LIM = "1 ≤ n ≤ 1800；1 ≤ f ≤ n；1 ≤ v_i < i；1 ≤ t_i ≤ 10000。"
SOL = """
n, f = map(int, input().split())
par, cost = [0] * (n + 1), [0] * (n + 1)
for i in range(2, n + 1):
    par[i], cost[i] = map(int, input().split())
INF = 10 ** 18


def cars(limit):
    # 由葉往根貪心：真的不能再往上拖時才放一輛車
    wait = [0] * (n + 1)            # 子樹內還沒被照顧到的最遠村莊距離，-INF 表示都照顧到了
    near = [INF] * (n + 1)          # 子樹內最近的車距離
    used = 0
    for v in range(n, 0, -1):       # 父節點編號一定比較小
        if wait[v] + near[v] <= limit:
            wait[v] = -INF
        elif v == 1 or wait[v] + cost[v] > limit:
            used += 1
            wait[v], near[v] = -INF, 0
        p = par[v]
        wait[p] = max(wait[p], wait[v] + cost[v])
        near[p] = min(near[p], near[v] + cost[v])
    return used


low, high = 0, sum(cost)
while low < high:
    mid = (low + high) // 2
    if cars(mid) <= f:
        high = mid
    else:
        low = mid + 1
print(low)
"""
FIXED = [
    "5 2\n1 4\n1 3\n3 9\n3 2\n",
    "1 1\n",
    "4 4\n1 7\n2 7\n3 7\n",
    "4 1\n1 5\n2 1\n3 5\n",
]
N_BIG = 2


def gen(r, big):
    n = 1800 if big else r.randint(1, 8)
    f = r.choice([3, 40, 600]) if big else r.randint(1, max(1, n // 2))
    m = 10000 if big else r.choice([1, 9])
    span = r.choice([2, 10, n])
    return "\n".join([f"{n} {f}"] + [f"{r.randint(max(1, i - span), i - 1)} {r.randint(1, m)}" for i in range(2, n + 1)]) + "\n"


def brute(s):
    # 先求所有點對距離，再列舉停放位置
    from itertools import combinations
    n, f, *e = map(int, s.split())
    d = [[0 if i == j else 10 ** 9 for j in range(n)] for i in range(n)]
    for i in range(n - 1):
        a, b, t = i + 1, e[2 * i] - 1, e[2 * i + 1]
        d[a][b] = d[b][a] = t
    for k in range(n):
        for i in range(n):
            for j in range(n):
                d[i][j] = min(d[i][j], d[i][k] + d[k][j])
    return str(min(max(min(d[c][v] for c in pick) for v in range(n)) for pick in combinations(range(n), f)))
