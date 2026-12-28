EN = "Speed Bingo"
TITLE = "搶答賓果的墊底機率"
DIFF = 1
STORY = """n 位玩家玩賓果，每人的卡片上有 k 個數字，同一張卡片上的數字可以重複，不同卡片也可以有相同的數字。
主持人把所有卡片上的 n × k 個數字 (重複的也各算一個) 用完全隨機的順序一個一個唸出來。
每唸出一個數字，只有一個人可以劃掉卡片上的一格：在「卡片上還有這個數字沒劃掉」的玩家中，由編號最小的人劃掉其中一格。

全部唸完時，每個人的卡片剛好都劃完。最後一個數字唸出來時才劃完卡片的那個人就是墊底的人。
設第 i 位玩家墊底的機率是 P_i，請對每位玩家輸出 P_i × n × k 的值，可以證明它一定是整數。"""
INP = """第一行兩個整數 n、k。
接下來 n 行，第 i 行有 k 個整數，是第 i 位玩家卡片上的數字。"""
OUT = "共 n 行，第 i 行輸出整數 P_i × n × k。"
LIM = "1 ≤ n ≤ 100；1 ≤ k ≤ 1000；n × k ≤ 2500；卡片上的數字介於 1 到 1000000。"
SOL = """
n, k = map(int, input().split())
count, last = {}, {}
for i in range(n):
    for x in input().split():
        count[x] = count.get(x, 0) + 1
        last[x] = i                 # 擁有 x 的人之中編號最大的，x 最後一次唸到時由他劃掉
ans = [0] * n
for x in count:                     # 最後唸出的數字是 x 的機率為 count[x] / (n * k)
    ans[last[x]] += count[x]
print("\\n".join(map(str, ans)))
"""
FIXED = [
    "3 3\n5 5 8\n8 2 6\n5 9 2\n",
    "2 2\n4 4\n4 4\n",
    "1 1\n1000000\n",
]


def gen(r, big):
    if big:
        n, k, m = 50, 50, r.choice([400, 1000000])
    else:
        n, k = r.choice([(1, 3), (2, 1), (2, 2), (2, 3), (3, 1), (3, 2), (4, 1), (5, 1), (6, 1)])
        m = r.choice([2, 4, 8])
    return "\n".join([f"{n} {k}"] + [" ".join(str(r.randint(1, m)) for _ in range(k)) for _ in range(n)]) + "\n"


def brute(s):
    # 列舉所有唸出順序並逐步模擬
    from fractions import Fraction
    from itertools import permutations
    v = list(map(int, s.split()))
    n, k = v[:2]
    lose, total = [0] * n, 0
    for order in permutations(v[2:]):
        cards = [v[2 + i * k:2 + i * k + k] for i in range(n)]
        for x in order:
            who = next(i for i in range(n) if x in cards[i])
            cards[who].remove(x)
        lose[who] += 1
        total += 1
    return "\n".join(str(Fraction(c * n * k, total)) for c in lose)
