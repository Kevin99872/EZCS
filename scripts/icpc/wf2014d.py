EN = "Game Strategy"
TITLE = "逼對手走到目標"
DIFF = 2
STORY = """棋盤上有 n 個位置，用前 n 個小寫字母表示。每個位置都有一些選項，每個選項是一個位置的集合。
甲、乙兩人移動同一顆棋子。每一回合先由甲在目前位置的選項中挑一個集合，再由乙從這個集合裡挑一個位置，把棋子移過去。
甲希望棋子到達目標位置，而且回合數越少越好；乙則盡量避免，避不了就盡量拖延。
請對每一組起點 p 和目標 q，求出雙方都採取最佳策略時，甲保證能到達 q 的最少回合數。起點就是目標時為 0；甲無法保證到達時為 -1。"""
INP = """第一行一個整數 n。
接下來 n 行依序是位置 a、b、c、... 的選項：先是一個整數 m，後面接 m 個不同的字串，每個字串是一個選項，由集合中的位置字母依字母順序組成，不會是空的，字母也不重複。"""
OUT = "共 n 行，每行 n 個以一個空白分隔的整數。第 i 行第 j 個是從第 i 個位置出發、以第 j 個位置為目標的答案。"
LIM = "1 ≤ n ≤ 25；每個位置至少有 1 個選項；所有選項總數不超過 1000。"
SOL = """
n = int(input())
opts = []
for _ in range(n):
    opts.append([sum(1 << (ord(c) - 97) for c in w) for w in input().split()[1:]])
ans = [[-1] * n for _ in range(n)]
for q in range(n):
    ans[q][q] = 0
    won, step = 1 << q, 0          # won：已確定能在 step 回合內到達 q 的位置
    while True:
        step += 1
        new = [p for p in range(n) if not won >> p & 1 and any(s & ~won == 0 for s in opts[p])]
        if not new:
            break
        for p in new:
            ans[p][q] = step
            won |= 1 << p
for row in ans:
    print(*row)
"""
FIXED = [
    "4\n2 bc d\n1 c\n2 a bd\n1 d\n",
    "1\n1 a\n",
    "3\n1 abc\n1 abc\n1 abc\n",
    "5\n1 b\n1 c\n1 d\n1 e\n1 a\n",
]


def gen(r, big):
    n = 25 if big else r.randint(1, 5)
    abc = "abcdefghijklmnopqrstuvwxyz"[:n]
    rows = []
    for _ in range(n):
        opts = set()
        for _ in range(r.randint(20, 40) if big else r.randint(1, 3)):
            k = r.randint(4, 20) if big and r.random() < 0.95 else r.randint(1, min(n, 3))
            opts.add("".join(sorted(r.sample(abc, k))))
        opts = sorted(opts)
        r.shuffle(opts)
        rows.append(f"{len(opts)} {' '.join(opts)}\n")
    return f"{n}\n" + "".join(rows)


N_BIG = 2


def brute(s):
    # 直接照定義遞迴：能否在 k 回合內逼到目標，k 由 0 開始試
    from functools import lru_cache
    lines = s.strip().split("\n")
    n = int(lines[0])
    opts = {chr(97 + i): lines[i + 1].split()[1:] for i in range(n)}

    @lru_cache(None)
    def win(p, q, k):
        return p == q or k > 0 and any(all(win(x, q, k - 1) for x in w) for w in opts[p])

    return "\n".join(" ".join(str(next((k for k in range(n + 1) if win(p, q, k)), -1)) for q in opts) for p in opts)
