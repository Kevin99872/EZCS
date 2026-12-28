EN = "Doing the Container Shuffle"
TITLE = "兩堆貨櫃的期望搬運次數"
DIFF = 2
STORY = """編號 1 到 n 的貨櫃依編號順序逐一卸到地面，每個貨櫃各自以 1/2 的機率放到兩堆其中一堆的最上面。
全部放好之後，要依照指定的順序 a_1, a_2, …, a_n 把貨櫃取走。

要取某個貨櫃時，如果它不在所屬那一堆的最上面，就把壓在它上面的貨櫃從最上面開始一個一個移到另一堆的最上面，
每移一個算搬運一次；等它露出來後把它取走，也算搬運一次。
請求出取走所有貨櫃的搬運次數期望值 (最初的卸貨不計)。"""
INP = """第一行一個整數 n。
第二行 n 個整數 a_1 … a_n，是 1 到 n 的一種排列。"""
OUT = "輸出期望值，固定印到小數點後 1 位 (可以證明答案乘以 2 一定是整數，所以不會有捨入問題)。"
LIM = "1 ≤ n ≤ 3000。"
SOL = """
n = int(input())
a = list(map(int, input().split()))
# 把兩堆頭對頭接成一列，取貨位置就像游標：從上一個貨櫃移到下一個，會經過中間還沒取走的貨櫃。
# 編號比兩者中較小的還大、而且還沒取走的其他貨櫃，剛好各有 1/2 的機率在中間
tree = [0] * (n + 1)


def add(i, v):
    while i <= n:
        tree[i] += v
        i += i & -i


def upto(i):
    s = 0
    while i:
        s += tree[i]
        i -= i & -i
    return s


for i in range(1, n + 1):
    add(i, 1)
twice = 2 * n                       # 期望值的兩倍
left, last = n, n + 1
for x in a:
    add(x, -1)
    left -= 1
    twice += left - upto(min(x, last))
    last = x
print(f"{twice // 2}.{5 * (twice % 2)}")
"""
FIXED = [
    "4\n3 1 4 2\n",
    "1\n1\n",
    "5\n5 4 3 2 1\n",
]
N_BIG = 2


def gen(r, big):
    n = 3000 if big else r.randint(1, 7)
    a = list(range(1, n + 1))
    r.shuffle(a)
    return f"{n}\n" + " ".join(map(str, a)) + "\n"


def brute(s):
    # 列舉 2^n 種擺法，逐一模擬搬運
    n, *a = map(int, s.split())
    total = 0
    for mask in range(1 << n):
        piles = [[], []]
        for x in range(1, n + 1):
            piles[mask >> (x - 1) & 1].append(x)
        for x in a:
            p, o = piles if x in piles[0] else piles[::-1]
            while p[-1] != x:
                o.append(p.pop())
                total += 1
            p.pop()
            total += 1
    return f"{total / 2 ** n:.1f}"
