EN = "Ship Traffic"
TITLE = "橫越航道的空檔"
DIFF = 3
STORY = """海峽中有 n 條東西向的航道，由南到北依序緊鄰，每條寬 w 公尺。同一條航道的船都朝同一方向，所有船的速度都是每秒 u 公尺。
渡輪停在第 1 條航道的南緣，出發後沿著一條南北向的直線以每秒 v 公尺往北走，依序穿過所有航道，不會停下。渡輪的大小忽略不計，船有長度但寬度忽略不計。
渡輪從進入某條航道到離開該航道的期間，那條航道裡不能有任何船的任何部分壓在這條直線上；船剛好在進入或離開的瞬間碰到直線的邊緣是可以的。
渡輪的出發時刻必須在 t1 到 t2 秒之間 (含兩端，不必是整數)。請找出最長的一段連續時間，使得在這段時間內的任何時刻出發都能安全通過。
設這段時間長 d 秒。d×u×v 一定是整數，請輸出這個整數。"""
INP = """第一行六個整數 n、w、u、v、t1、t2。
接下來 n 行依序是第 1 到第 n 條航道：先是一個字母，E 代表船往東、W 代表船往西；再來是船數 m，後面接 m 組整數 l p，l 是船的長度，p 是時刻 0 時船頭 (前進方向的那一端) 的位置。
位置以渡輪的路線為 0，東邊為正、西邊為負。同一條航道的船依 p 由小到大排列，彼此不重疊也不相碰。"""
OUT = "輸出 d×u×v；如果沒有長度大於 0 的時段，輸出 0。"
LIM = "1 ≤ n ≤ 1000；1 ≤ w ≤ 1000；1 ≤ u, v ≤ 100；0 ≤ t1 < t2 ≤ 1000000；1 ≤ l ≤ 1000；-1000000 ≤ p ≤ 1000000；所有航道的船數總和為 1 到 1000。"
SOL = """
n, w, u, v, t1, t2 = map(int, input().split())
# 時間全部乘上 u*v，計算過程都是整數
bad = []
for i in range(n):
    d, m, *a = input().split()
    a = list(map(int, a))
    for l, p in zip(a[::2], a[1::2]):
        head = (-p if d == "E" else p) * v           # 船頭碰到直線的時刻
        bad.append((head - (i + 1) * w * u, head + l * v - i * w * u))
bad.sort()
pos, end, best = t1 * u * v, t2 * u * v, 0
for a, b in bad:
    best = max(best, min(a, end) - pos)
    pos = max(pos, b)
best = max(best, end - pos)
print(best)
"""
FIXED = [
    "2 10 2 5 0 20\nE 2 6 -30 4 -8\nW 1 8 24\n",
    "1 5 1 1 0 10\nW 1 3 -50\n",
    "1 1000 1 1 0 100\nE 1 5 -20\n",
    "3 4 3 2 1 9\nE 0\nW 2 3 6 2 12\nE 1 5 -40\n",
]


def _lane(r, m, span, most):
    # 依序由西往東放船，船頭位置與長度都取整數且彼此不相碰
    d = r.choice("EW")
    while True:
        ps = sorted(r.sample(range(-span, span + 1), m))
        ships = [(r.randint(1, most), p) for p in ps]
        ok = all((q - l2 > p) if d == "E" else (p + l1 < q) for (l1, p), (l2, q) in zip(ships, ships[1:]))
        if ok:
            return " ".join([d, str(m)] + [f"{l} {p}" for l, p in ships])


def gen(r, big):
    if big:
        n, m = r.choice([(5, 200), (50, 20), (1000, 1)])
        w, u, v = r.randint(5, 40), r.randint(5, 20), r.randint(15, 40)
        t2 = r.randint(60000, 100000) if n < 1000 else r.randint(20000, 40000)
        return f"{n} {w} {u} {v} {r.randint(0, 50)} {t2}\n" + "".join(
            _lane(r, m, 1000000, 40 if m == 200 else 900) + "\n" for _ in range(n))
    n, w, u, v = r.randint(1, 3), r.randint(1, 5), r.randint(1, 3), r.randint(1, 3)
    a = r.randint(0, 5)
    ms = [r.randint(0, 2) for _ in range(n)]
    if not sum(ms):
        ms[0] = 1
    return f"{n} {w} {u} {v} {a} {a + r.randint(1, 20)}\n" + "".join(
        _lane(r, m, 30, 6) + "\n" for m in ms)


N_BIG = 3


def brute(s):
    # 把時間切成 1/(uv) 秒的小段，取每段中點實際檢查每條航道
    from fractions import Fraction
    lines = s.strip().split("\n")
    n, w, u, v, t1, t2 = map(int, lines[0].split())
    lanes = []
    for line in lines[1:]:
        d, _, *a = line.split()
        a = list(map(int, a))
        lanes.append((d, list(zip(a[::2], a[1::2]))))
    best = run = 0
    for x in range(t1 * u * v, t2 * u * v):
        t, ok = Fraction(2 * x + 1, 2 * u * v), True
        for i, (d, ships) in enumerate(lanes):
            enter, leave = t + Fraction(i * w, v), t + Fraction((i + 1) * w, v)
            for l, p in ships:
                if d == "E":                 # 船往東，掃過的範圍是 [進入時的船尾, 離開時的船頭]
                    lo, hi = p - l + u * enter, p + u * leave
                else:
                    lo, hi = p - u * leave, p + l - u * enter
                ok = ok and not lo <= 0 <= hi
        run = run + 1 if ok else 0
        best = max(best, run)
    return str(best)
