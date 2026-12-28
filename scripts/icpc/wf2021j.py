EN = "Splitstream"
TITLE = "數列分流與合流網路"
DIFF = 2
STORY = """有一個由 n 個節點組成、沒有循環的網路，用來處理數列。每條線路都有一個編號，線路 1 是整個網路的輸入，內容是 1, 2, 3, …, m。節點有兩種：

S x y z (分流)：讀入線路 x 的數列，第 1、3、5… 個數依序送到線路 y，第 2、4、6… 個數依序送到線路 z。
M x y z (合流)：讀入線路 x 和 y 的數列，輪流各取一個 (先取 x 再取 y) 送到線路 z；其中一條取完之後，另一條剩下的數依原順序全部接在後面。

請回答 q 個詢問：某條線路上的第 k 個數是多少？"""
INP = """第一行三個整數 m、n、q。
接下來 n 行，每行描述一個節點，格式為 S x y z 或 M x y z，同一行的三個編號互不相同。節點不一定依照處理順序給出。
再接下來 q 行，每行兩個整數 x k，詢問線路 x 的第 k 個數。

線路編號是從 1 開始的連續整數。除了線路 1 以外，每條線路都剛好是一個節點的輸出；每條線路最多當一個節點的輸入。"""
OUT = "共 q 行，依序輸出每個詢問的答案；如果該線路沒有第 k 個數，輸出 none。"
LIM = "1 ≤ m ≤ 10^9；1 ≤ n ≤ 700；1 ≤ q ≤ 400；詢問的 x ≥ 2 且一定存在；1 ≤ k ≤ 10^9。"
SOL = """
m, n, q = map(int, input().split())
made = {}                           # 線路編號 -> 產生它的節點
for _ in range(n):
    kind, x, y, z = input().split()
    x, y, z = int(x), int(y), int(z)
    if kind == "S":
        made[y] = ("S", x, 1)
        made[z] = ("S", x, 0)
    else:
        made[z] = ("M", x, y)

# 不用遞迴，依相依順序算出每條線路的長度
size = {1: m}
for start in made:
    stack = [start]
    while stack:
        v = stack[-1]
        if v in size:
            stack.pop()
            continue
        kind, x, y = made[v]
        need = [u for u in ((x,) if kind == "S" else (x, y)) if u not in size]
        if need:
            stack += need
        elif kind == "S":
            size[v] = (size[x] + y) // 2
        else:
            size[v] = size[x] + size[y]

for _ in range(q):
    v, k = map(int, input().split())
    if k > size[v]:
        print("none")
        continue
    while v != 1:                   # 一路往上游追，換算成上游線路的位置
        kind, x, y = made[v]
        if kind == "S":
            v, k = x, 2 * k - y
        else:
            low = min(size[x], size[y])
            if k <= 2 * low:
                v, k = (x, (k + 1) // 2) if k % 2 else (y, k // 2)
            else:
                v, k = (x if size[x] > size[y] else y), k - low
    print(k)
"""
FIXED = [
    "11 3 5\nM 4 3 6\nS 1 2 3\nS 2 4 5\n2 4\n5 3\n5 4\n6 6\n6 8\n",
    "1 2 3\nS 1 3 2\nM 2 3 4\n2 1\n3 1\n4 1\n",
]
N_BIG = 2


def gen(r, big):
    m, n, q = (r.randint(9 * 10 ** 8, 10 ** 9), 700, 400) if big else (r.randint(1, 30), r.randint(1, 6), r.randint(1, 6))
    pool, nodes, cnt = [1], [], 1
    for _ in range(n):
        if len(pool) > 1 and r.random() < (0.5 if len(pool) < 8 else 0.8):
            x, y = r.sample(pool, 2)
            cnt += 1
            nodes.append(("M", x, y, cnt))
            pool = [v for v in pool if v not in (x, y)] + [cnt]
        else:
            x = r.choice(pool)
            nodes.append(("S", x, cnt + 1, cnt + 2))
            pool = [v for v in pool if v != x] + [cnt + 1, cnt + 2]
            cnt += 2
    p = list(range(2, cnt + 1))
    r.shuffle(p)
    p = [0, 1] + p
    r.shuffle(nodes)
    out = [f"{m} {n} {q}"] + [f"{t} {p[a]} {p[b]} {p[c]}" for t, a, b, c in nodes]
    for _ in range(q):
        out.append(f"{r.randint(2, cnt)} {r.randint(1, r.choice([10 ** 9, 10 ** 8, 10 ** 6]) if big else m // 2 + 2)}")
    return "\n".join(out) + "\n"


def brute(s):
    # 真的把每條線路的數列做出來
    lines = [line.split() for line in s.strip().split("\n")]
    m, n, q = map(int, lines[0])
    seq = {"1": list(range(1, m + 1))}
    todo = lines[1:n + 1]
    while todo:
        rest = []
        for node in todo:
            t, x, y, z = node
            if t == "S" and x in seq:
                seq[y], seq[z] = seq[x][::2], seq[x][1::2]
            elif t == "M" and x in seq and y in seq:
                a, b, out = seq[x][:], seq[y][:], []
                while a or b:
                    if a:
                        out.append(a.pop(0))
                    if b:
                        out.append(b.pop(0))
                seq[z] = out
            else:
                rest.append(node)
        todo = rest
    return "\n".join(str(seq[x][int(k) - 1]) if int(k) <= len(seq[x]) else "none" for x, k in lines[n + 1:])
