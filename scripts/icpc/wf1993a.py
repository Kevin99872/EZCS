EN = "Budget Travel"
TITLE = "最省錢的加油計畫"
DIFF = 2
STORY = """開車從起點到終點，沿路有 n 個加油站，請算出最少要花多少錢。
距離以百公尺為單位。油箱容量是 T (單位 0.1 公升)，每公升可以跑 E 百公尺，所以加滿油最多可以跑 T×E÷10 百公尺。

出發時先花 S 元把油加滿 (一定要算進總花費)。途中遵守下列規則：
- 到達一個加油站時，如果油量大於容量的一半，就不能停，除非剩下的油不夠開到下一站 (最後一站的「下一站」是終點)。其他情況可以自由選擇要不要停。
- 每次停車一定把油加滿，油錢是加入的公升數乘以該站單價，四捨五入到整數元 (剛好 0.5 元時進位)；另外固定多花 200 元。
- 開到某處時油剛好用完也算到得了，但中途不能沒油。"""
INP = """第一行五個整數 D T E S n，D 是起點到終點的距離。
接下來 n 行，每行兩個整數 x p：加油站與起點的距離 (百公尺)、每公升單價 (單位 0.1 元)。依 x 由小到大排列，x 可能相同。"""
OUT = "輸出一個整數，最少的總花費 (元)。"
LIM = """1 ≤ D ≤ 100000；1 ≤ T, E ≤ 1000；1 ≤ S ≤ 100000；0 ≤ n ≤ 50；1 ≤ x ≤ D；1 ≤ p ≤ 10000。
加滿油時，一定開得到任何相鄰的下一站 (包含起點到第一站、最後一站到終點)。"""
SOL = """
D, T, E, S, n = map(int, input().split())
pos, price = [0], [0]
for _ in range(n):
    x, p = map(int, input().split())
    pos.append(x)
    price.append(p)
pos.append(D)
full = T * E            # 以 1/10 百公尺為單位的最大里程
INF = float("inf")
best = [INF] * (n + 2)  # best[i] = 在第 i 站加滿後的最少花費
best[0] = S
for j in range(1, n + 2):
    for i in range(j):
        used = (pos[j] - pos[i]) * 10
        if used > full:
            continue
        if j == n + 1:
            best[j] = min(best[j], best[i])
        elif used * 2 >= full or (pos[j + 1] - pos[i]) * 10 > full:
            # 油錢 = (距離 / E) 公升 * 單價 / 10，四捨五入
            cost = ((pos[j] - pos[i]) * price[j] * 2 + 10 * E) // (20 * E)
            best[j] = min(best[j], best[i] + cost + 200)
print(best[n + 1])
"""
FIXED = [
    "1000 400 15 1200 3\n250 300\n420 280\n700 310\n",
    "500 500 10 900 0\n",
    "900 300 10 800 4\n300 305\n300 295\n450 1\n600 333\n",
]
N_BIG = 3


def gen(r, big):
    while True:
        T, E = (r.randint(300, 600), r.randint(80, 200)) if big else (r.randint(5, 40), r.randint(5, 30))
        reach = T * E // 10
        n = 50 if big else r.randint(0, 7)
        D = min(100000, int(reach * (r.uniform(6, 10) if big else r.uniform(0.5, 4))))
        if D < 1:
            continue
        xs = sorted(r.randint(1, D) for _ in range(n))
        if n > 1 and r.random() < 0.2:
            xs[0] = xs[1]
        pts = [0] + xs + [D]
        if all((b - a) * 10 <= T * E for a, b in zip(pts, pts[1:])):
            break
    rows = [f"{x} {r.randint(200, 400) if big else r.randint(1, 4000)}" for x in xs]
    return "\n".join([f"{D} {T} {E} {r.randint(1, 3000)} {n}"] + rows) + "\n"


def brute(s):
    # 枚舉停靠哪些站，再依規則逐站檢查油量
    from fractions import Fraction as F
    v = list(map(int, s.split()))
    D, T, E, S, n = v[:5]
    st = [(v[5 + 2 * i], v[6 + 2 * i]) for i in range(n)]
    cap, best = F(T, 10), None
    for mask in range(1 << n):
        fuel, at, cost, ok = cap, 0, S, True
        for i, (x, p) in enumerate(st):
            fuel -= F(x - at, E)
            at = x
            if fuel < 0:
                ok = False
                break
            if mask >> i & 1:
                nxt = st[i + 1][0] if i + 1 < n else D
                if fuel > cap / 2 and fuel >= F(nxt - x, E):
                    ok = False
                    break
                cost += int((cap - fuel) * F(p, 10) + F(1, 2)) + 200
                fuel = cap
        if ok and fuel >= F(D - at, E) and (best is None or cost < best):
            best = cost
    return str(best)
