EN = "Workshops"
TITLE = "課程與教室分配"
DIFF = 2
STORY = """下午 14:00 有 w 場課程同時開始，每場有參加人數 p 與長度 d 分鐘。
另外租了 r 間教室，每間有座位數 s 與必須清空的時刻；所有教室都從 14:00 起可以使用。
一間教室最多安排一場課程，而且座位數要不少於參加人數，課程也要在清空時刻以前結束 (剛好同時可以)。
沒有分到教室的課程只能改到戶外。請先讓戶外課程的場數最少，再讓戶外課程的總人數最少。"""
INP = """第一行一個整數 w，接下來 w 行，每行兩個整數 p d。
再下一行一個整數 r，接下來 r 行，每行為座位數 s 與清空時刻 hh:mm (24 小時制，時與分都是兩位數)。"""
OUT = "輸出一行兩個整數：戶外課程的場數、戶外課程的總人數。"
LIM = "1 ≤ w ≤ 1000；1 ≤ r ≤ 1000；1 ≤ p, s ≤ 100；1 ≤ d ≤ 300；清空時刻在 14:01 到 23:59 之間。"
SOL = """
from bisect import bisect_right, insort
work = []
for _ in range(int(input())):
    p, d = map(int, input().split())
    work.append((d, p))
work.sort()
rooms = []
for _ in range(int(input())):
    s, t = input().split()
    rooms.append((int(t[:2]) * 60 + int(t[3:]) - 14 * 60, int(s)))
rooms.sort()
# 從最早清空的教室開始，選坐得下的課程中人數最多的一場
pool, i = [], 0
for limit, seats in rooms:
    while i < len(work) and work[i][0] <= limit:
        insort(pool, work[i][1])
        i += 1
    k = bisect_right(pool, seats)
    if k:
        pool.pop(k - 1)
left = pool + [p for _, p in work[i:]]
print(len(left), sum(left))
"""
FIXED = [
    "3\n25 90\n40 60\n10 200\n2\n40 15:30\n30 16:00\n",
    "1\n10 60\n1\n10 15:00\n",
    "2\n10 61\n11 5\n2\n10 15:00\n10 23:59\n",
]


def gen(r, big):
    if big:
        w, k, ps, ds = 1000, 1000, (1, 100), (1, 300)
    else:
        w, k, ps, ds = r.randint(1, 5), r.randint(1, 5), (1, r.choice([4, 9, 100])), (1, r.choice([5, 90, 300]))
    out = [str(w)] + [f"{r.randint(*ps)} {r.randint(*ds)}" for _ in range(w)] + [str(k)]
    for _ in range(k):
        t = 14 * 60 + r.randint(1, min(599, ds[1] + 5))
        out.append(f"{r.randint(*ps)} {t // 60:02d}:{t % 60:02d}")
    return "\n".join(out) + "\n"


def brute(s):
    tok = s.split()
    w = int(tok[0])
    work = [(int(tok[1 + 2 * i]), int(tok[2 + 2 * i])) for i in range(w)]
    rest = tok[2 * w + 2:]
    rooms = []
    for a, b in zip(rest[::2], rest[1::2]):
        h, m = b.split(":")
        rooms.append((int(a), (int(h) - 14) * 60 + int(m)))

    def go(i, used):                           # 每場課程試遍所有教室
        if i == w:
            return 0, 0
        p, d = work[i]
        a, b = go(i + 1, used)
        best = (a + 1, b + p)
        for j, (seat, limit) in enumerate(rooms):
            if j not in used and seat >= p and limit >= d:
                best = min(best, go(i + 1, used | {j}))
        return best

    return "%d %d" % go(0, frozenset())
