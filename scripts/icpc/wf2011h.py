EN = "Mining Your Own Business"
TITLE = "礦坑逃生口"
DIFF = 3
STORY = """礦坑由 N 條雙向隧道連接許多路口，所有路口都互相連通。
有些路口要加裝通往地面的逃生口。安全的條件是：不論哪一個路口坍塌 (該路口連同它的逃生口與相連的隧道都不能再使用)，其餘每一個路口都還能走到某個有逃生口的路口。
請問最少要裝幾個逃生口？在數量最少的前提下，有幾種不同的安裝位置組合？"""
INP = "第一行一個整數 N。\n接下來 N 行，每行兩個不同的整數 s t，表示路口 s 與路口 t 之間有一條隧道。路口從 1 開始連續編號，最大的編號就是路口總數。"
OUT = "輸出一行兩個整數：最少的逃生口數量、組合數。"
LIM = "1 ≤ N ≤ 1800；同一對路口之間最多一條隧道；保證組合數小於 2^63。"
SOL = """
import sys
data = list(map(int, sys.stdin.read().split()))
n = max(data[1:])
near = [[] for _ in range(n + 1)]
for s, t in zip(data[1::2], data[2::2]):
    near[s].append(t)
    near[t].append(s)

# 找出割點：移除後會讓其他路口不連通的路口
order, low = [0] * (n + 1), [0] * (n + 1)
cut = [False] * (n + 1)
order[1] = low[1] = clock = 1
roots = 0
stack = [(1, 0, iter(near[1]))]
while stack:
    u, parent, it = stack[-1]
    for v in it:
        if v == parent:
            continue
        if order[v]:
            low[u] = min(low[u], order[v])
        else:
            clock += 1
            order[v] = low[v] = clock
            stack.append((v, u, iter(near[v])))
            break
    else:
        stack.pop()
        if parent:
            low[parent] = min(low[parent], low[u])
            if parent == 1:
                roots += 1
            elif low[u] >= order[parent]:
                cut[parent] = True
cut[1] = roots > 1

if not any(cut):
    print(2, n * (n - 1) // 2)
else:
    # 拿掉所有割點後，只和一個割點相鄰的區塊必須有自己的逃生口
    seen = [False] * (n + 1)
    shafts, ways = 0, 1
    for s in range(1, n + 1):
        if cut[s] or seen[s]:
            continue
        seen[s] = True
        todo, size, border = [s], 0, set()
        while todo:
            u = todo.pop()
            size += 1
            for v in near[u]:
                if cut[v]:
                    border.add(v)
                elif not seen[v]:
                    seen[v] = True
                    todo.append(v)
        if len(border) == 1:
            shafts += 1
            ways *= size
    print(shafts, ways)
"""
FIXED = [
    "6\n1 2\n2 3\n3 1\n3 4\n4 5\n4 6\n",
    "1\n2 1\n",
    "5\n1 2\n2 3\n3 4\n4 5\n5 1\n",
    "2\n1 2\n2 3\n",
]
N_BIG = 3


def gen(r, big):
    edges = set()

    def join(a, b):
        if a != b:
            edges.add((min(a, b), max(a, b)))

    if big:
        n = r.randint(500, 700)
        for i in range(n):
            join(i, (i + 1) % n)
        for _ in range(300):
            join(r.randrange(n), r.randrange(n))
        if r.random() < 0.75:
            for _ in range(r.randint(100, 300)):       # 外接的樹狀隧道
                join(n, r.randrange(n))
                n += 1
            for _ in range(r.randint(5, 20)):          # 外接的環，大小有限，組合數才不會太大
                k = r.randint(2, 8)
                ring = [r.randrange(n)] + list(range(n, n + k))
                n += k
                for i in range(k + 1):
                    join(ring[i], ring[(i + 1) % (k + 1)])
    else:
        n = r.randint(2, 7)
        for i in range(1, n):
            join(i, r.randrange(i))
        for _ in range(r.choice([0, 1, 1, 2, 3, 6])):
            join(r.randrange(n), r.randrange(n))
    name = list(range(1, n + 1))
    r.shuffle(name)
    lines = [f"{name[a]} {name[b]}" if r.random() < 0.5 else f"{name[b]} {name[a]}" for a, b in sorted(edges)]
    r.shuffle(lines)
    return f"{len(lines)}\n" + "\n".join(lines) + "\n"


def brute(s):
    from itertools import combinations
    v = list(map(int, s.split()))
    edges = list(zip(v[1::2], v[2::2]))
    n = max(v[1:])
    groups = []                                # 每個路口坍塌後，剩下的各個連通區塊
    for dead in range(1, n + 1):
        parts = [{i} for i in range(1, n + 1) if i != dead]
        for a, b in edges:
            if dead not in (a, b):
                x = next(p for p in parts if a in p)
                y = next(p for p in parts if b in p)
                if x is not y:
                    parts.remove(y)
                    x |= y
        groups += parts
    for k in range(n + 1):
        c = sum(all(g & set(pick) for g in groups) for pick in combinations(range(1, n + 1), k))
        if c:
            return f"{k} {c}"
