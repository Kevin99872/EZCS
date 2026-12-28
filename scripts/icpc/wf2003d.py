EN = "Eurodiffusion"
TITLE = "硬幣擴散模擬"
DIFF = 2
STORY = """城市位於平面的整數格點上，上下左右距離 1 的城市互相為鄰。每個國家是一塊矩形，矩形內 (包含邊界) 的每個格點都是該國的一座城市。國家之間不重疊，而且所有國家相連成一體，不屬於任何國家的格點沒有城市。
每個國家有自己花樣的硬幣。一開始每座城市有 1000000 枚本國花樣的硬幣，沒有其他花樣。
每一天，每座城市依照當天開始時的數量，對每一種花樣，每滿 1000 枚就送 1 枚給「每一個」相鄰的城市 (不足 1000 枚的部分不計)。例如有 2500 枚某花樣、3 個鄰居時，每個鄰居各得到 2 枚，自己減少 6 枚。所有城市的運送同時發生。
一座城市每種花樣都至少有 1 枚時，稱為完成；一個國家的所有城市都完成時，該國完成。請求出每個國家在第幾天結束時首次完成；只有一個國家時是第 0 天。"""
INP = """第一行一個整數 c，是國家數量。
接下來 c 行，每行「name xl yl xh yh」，表示國名、矩形左下角座標 (xl, yl) 與右上角座標 (xh, yh)。"""
OUT = "每行輸出一個國名與它完成的天數，以一個空白分隔。天數少的在前；天數相同時依國名的 ASCII 字典序由小到大排列。"
LIM = "1 ≤ c ≤ 6；1 ≤ xl ≤ xh ≤ 6；1 ≤ yl ≤ yh ≤ 6；國名為 1 到 25 個英文字母，互不相同。"
SOL = """
c = int(input())
names, owner = [], {}
for i in range(c):
    name, *box = input().split()
    xl, yl, xh, yh = map(int, box)
    names.append(name)
    for x in range(xl, xh + 1):
        for y in range(yl, yh + 1):
            owner[x, y] = i
index = {p: k for k, p in enumerate(owner)}
near = [[index[q] for q in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)) if q in index] for x, y in owner]
land = list(owner.values())
size = len(land)
coins = [[1000000 if o == m else 0 for o in land] for m in range(c)]
finish = [None] * c
day = 0
while True:
    waiting = {land[k] for row in coins if 0 in row for k in range(size) if row[k] == 0}
    for i in range(c):
        if finish[i] is None and i not in waiting:
            finish[i] = day
    if not waiting:
        break
    day += 1
    for m in range(c):
        row = coins[m]
        part = [v // 1000 for v in row]
        coins[m] = [v - p * len(nb) + sum([part[q] for q in nb]) for v, p, nb in zip(row, part, near)]
for d, name in sorted(zip(finish, names)):
    print(name, d)
"""
FIXED = [
    "3\nOak 1 1 2 1\nElm 3 1 3 2\nAsh 1 2 1 2\n",
    "1\nSolo 2 3 4 5\n",
    "4\nd 1 1 1 1\nC 2 1 2 1\nb 1 2 1 2\nA 2 2 2 2\n",
    "2\nwest 1 1 1 6\neast 2 6 6 6\n",
]


def gen(r, big):
    size, want = (6, 6) if big else (r.choice([2, 3, 3]), r.randint(1, 4))
    names = r.sample(["ant", "Bee", "cat", "Dog", "eel", "Fox", "gnu", "Hen"], want)
    used, boxes = set(), []
    for _ in range(2000):
        if len(boxes) == want:
            break
        x, y = r.randint(1, size), r.randint(1, size)
        u, v = r.randint(x, min(size, x + 2)), r.randint(y, min(size, y + 2))
        cells = {(a, b) for a in range(x, u + 1) for b in range(y, v + 1)}
        beside = {(a + i, b + j) for a, b in cells for i, j in ((0, 1), (1, 0), (0, -1), (-1, 0))}
        if cells & used or (used and not beside & used):
            continue
        used |= cells
        boxes.append((x, y, u, v))
    return "\n".join([str(len(boxes))] + [" ".join(map(str, (n,) + b)) for n, b in zip(names, boxes)]) + "\n"


def brute(s):
    # 逐座城市、逐種花樣把硬幣直接送出
    lands = [line.split() for line in s.strip().split("\n")[1:]]
    city = {}
    for name, a, b, c, d in lands:
        for x in range(int(a), int(c) + 1):
            for y in range(int(b), int(d) + 1):
                city[x, y] = {name: 1000000}
    home = {p: next(iter(m)) for p, m in city.items()}
    res, day = {}, 0
    while True:
        for land in lands:
            if land[0] not in res and all(len(city[p]) == len(lands) for p in city if home[p] == land[0]):
                res[land[0]] = day
        if len(res) == len(lands):
            break
        old = {p: dict(m) for p, m in city.items()}
        for (x, y), m in old.items():
            for q in ((x, y + 1), (x, y - 1), (x + 1, y), (x - 1, y)):
                if q in city:
                    for name, v in m.items():
                        if v >= 1000:
                            city[x, y][name] -= v // 1000
                            city[q][name] = city[q].get(name, 0) + v // 1000
        day += 1
    return "\n".join(f"{n} {d}" for n, d in sorted(res.items(), key=lambda t: (t[1], t[0])))
