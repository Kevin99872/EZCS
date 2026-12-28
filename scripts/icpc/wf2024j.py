EN = "The Silk Road . . . with Robots!"
TITLE = "直線道路上的機器人收款"
DIFF = 3
STORY = """一條直線道路上陸續出現機器人和商店，第 i 天會在一個還沒被使用的位置新增一台機器人或一間商店。

每一天都是重新開始：所有機器人回到各自最初的位置，所有商店的錢也恢復成原本的金額。
當天可以自由移動機器人，每移動 1 單位距離要花 1 元；機器人走到商店時會收走店裡全部的錢，每間商店一天只能被收一次。
機器人可以來回移動、走過其他機器人的位置，也可以不動。

請對每一天 (新增完成之後) 求出當天最大的利潤，也就是收到的錢減去移動的花費。"""
INP = """第一行一個整數 n，表示天數。
接下來 n 行，第 i 行是第 i 天新增的東西：
「1 x」表示在位置 x 新增一台機器人；
「2 x c」表示在位置 x 新增一間有 c 元的商店。"""
OUT = "共 n 行，第 i 行輸出第 i 天的最大利潤。"
LIM = "1 ≤ n ≤ 400；0 ≤ x, c ≤ 100000000；所有 x 都不相同。"
SOL = """
from bisect import insort

n = int(input())
INF = float("inf")
items = []
for _ in range(n):
    kind, x, *c = map(int, input().split())
    insort(items, (x, c[0] if kind == 2 else -1))
    # 由左往右掃描，五個變數是目前這段路的走法所對應的最大利潤：
    # none 沒人經過；go1 / go2 左邊的機器人往右走，單程 / 之後還要折返；
    # to1 / to2 右邊的機器人往左走過來，單程 / 之後還要折返
    none, go1, go2, to1, to2 = 0, -INF, -INF, -INF, -INF
    prev = 0
    for x, c in items:
        d = x - prev
        prev = x
        go1 -= d
        go2 -= 2 * d
        to1 -= d
        to2 -= 2 * d
        if c < 0:                   # 機器人：左右兩邊都要去時，先去的那邊要來回
            rest = max(none, go1, go2)
            none, go1, go2, to1, to2 = max(rest, to1, to2), max(rest, to2), to1, -INF, -INF
        else:
            rest = max(none, go1, go2)          # 從這間店開始由右邊的機器人負責
            none = max(none, go1 + c, go2 + c)
            go1 += c
            go2 += c
            to1 = max(to1, rest) + c
            to2 = max(to2, rest) + c
    print(max(none, go1, go2))
"""
FIXED = [
    "5\n2 10 6\n1 14\n2 17 9\n2 30 11\n1 28\n",
    "3\n2 0 100000000\n1 100000000\n2 99999999 0\n",
    "4\n1 50\n2 47 20\n2 58 20\n2 40 3\n",
]


def gen(r, big):
    n = 400 if big else r.randint(1, 7)
    m = 100000000 if big else r.choice([8, 15, 30])
    top = 1000000 if big else r.choice([5, 12])
    few = r.choice([0.1, 0.3, 0.5])
    out = [str(n)]
    for x in r.sample(range(m + 1), n):
        out.append(f"1 {x}" if r.random() < few else f"2 {x} {r.randint(0, top)}")
    return "\n".join(out) + "\n"


def brute(s):
    # 列舉每間商店由哪台機器人負責 (或不收)，再算每台機器人的最短路程
    from itertools import product
    robots, stores, res = [], [], []
    for line in s.strip().split("\n")[1:]:
        v = list(map(int, line.split()))
        if v[0] == 1:
            robots.append(v[1])
        else:
            stores.append(v[1:])
        best = 0
        for who in product(range(len(robots) + 1), repeat=len(stores)):
            gain = sum(c for w, (_, c) in zip(who, stores) if w)
            for i, p in enumerate(robots):
                at = [x for w, (x, _) in zip(who, stores) if w == i + 1]
                left, right = max([p - x for x in at] + [0]), max([x - p for x in at] + [0])
                gain -= left + right + min(left, right)
            best = max(best, gain)
        res.append(best)
    return "\n".join(map(str, res))
