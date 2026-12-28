EN = "Low Power"
TITLE = "電池分配"
DIFF = 2
STORY = """有 n 台機器，每台機器有 2 個晶片，每個晶片要裝 k 顆電池。手上剛好有 2nk 顆電池，全部都要裝上去。
一個晶片的輸出等於它那 k 顆電池裡電量最小的值。一台機器的落差是它兩個晶片輸出的差 (取絕對值)。
請安排所有電池，讓 n 台機器中最大的落差越小越好，並求出這個最小值。"""
INP = """第一行兩個整數 n、k。
第二行 2nk 個整數，為每顆電池的電量。"""
OUT = "輸出一個整數，代表最大落差的最小可能值。"
LIM = "n, k ≥ 1；2nk ≤ 1800；1 ≤ 電量 ≤ 10^9。"
SOL = """
n, k = map(int, input().split())
p = sorted(map(int, input().split()))


# 由小到大掃描：能配對就把相鄰兩顆當成一台機器的兩個最小值，否則這顆要塞進前面的機器
def ok(d):
    i = done = 0
    while done < n:
        if i > 2 * k * done or i + 1 >= len(p):
            return False
        if p[i + 1] - p[i] <= d:
            done += 1
            i += 2
        else:
            i += 1
    return True


lo, hi = 0, p[-1] - p[0]
while lo < hi:
    mid = (lo + hi) // 2
    if ok(mid):
        hi = mid
    else:
        lo = mid + 1
print(lo)
"""
FIXED = [
    "2 2\n10 3 25 4 18 40 9 17\n",
    "1 1\n8 3\n",
    "3 1\n1 100 2 90 50 57\n",
    "1 3\n7 7 7 7 7 7\n",
]


def gen(r, big):
    if big:
        n, k = r.choice([(30, 30), (300, 3), (900, 1), (100, 9)])
        top = 10 ** 9
    else:
        n, k = r.choice([(1, 1), (1, 2), (1, 3), (2, 1), (2, 2), (3, 1), (4, 1), (2, 2), (2, 3), (3, 2)])
        top = r.choice([5, 20, 100])
    return f"{n} {k}\n" + " ".join(str(r.randint(1, top)) for _ in range(2 * n * k)) + "\n"


N_BIG = 3


def brute(s):
    # 枚舉每一種分法：每次決定含有第一顆未用電池的那台機器怎麼裝
    from itertools import combinations
    n, k, *p = map(int, s.split())
    memo = {}

    def go(left):
        if not left:
            return 0
        if left not in memo:
            best = 10 ** 18
            for a in combinations(left[1:], k - 1):
                rest = [x for x in left[1:] if x not in a]
                one = min(p[i] for i in (left[0],) + a)
                for b in combinations(rest, k):
                    gap = abs(one - min(p[i] for i in b))
                    if gap < best:
                        best = min(best, max(gap, go(tuple(x for x in rest if x not in b))))
            memo[left] = best
        return memo[left]

    return str(go(tuple(range(len(p)))))
