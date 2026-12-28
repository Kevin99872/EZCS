EN = "Quests"
TITLE = "任務順序與經驗值加成"
DIFF = 3
STORY = """遊戲裡有 n 個任務，每個任務都要剛好完成一次，順序由你決定。一開始經驗值是 0，經驗值每累積 v 點就升一級，
也就是經驗值為 E 時，等級是 E ÷ v 取整數部分。

第 i 個任務有基本經驗值 x_i 和建議等級 d_i：
開始這個任務時，如果等級已經達到 d_i 以上，完成後獲得 x_i 點；如果等級低於 d_i，則可以獲得 c × x_i 點。
請求出完成所有任務後，最多可以有多少經驗值。"""
INP = """第一行三個整數 n、v、c。
接下來 n 行，每行兩個整數 x_i d_i。"""
OUT = "輸出最多可以獲得的總經驗值。"
LIM = "1 ≤ n ≤ 1500；1 ≤ v ≤ 2000；2 ≤ c ≤ 2000；1 ≤ x_i ≤ 2000；1 ≤ d_i ≤ 1000000。"
SOL = """
n, v, c = map(int, input().split())
q = [tuple(map(int, input().split())) for _ in range(n)]
# 想拿加成的任務先做，其餘最後做。加成任務之間依「最晚完成時的經驗值」排序
q.sort(key=lambda t: t[1] * v + c * t[0])
# reach 的第 s 個位元為 1，代表已選的加成任務 x 總和可以是 s (此時經驗值為 c * s)
reach = 1
for x, d in q:
    limit = (d * v + c - 1) // c    # c * s < d * v 才拿得到加成
    if limit >= reach.bit_length():
        reach |= reach << x
    else:
        reach |= (reach & ((1 << limit) - 1)) << x
print(sum(x for x, d in q) + (c - 1) * (reach.bit_length() - 1))
"""
FIXED = [
    "4 5 3\n4 2\n1 1\n6 3\n2 1\n",
    "1 2000 2\n7 1\n",
    "3 1 10\n5 1\n5 1\n3 1\n",
]
N_BIG = 2


def gen(r, big):
    if big:
        n, v, c = 1500, r.randint(1000, 2000), r.choice([2, 3, r.randint(100, 2000)])
        top = max(1, min(1000000, 1100 * n * c // v))
        rows = [(r.randint(1, 2000), r.randint(1, top)) for _ in range(n)]
    else:
        n, v, c = r.randint(1, 5), r.randint(1, 8), r.randint(2, 5)
        m = r.choice([4, 12])
        rows = [(r.randint(1, m), r.randint(1, r.choice([2, 6, 15]))) for _ in range(n)]
    return "\n".join([f"{n} {v} {c}"] + [f"{x} {d}" for x, d in rows]) + "\n"


def brute(s):
    from itertools import permutations
    n, v, c, *a = map(int, s.split())
    best = 0
    for order in permutations(range(n)):
        e = 0
        for i in order:
            x, d = a[2 * i], a[2 * i + 1]
            e += x if e // v >= d else c * x
        best = max(best, e)
    return str(best)
