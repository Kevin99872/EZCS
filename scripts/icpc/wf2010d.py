EN = "Castles"
TITLE = "攻下所有城堡的最少兵力"
DIFF = 3
STORY = """有 n 座城堡，由 n - 1 條雙向道路連成一棵樹。軍隊要全體一起行動，攻下所有的城堡。
攻打一座城堡時，手上至少要有 a 名士兵；攻打過程會損失 m 名，攻下後還要留下 g 名駐守，其餘的人才能繼續前進。所以攻打前的人數必須同時不少於 a 與 m + g。
第一座要攻打的城堡可以任意選擇，不必考慮軍隊怎麼到達那裡。
之後沿著道路移動，走到還沒攻下的城堡時必須立刻攻打它；已經攻下的城堡可以直接通過，不會再有損失。
每條道路在每個方向最多只能走一次。
請問一開始最少要有多少士兵，才能攻下所有的城堡？"""
INP = """第一行一個整數 n。
接下來 n 行，每行三個整數 a m g，依序描述城堡 1 到城堡 n。
最後 n - 1 行，每行兩個城堡編號，代表它們之間有一條道路。"""
OUT = "輸出一個整數，代表最少的士兵數。"
LIM = "1 ≤ n ≤ 100；1 ≤ a ≤ 1000；0 ≤ m ≤ a；1 ≤ g ≤ 1000。"
SOL = """
n = int(input())
castle = [tuple(map(int, input().split())) for _ in range(n)]
near = [[] for _ in range(n)]
for _ in range(n - 1):
    u, v = map(int, input().split())
    near[u - 1].append(v - 1)
    near[v - 1].append(u - 1)


def conquer(u, parent):
    # 回傳攻下整棵子樹 (需要的人數, 總共減少的人數)
    a, m, g = castle[u]
    need, cost = max(a, m + g), m + g
    parts = [conquer(v, u) for v in near[u] if v != parent]
    # 需要的人數比減少的人數多越多，越應該先攻打
    parts.sort(key=lambda p: p[1] - p[0])
    for a, c in parts:
        need = max(need, cost + a)
        cost += c
    return need, cost


print(min(conquer(root, -1)[0] for root in range(n)))
"""
FIXED = [
    "4\n6 2 3\n15 1 2\n4 4 1\n9 0 6\n1 2\n1 3\n3 4\n",
    "1\n3 3 8\n",
    "2\n50 0 1\n10 10 10\n2 1\n",
]


def gen(r, big):
    n = 100 if big else r.randint(1, 6)
    top = 1000 if big else r.choice([5, 20])
    out = [str(n)]
    for _ in range(n):
        a = r.randint(1, top)
        out.append(f"{a} {r.randint(0, a) if r.random() < 0.5 else r.randint(0, min(a, 3))} {r.randint(1, top if r.random() < 0.3 else 3)}")
    name = list(range(1, n + 1))
    r.shuffle(name)
    reach = r.choice([1, 3, n])
    for i in range(1, n):
        e = [name[i], name[r.randint(max(0, i - reach), i - 1)]]
        r.shuffle(e)
        out.append(f"{e[0]} {e[1]}")
    return "\n".join(out) + "\n"


N_BIG = 3


def brute(s):
    from functools import lru_cache
    rows = [tuple(map(int, line.split())) for line in s.strip().split("\n")]
    n = rows[0][0]
    castle, roads = rows[1:n + 1], rows[n + 1:]
    steps = {(u, v) for u, v in roads} | {(v, u) for u, v in roads}

    # 狀態：目前位置、已攻下的城堡、走過的 (道路, 方向)；試遍所有走法
    @lru_cache(None)
    def least(at, held, used):
        if len(held) == n:
            return 0
        best = 10 ** 9
        for e in steps - used:
            if e[0] == at:
                if e[1] in held:
                    best = min(best, least(e[1], held, used | {e}))
                else:
                    best = min(best, attack(e[1], held, used | {e}))
        return best

    def attack(c, held, used):
        a, m, g = castle[c - 1]
        return max(a, m + g + least(c, held | {c}, used))

    return str(min(attack(c, frozenset(), frozenset()) for c in range(1, n + 1)))
