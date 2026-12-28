EN = "Silly Sort"
TITLE = "最省成本的交換排序"
DIFF = 2
STORY = """給你一列互不相同的正整數。每次可以選任意兩個位置，把上面的兩個數交換，成本是這兩個數的和。
請求出把整列由小到大排好，所需的最小總成本。"""
INP = """第一行一個整數 n。
第二行 n 個互不相同的整數。"""
OUT = "輸出最小總成本；原本就排好時輸出 0。"
LIM = "2 ≤ n ≤ 999；每個數介於 1 到 999。"
SOL = """
input()
a = list(map(int, input().split()))
goal = {v: i for i, v in enumerate(sorted(a))}
low = min(a)
seen = set()
cost = 0
for v in a:
    # 找出 v 所在的循環
    ring = []
    while v not in seen:
        seen.add(v)
        ring.append(v)
        v = a[goal[v]]
    if len(ring) > 1:
        total, small, size = sum(ring), min(ring), len(ring)
        # 用循環內最小的數逐一歸位，或先借用整列最小的數
        cost += min(total + small * (size - 2), total + small + low * (size + 1))
print(cost)
"""
FIXED = [
    "5\n4 9 2 7 5\n",
    "2\n3 8\n",
    "6\n1 60 50 70 80 2\n",
    "7\n1 95 91 92 93 94 90\n",
]


def gen(r, big):
    if big:
        a = list(range(1, 1000))
        r.shuffle(a)
    else:
        n = r.choice([2, 3, 4, 4, 5, 5, 6])
        a = r.sample(range(1, 10), n) if r.random() < 0.5 else [r.randint(1, 3)] + r.sample(range(20, 40), n - 1)
        if r.random() < 0.6:
            r.shuffle(a)
    return f"{len(a)}\n" + " ".join(map(str, a)) + "\n"


def brute(s):
    # 以整列的排列當狀態，用 Dijkstra 演算法找最小成本
    import heapq
    start = tuple(map(int, s.split()[1:]))
    goal = tuple(sorted(start))
    best, heap = {start: 0}, [(0, start)]
    while heap:
        c, p = heapq.heappop(heap)
        if p == goal:
            return str(c)
        if c > best[p]:
            continue
        for i in range(len(p)):
            for j in range(i):
                q = list(p)
                q[i], q[j] = q[j], q[i]
                q = tuple(q)
                if c + p[i] + p[j] < best.get(q, 10 ** 9):
                    best[q] = c + p[i] + p[j]
                    heapq.heappush(heap, (best[q], q))
