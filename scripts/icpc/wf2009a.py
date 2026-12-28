EN = "A Careful Approach"
TITLE = "降落時間間隔最大化"
DIFF = 3
STORY = """有 n 架飛機要降落，第 i 架必須在第 a_i 分鐘到第 b_i 分鐘之間 (包含兩端) 的某個時刻降落，時刻可以是任意實數。
飛機的先後順序可以自由安排。請決定每架飛機的降落時刻，讓前後相鄰兩次降落的時間間隔中，最小的那一個越大越好。"""
INP = "第一行一個整數 n。\n接下來 n 行，每行兩個整數 a_i b_i。"
OUT = """輸出最大可能的最小間隔，換算成秒並四捨五入到整數秒，格式為 分:秒，分不補零，秒固定兩位數，例如 3:05。
保證答案的秒數不會剛好是 .5。"""
LIM = "2 ≤ n ≤ 7；0 ≤ a_i ≤ b_i ≤ 1440。"
SOL = """
from itertools import permutations
n = int(input())
planes = [tuple(map(int, input().split())) for _ in range(n)]


def possible(num, den):
    # 間隔 num/den 分鐘是否可行；所有時刻都乘上 den，用整數計算
    for order in permutations(planes):
        t = order[0][0] * den
        for a, b in order[1:]:
            t = max(t + num, a * den)
            if t > b * den:
                break
        else:
            return True
    return False


# 以 1/120 分鐘 (半秒) 為單位二分搜，找出最大的可行值
low, high = 0, 1440 * 120
while low < high:
    mid = (low + high + 1) // 2
    if possible(mid, 120):
        low = mid
    else:
        high = mid - 1
sec = (low + 1) // 2
print(f"{sec // 60}:{sec % 60:02d}")
"""
FIXED = [
    "3\n0 4\n2 9\n3 10\n",
    "2\n5 5\n5 5\n",
    "4\n0 10\n0 10\n0 10\n0 10\n",
    "2\n0 0\n1440 1440\n",
]


def _best(planes):
    """精確答案 (分數)。順序固定時，最佳間隔等於某兩架的 (b_j - a_i) / (j - i) 的最小值"""
    from fractions import Fraction
    from itertools import permutations
    best = Fraction(0)
    for p in permutations(planes):
        if any(p[i][0] > p[j][1] for i in range(len(p)) for j in range(i + 1, len(p))):
            continue
        g = min(Fraction(p[j][1] - p[i][0], j - i) for i in range(len(p)) for j in range(i + 1, len(p)))
        best = max(best, g)
    return best


def gen(r, big):
    while True:
        n = 7 if big else r.randint(2, 5)
        top = 1440 if big else r.choice([6, 30, 200])
        p = []
        for _ in range(n):
            a = r.randint(0, top)
            p.append((a, min(top, a + r.randint(0, top // 2))))
        if not big and r.random() < 0.1:
            p = [(3, 3)] * n
        if (_best(p) * 120) % 2 != 1:          # 避開剛好 .5 秒
            return f"{n}\n" + "".join(f"{a} {b}\n" for a, b in p)


def brute(s):
    v = list(map(int, s.split()))
    x = _best(list(zip(v[1::2], v[2::2]))) * 60
    sec = int(x) + (x - int(x) > 0.5)
    return f"{sec // 60}:{sec % 60:02d}"
