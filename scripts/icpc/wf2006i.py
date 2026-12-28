EN = "Degrees of Separation"
TITLE = "人際網路的最大距離"
DIFF = 1
STORY = """一個人際網路有 P 個人與 R 組認識關係，關係是雙向的。
兩個人的距離定義為：從其中一人沿著認識關係走到另一人，最少要經過幾組關係。
請找出所有兩人組合中最大的距離；如果有任何兩個人無法連通，就視為網路不連通。
沒有出現在任何關係裡的人也算在 P 個人之中，他和所有人都不連通。"""
INP = "第一行兩個整數 P、R。\n接下來 R 行，每行兩個不同的名字，以空白分隔，代表這兩個人互相認識。名字由英文字母組成，大小寫視為不同。"
OUT = "輸出一行：最大的距離；如果網路不連通，輸出 DISCONNECTED。"
LIM = "2 ≤ P ≤ 50；1 ≤ R ≤ 1225；名字長度 1 到 7；出現過的不同名字不超過 P 個；同一對人不會重複出現。"
SOL = """
from collections import deque
P, R = map(int, input().split())
friends = {}
for _ in range(R):
    a, b = input().split()
    friends.setdefault(a, []).append(b)
    friends.setdefault(b, []).append(a)

longest = 0
connected = len(friends) == P
for start in friends:
    dist = {start: 0}
    queue = deque([start])
    while queue:
        a = queue.popleft()
        for b in friends[a]:
            if b not in dist:
                dist[b] = dist[a] + 1
                queue.append(b)
    if len(dist) < P:
        connected = False
    longest = max(longest, max(dist.values()))
print(longest if connected else "DISCONNECTED")
"""
FIXED = [
    "5 5\nAmy Ben\nBen Cindy\nCindy Dan\nDan Amy\nDan Eva\n",
    "3 1\nTom Ann\n",
    "4 2\na A\nb B\n",
    "2 1\nx y\n",
]


def gen(r, big):
    P = 50 if big else r.randint(2, 7)
    names = set()
    while len(names) < P:
        names.add("".join(r.choice("abcdeXYZ") for _ in range(r.randint(1, 7 if big else 2))))
    names = sorted(names)
    r.shuffle(names)
    if big:                                    # 一條長鏈加上幾條短邊
        edges = {(i, i + 1) for i in range(P - 1)} | {(i, i + 3) for i in range(0, P - 3, 7)}
    else:
        pairs = [(i, j) for i in range(P) for j in range(i + 1, P)]
        edges = set(r.sample(pairs, r.randint(1, len(pairs))))
        if r.random() < 0.6:
            edges |= {(r.randint(max(0, i - 2), i - 1), i) for i in range(1, P)}
            if r.random() < 0.5:
                edges = {e for e in edges if e[1] - e[0] <= 1} or {(0, 1)}
    edges = [(names[a], names[b]) if r.random() < 0.5 else (names[b], names[a]) for a, b in sorted(edges)]
    r.shuffle(edges)
    return f"{P} {len(edges)}\n" + "".join(f"{a} {b}\n" for a, b in edges)


def brute(s):
    v = s.split()
    P, rest = int(v[0]), v[2:]
    ids = {x: i for i, x in enumerate(dict.fromkeys(rest))}
    adj = [[i == j for j in range(P)] for i in range(P)]
    for a, b in zip(rest[::2], rest[1::2]):
        adj[ids[a]][ids[b]] = adj[ids[b]][ids[a]] = True
    now = adj
    for step in range(1, P + 1):               # 矩陣乘法：走 step 步以內能不能到
        if all(map(all, now)):
            return str(step)
        now = [[any(now[i][k] and adj[k][j] for k in range(P)) for j in range(P)] for i in range(P)]
    return "DISCONNECTED"
