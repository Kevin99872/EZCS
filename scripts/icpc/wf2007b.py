EN = "Containers"
TITLE = "貨櫃最少堆數"
DIFF = 2
STORY = """貨櫃一個接一個送達，每個貨櫃標有一個大寫字母，代表要裝上哪一艘船。
貨櫃送達時，必須立刻放到某一堆的最上面，或是另開新的一堆；放好之後就不能再搬動。每堆的高度沒有上限。
全部送達之後才開始裝船，依 A、B、C… 的順序一艘一艘裝。裝每一艘船時，只能從各堆的最上面拿走屬於這艘船的貨櫃，不能移開其他貨櫃。
請問至少需要幾堆，才能順利裝完所有的船？"""
INP = "一行由大寫字母組成的字串，依送達順序列出每個貨櫃的字母。"
OUT = "輸出一個整數，代表最少的堆數。"
LIM = "字串長度 1 到 1000。"
SOL = """
s = input().strip()
tops = []
for c in s:
    # 放到最上面的字母不小於 c 的堆中，字母最小的那一堆
    fit = [i for i, t in enumerate(tops) if t >= c]
    if fit:
        tops[min(fit, key=lambda i: tops[i])] = c
    else:
        tops.append(c)
print(len(tops))
"""
FIXED = [
    "BDACB\n",
    "Q\n",
    "ZYXXWA\n",
    "ACEHKTZ\n",
]


def gen(r, big):
    k = 26 if big else r.randint(1, 7)
    n = 1000 if big else r.randint(1, 7)
    s = [chr(65 + r.randrange(k)) for _ in range(n)]
    if big:                                    # 大致由大到小，答案才不會總是 26
        s = sorted(s, reverse=True)
        for _ in range(12):
            i, j = r.randrange(n), r.randrange(n)
            s[i], s[j] = s[j], s[i]
    return "".join(s) + "\n"


N_BIG = 2


def brute(s):
    s = s.strip()

    def go(i, piles):
        if i == len(s):                        # 實際模擬裝船
            piles = [list(p) for p in piles]
            for ship in sorted(set(s)):
                for p in piles:
                    while p and p[-1] == ship:
                        p.pop()
                if any(ship in p for p in piles):
                    return 99
            return len(piles)
        best = go(i + 1, piles + (s[i],))
        for k, p in enumerate(piles):
            best = min(best, go(i + 1, piles[:k] + (p + s[i],) + piles[k + 1:]))
        return best

    return str(go(0, ()))
