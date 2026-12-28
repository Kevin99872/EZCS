EN = "Infiltration"
TITLE = "最少控制幾個據點"
DIFF = 1
STORY = """有 n 個據點，編號 1 到 n。任兩個不同的據點之間，一定恰好有一方管轄另一方。管轄關係不會傳遞：甲管轄乙、乙管轄丙，不代表甲管轄丙。
你可以佔領一些據點。佔領一個據點後，它自己以及它直接管轄的據點都算在掌控之中。
請找出最少要佔領幾個據點，才能掌控全部的據點，並列出要佔領哪些。
如果有多組個數最少的選法，把每組編號由小到大排好後，選字典序最小的那組 (先比第一個編號，相同再比第二個，依此類推，數字小的優先)。"""
INP = """第一行一個整數 n。
接下來 n 行，每行一個長度為 n 的 01 字串。第 i 行的第 j 個字元是 1，代表據點 i 管轄據點 j；是 0 則代表沒有。
第 i 行的第 i 個字元一定是 0。"""
OUT = """第一行輸出最少的個數 m。
第二行由小到大輸出選到的 m 個編號，以一個空白分隔。"""
LIM = "1 ≤ n ≤ 40。"
SOL = """
from itertools import combinations

n = int(input())
cover = []
for i in range(n):
    row = input().strip()
    cover.append(sum(1 << j for j in range(n) if row[j] == "1") | 1 << i)
full = (1 << n) - 1


# 每次挑掌控最多的據點，至少能解決剩下的一半，所以 n ≤ 40 時答案不會超過 5
def solve():
    for m in range(1, n + 1):
        for pick in combinations(range(n), m - 1):
            got = 0
            for i in pick:
                got |= cover[i]
            for last in range(pick[-1] + 1 if pick else 0, n):
                if got | cover[last] == full:
                    return pick + (last,)


ans = solve()
print(len(ans))
print(*[i + 1 for i in ans])
"""
FIXED = [
    "4\n0100\n0011\n1001\n1000\n",
    "1\n0\n",
    "7\n0110100\n0011010\n0001101\n1000110\n0100011\n1010001\n1101000\n",
    "3\n000\n101\n100\n",
]


def gen(r, big):
    n = 40 if big else r.randint(1, 8)
    g = [[0] * n for _ in range(n)]
    for i in range(n):
        for j in range(i):
            if r.random() < 0.5:
                g[i][j] = 1
            else:
                g[j][i] = 1
    return f"{n}\n" + "".join("".join(map(str, row)) + "\n" for row in g)


N_BIG = 2


def brute(s):
    n, *g = s.split()
    n = int(n)
    best = None
    for mask in range(1, 1 << n):
        own = [i for i in range(n) if mask >> i & 1]
        if all(j in own or any(g[i][j] == "1" for i in own) for j in range(n)):
            if best is None or (len(own), own) < best:
                best = (len(own), own)
    return f"{best[0]}\n" + " ".join(str(i + 1) for i in best[1])
