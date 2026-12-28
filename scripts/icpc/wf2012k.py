EN = "Stacking Plates"
TITLE = "合併盤子堆"
DIFF = 3
STORY = """有 n 堆盤子，每一堆由上到下的直徑都不會變小，這種堆稱為「整齊」。目標是把所有盤子併成一堆整齊的盤子。
每一步可以做下面其中一種操作：
・拆開：把某一堆最上面的若干個盤子 (至少一個，且不是全部) 整疊拿起來，成為新的一堆。
・疊上：把一整堆放到另一整堆的上面。只有在上面那堆最底下的盤子不大於下面那堆最頂端的盤子時才可以。
拆下來的部分不能直接放到別堆上，拆開和疊上各算一步。請求出最少需要幾步。"""
INP = """第一行一個整數 n。
接下來 n 行，每行先是一個整數 h，代表這堆的盤子數，後面接著 h 個整數，為由上到下的直徑，保證由小到大排列 (可以相等)。"""
OUT = "輸出一個整數，代表最少步數；只有一堆時輸出 0。"
LIM = "1 ≤ n ≤ 50；1 ≤ h ≤ 50；1 ≤ 直徑 ≤ 10000。"
SOL = """
n = int(input())
stacks = []
for _ in range(n):
    stacks.append(set(map(int, input().split()[1:])))    # 同一堆的相同直徑不必分開
who = {}
for i, s in enumerate(stacks):
    for v in s:
        who.setdefault(v, []).append(i)
total = sum(len(s) for s in stacks)

# keep[i]：處理到目前的直徑，且這個直徑最底下的盤子來自第 i 堆時，最多可保留幾個原本的相連處
keep = {}
for v in sorted(who):
    group = who[v]
    base = max(keep.values(), default=0)
    new = {}
    for last in group:
        best = base
        for first in group:
            if (first != last or len(group) == 1) and first in keep:
                best = max(best, keep[first] + 1)
        new[last] = best
    keep = new
pieces = total - max(keep.values())
print((pieces - n) + (pieces - 1))
"""
FIXED = [
    "3\n3 2 5 9\n2 5 7\n1 4\n",
    "1\n4 1 1 2 8\n",
    "2\n2 1 2\n3 3 3 4\n",
    "3\n2 1 2\n2 1 2\n2 1 2\n",
]


def gen(r, big):
    if big:
        n, top = 50, r.choice([60, 90, 10000])
        rows = [sorted(r.randint(1, top) for _ in range(r.randint(40, 50))) for _ in range(n)]
    else:
        n = r.randint(1, 4)
        left, rows = 7 - n, []
        top = r.randint(2, 6)
        for _ in range(n):
            h = r.randint(0, min(3, left))
            left -= h
            rows.append(sorted(r.randint(1, top) for _ in range(h + 1)))
    return f"{n}\n" + "".join(f"{len(a)} {' '.join(map(str, a))}\n" for a in rows)


N_BIG = 2


def brute(s):
    # 對所有堆的狀態做廣度優先搜尋
    rows = [tuple(map(int, line.split()[1:])) for line in s.strip().split("\n")[1:]]
    now, seen, step = [tuple(sorted(rows))], {tuple(sorted(rows))}, 0
    while True:
        nxt = []
        for st in now:
            if len(st) == 1:
                return str(step)
            for i, a in enumerate(st):
                rest = st[:i] + st[i + 1:]
                cand = [rest + (a[:c], a[c:]) for c in range(1, len(a))]
                for j, b in enumerate(rest):
                    if a[-1] <= b[0]:
                        cand.append(rest[:j] + rest[j + 1:] + (a + b,))
                for c in cand:
                    c = tuple(sorted(c))
                    if c not in seen:
                        seen.add(c)
                        nxt.append(c)
        now, step = nxt, step + 1
