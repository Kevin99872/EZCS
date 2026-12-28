EN = "Maze Reduction"
TITLE = "分不出來的房間"
DIFF = 3
STORY = """迷宮有 n 個房間，房間之間以走廊相連。每個房間有若干個出口，環繞房間排成一圈，每個出口接一條通往另一個房間的走廊。
你手上有完整的地圖，但被放進某個房間時不知道自己在哪一間，也不知道面對的是哪一個出口。走進任何房間時，你只看得到：
・這個房間有幾個出口。
・自己是從哪個出口進來的，因此可以用「從進來的出口順時針數第幾個」來指定下一個要走的出口。
房間和走廊沒有其他特徵，也不能留下記號。
如果無論怎麼走都無法分辨一開始是在 A 還是 B，就說 A 和 B 是相同的。也就是說，把 A 的某個出口對應到 B 的某個出口當作起點之後，兩邊依照同樣的指示走，看到的出口數永遠一樣。
請把所有房間依照「相同」分組。"""
INP = """第一行一個整數 n。
接下來 n 行，第 i 行描述房間 i：先是出口數 k，後面接 k 個不同的整數，為各出口依順時針順序通往的房間編號，從任意一個出口開始列。
走廊是雙向的：房間 i 的清單裡有 j，j 的清單裡就一定有 i。房間不會接到自己。整個迷宮不一定相連。"""
OUT = """每一組房間數不少於 2 的相同房間輸出一行，由小到大列出編號，以一個空白分隔。各行依最小的編號由小到大排列。
如果沒有這樣的組，輸出 none。"""
LIM = "1 ≤ n ≤ 100；0 ≤ k < 100；所有 k 的總和不超過 5000。"
SOL = """
n = int(input())
adj = [list(map(int, input().split()))[1:] for _ in range(n)]
# 狀態 = (房間, 面對的出口)；可以轉到下一個出口，或走出去並面對進來的那個出口
sid = {}
for u in range(n):
    for i in range(len(adj[u])):
        sid[u, i] = len(sid)
turn, go, color = [], [], []
port = [{v: i for i, v in enumerate(a)} for a in adj]
for u in range(n):
    k = len(adj[u])
    for i, v in enumerate(adj[u]):
        turn.append(sid[u, (i + 1) % k])
        go.append(sid[v - 1, port[v - 1][u + 1]])
        color.append(k)
# 反覆細分，直到類別數不再增加
count = len(set(color))
while True:
    ids = {}
    color = [ids.setdefault((c, color[t], color[g]), len(ids)) for c, t, g in zip(color, turn, go)]
    if len(ids) == count:
        break
    count = len(ids)
groups = {}
for u in range(n):
    key = min((color[sid[u, i]] for i in range(len(adj[u]))), default=-1)
    groups.setdefault(key, []).append(u + 1)
rows = [g for g in groups.values() if len(g) > 1]
for g in rows:
    print(*g)
if not rows:
    print("none")
"""
FIXED = [
    "7\n1 2\n2 1 3\n1 2\n0\n2 6 7\n2 7 5\n2 5 6\n",
    "3\n0\n0\n0\n",
    "4\n3 2 3 4\n1 1\n2 1 4\n2 3 1\n",
    "8\n3 2 4 5\n3 3 1 6\n3 4 2 7\n3 1 3 8\n3 6 8 1\n3 7 5 2\n3 8 6 3\n3 5 7 4\n",
    "2\n1 2\n1 1\n",
]


def gen(r, big):
    n = 100 if big else r.randint(1, 7)
    adj = [[] for _ in range(n)]

    def link(a, b):
        if a != b and b not in adj[a]:
            adj[a].append(b)
            adj[b].append(a)

    kind = r.choice(["cover", "tree", "dense"]) if big else r.choice(["any", "any", "tree", "ring"])
    if kind == "cover":                       # 把 20 間的圖複製 5 份並交錯連接，製造大量相同房間
        base = [(a, b) for a in range(20) for b in range(a) if r.random() < 0.3]
        r.shuffle(base)
        for a, b in base:
            s = r.randrange(5)
            for c in range(5):
                link(a * 5 + c, b * 5 + (c + s) % 5)
    elif kind == "tree":
        for v in range(1, n):
            link(v, r.randrange(max(0, v - 4), v))
    elif kind == "ring":
        k = r.randint(1, n)
        for v in range(n):
            link(v, v + 1 if v % k < k - 1 and v + 1 < n else v - v % k)
    else:
        p = 0.45 if big else r.random()
        for a in range(n):
            for b in range(a):
                if r.random() < p:
                    link(a, b)
    if kind != "cover":
        for a in adj:
            r.shuffle(a)
    name = list(range(1, n + 1))
    r.shuffle(name)
    rows = [None] * n
    for v in range(n):
        rows[name[v] - 1] = " ".join(map(str, [len(adj[v])] + [name[w] for w in adj[v]]))
    return f"{n}\n" + "\n".join(rows) + "\n"


N_BIG = 3


def brute(s):
    # 對每對房間嘗試每種起始對應，同步走遍兩邊，檢查有沒有看到不同的出口數
    lines = s.strip().split("\n")
    n = int(lines[0])
    adj = {i: list(map(int, lines[i].split()))[1:] for i in range(1, n + 1)}

    def same(a, b):
        if len(adj[a]) != len(adj[b]):
            return False
        for shift in range(max(1, len(adj[a]))):
            seen, todo, ok = {(a, 0, b, shift)}, [(a, 0, b, shift)], True
            while todo and ok:
                u, i, v, j = todo.pop()
                k = len(adj[u])
                if k != len(adj[v]):
                    ok = False
                    break
                for t in range(k):
                    x, y = adj[u][(i + t) % k], adj[v][(j + t) % k]
                    nxt = (x, adj[x].index(u), y, adj[y].index(v))
                    if nxt not in seen:
                        seen.add(nxt)
                        todo.append(nxt)
            if ok:
                return True
        return False

    out, used = [], set()
    for a in range(1, n + 1):
        if a not in used:
            g = [a] + [b for b in range(a + 1, n + 1) if same(a, b)]
            used.update(g)
            if len(g) > 1:
                out.append(" ".join(map(str, g)))
    return "\n".join(out) or "none"
