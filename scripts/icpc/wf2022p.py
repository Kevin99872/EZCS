EN = "Turning Red"
TITLE = "按鈕與三色燈"
DIFF = 2
STORY = """有 l 盞燈和 b 個按鈕。每盞燈是紅 (R)、綠 (G)、藍 (B) 其中一種顏色。
每個按鈕控制若干盞燈，按一下，它控制的每盞燈都會變色一次：紅變綠、綠變藍、藍變紅。
同一個按鈕可以按很多次，每盞燈最多被兩個按鈕控制，也可能沒有任何按鈕控制它。
請求出最少總共要按幾下，才能讓所有燈同時是紅色。"""
INP = """第一行兩個整數 l、b。
第二行一個長度為 l 的字串，只含 R、G、B，第 i 個字元是第 i 盞燈一開始的顏色。
接下來 b 行，每行描述一個按鈕：先是一個整數 k，再來是 k 個互不相同的整數，表示它控制的燈的編號 (從 1 開始)。"""
OUT = "輸出最少的按鈕次數。如果不可能讓所有燈都變成紅色，輸出 impossible。"
LIM = "1 ≤ l ≤ 1500；0 ≤ b ≤ 2l；1 ≤ k ≤ l；每個燈號在所有按鈕中合計最多出現兩次。"
SOL = """
import sys


def solve():
    l, b = map(int, input().split())
    color = input().strip()
    owner = [[] for _ in range(l)]
    for i in range(b):
        for x in list(map(int, input().split()))[1:]:
            owner[x - 1].append(i)
    # 每個按鈕只需考慮按 0、1、2 下；兩個按鈕共用一盞燈就連一條邊，知道一個就能推出另一個
    fixed = [None] * b
    adj = [[] for _ in range(b)]
    for i in range(l):
        need = -"RGB".index(color[i]) % 3
        o = owner[i]
        if not o:
            if need:
                return "impossible"
        elif len(o) == 1:
            if fixed[o[0]] not in (None, need):
                return "impossible"
            fixed[o[0]] = need
        else:
            adj[o[0]].append((o[1], need))
            adj[o[1]].append((o[0], need))
    seen = [False] * b
    total = 0
    for s in range(b):
        if seen[s]:
            continue
        best = None
        for start in range(3):      # 每個連通塊枚舉第一個按鈕的次數
            val = {s: start}
            stack = [s]
            ok = True
            while stack and ok:
                v = stack.pop()
                if fixed[v] not in (None, val[v]):
                    ok = False
                for u, need in adj[v]:
                    want = (need - val[v]) % 3
                    if u not in val:
                        val[u] = want
                        stack.append(u)
                    elif val[u] != want:
                        ok = False
            if ok:
                c = sum(val.values())
                best = c if best is None else min(best, c)
        if best is None:
            return "impossible"
        total += best
        stack = [s]
        seen[s] = True
        while stack:
            for u, _ in adj[stack.pop()]:
                if not seen[u]:
                    seen[u] = True
                    stack.append(u)
    return total


print(solve())
"""
FIXED = [
    "5 3\nBRGRG\n3 1 2 3\n2 3 4\n1 5\n",
    "3 3\nGRR\n2 1 2\n2 2 3\n2 1 3\n",
    "2 1\nRG\n1 1\n",
    "2 0\nRR\n",
]
N_BIG = 2


def gen(r, big):
    l, b = (1500, r.choice([700, 1100])) if big else (r.randint(1, 6), r.randint(0, 5))
    press = [r.randint(0, 2) for _ in range(b)]
    btn = [[] for _ in range(b)]
    col = []
    for i in range(1, l + 1):
        k = min(b, 2 if big and r.random() < 0.97 else r.randint(0, 2))
        if big and k == 2:
            a = r.randrange(b)
            own = [a, (a + r.randint(1, 5)) % b]
        else:
            own = r.sample(range(b), k)
        for o in own:
            btn[o].append(i)
        col.append("RGB"[-sum(press[o] for o in own) % 3])
    btn = [x for x in btn if x]
    if not big and r.random() < 0.3:
        col[r.randrange(l)] = r.choice("RGB")
    for x in btn:
        r.shuffle(x)
    return "\n".join([f"{l} {len(btn)}", "".join(col)] + [" ".join(map(str, [len(x)] + x)) for x in btn]) + "\n"


def brute(s):
    from itertools import product
    lines = s.split("\n")
    l, b = map(int, lines[0].split())
    btn = [list(map(int, x.split()))[1:] for x in lines[2:2 + b]]
    best = None
    for times in product(range(3), repeat=b):
        c = ["RGB".index(ch) for ch in lines[1]]
        for t, x in zip(times, btn):
            for i in x:
                c[i - 1] += t
        if all(v % 3 == 0 for v in c) and (best is None or sum(times) < best):
            best = sum(times)
    return "impossible" if best is None else str(best)
