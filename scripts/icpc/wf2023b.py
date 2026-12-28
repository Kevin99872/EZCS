EN = "Schedule"
TITLE = "輪班表的最短隔離週數"
DIFF = 3
STORY = """公司有 n 個小組，每組剛好 2 個人。每週每組都要派剛好一個人進辦公室，另一個人在家。現在要排 w 週的班表。

任選兩個不同小組的各一個人，假設他們在第 w_1 < w_2 < … < w_k 週同時進辦公室，
這兩個人的隔離週數就是 w_1、每次見面和前一次的間隔 (w_2 − w_1、w_3 − w_2 …)、以及 w + 1 − w_k 之中的最大值；如果從來沒有同時進過辦公室，隔離週數是無限大。
同一組的兩個人不用見面，不列入計算。

整間公司的隔離週數，是所有「不同小組的兩個人」的隔離週數中的最大值。請求出班表排得最好時，整間公司的隔離週數最小是多少。"""
INP = "一行兩個整數 n w。"
OUT = "輸出最小的隔離週數。如果不論怎麼排都是無限大，輸出 infinity。"
LIM = "2 ≤ n ≤ 10000；1 ≤ w ≤ 52。"
SOL = """
from math import comb

n, w = map(int, input().split())
# 隔離週數不超過 d，等同任何連續 d 週內，任兩組的 4 種人員組合都出現過。
# 只要排好前 d 週再重複即可，所以問題變成：長度 d 的 0/1 字串最多能選幾個，使任兩個都湊齊 4 種組合。
# 把每個字串看成集合 (必要時取補集讓它包含第 1 週)，依極值集合論的結果，最多是 C(d-1, d//2-1) 個
d = 2
while d <= w and comb(d - 1, d // 2 - 1) < n:
    d += 1
# d = 2、3 時公式給的是 1，而 n 至少是 2，所以不會誤判
print(d if d <= w else "infinity")
"""
FIXED = [
    "3 9\n",
    "4 4\n",
    "11 7\n",
    "2 4\n",
]
N_BIG = 3
_cache = {}


def gen(r, big):
    if big:
        return f"{r.randint(5000, 10000)} {r.choice([15, 16, 17, 52])}\n"
    return f"{r.choice([2, 3, 4, 5, 8, 10, 11, 12, 15])} {r.randint(1, 9)}\n"


def _most(d, n):
    # 回溯搜尋：長度 d 的字串能不能選出 n 個，任兩個都湊齊 4 種組合
    if (d, n) not in _cache:
        full = (1 << d) - 1

        def pick(chosen, cand):
            if chosen == n:
                return True
            while chosen + len(cand) >= n:
                a, cand = cand[0], cand[1:]
                if pick(chosen + 1, [b for b in cand if a & b and a & ~b and ~a & b and full & ~(a | b)]):
                    return True
            return False

        # 整組兩人互換不影響結果，所以第一個位元固定為 1；依 1 的個數接近一半的優先
        _cache[d, n] = pick(0, sorted(range(1, full + 1, 2), key=lambda v: (abs(2 * bin(v).count("1") - d), v)))
    return _cache[d, n]


def brute(s):
    n, w = map(int, s.split())
    for d in range(1, w + 1):
        if _most(d, n):
            return str(d)
    return "infinity"
