EN = "Walking on Sunshine"
TITLE = "避開刺眼陽光的路線"
DIFF = 1
STORY = """在平面座標上，x 往東增加、y 往北增加，太陽在正南方。你要從 (xc, yc) 走到 (xa, ya)，可以往任意方向走，也可以隨時轉彎。

只要前進方向帶有往南的分量 (y 正在變小)，陽光就會刺眼；往正東、正西、或任何帶有往北分量的方向走都不會。
地面上有 n 個邊與座標軸平行的矩形遮蔭區，在遮蔭區裡 (包含邊界) 不管往哪個方向走都不會刺眼。

請求出最少要在刺眼的狀態下走多長的距離。可以證明答案一定是整數。"""
INP = """第一行五個整數 n xc yc xa ya。
接下來 n 行，每行四個整數 x1 y1 x2 y2，表示一個遮蔭區的西南角 (x1, y1) 和東北角 (x2, y2)。遮蔭區彼此不相交也不接觸。"""
OUT = "輸出一個整數，表示刺眼狀態下的最短行走距離。"
LIM = "0 ≤ n ≤ 500；所有座標介於 −1000000 到 1000000；x1 < x2；y1 < y2。"
SOL = """
n, xc, yc, xa, ya = map(int, input().split())
shade = []
for _ in range(n):
    x1, y1, x2, y2 = map(int, input().split())
    shade.append((y2, y1))
# 往東西和往北走都免費，所以隨時可以走到任何遮蔭區的上緣再穿過去。
# 只要某個高度有任何一個遮蔭區涵蓋，往南通過那個高度就不用花費
shade.sort(reverse=True)
y = yc
total = 0
for high, low in shade:
    if y <= ya:
        break
    if low < y:
        total += max(0, y - max(high, ya))
        y = low
print(total + max(0, y - ya))
"""
FIXED = [
    "3 0 12 4 1\n6 8 9 10\n-3 4 -1 9\n2 -5 7 2\n",
    "0 -3 -7 5 -9\n",
    "1 5 0 2 6\n0 1 3 4\n",
]
N_BIG = 2


def gen(r, big):
    size = 1000000 if big else 5
    n = 500 if big else r.randint(0, 4)
    rects = []
    for _ in range(n):
        for _ in range(50):
            a, b = r.randint(-size, size - 1), r.randint(-size, size - 1)
            w, h = (r.randint(1, 60000), r.randint(1, 5000)) if big else (r.randint(1, 4), r.randint(1, 4))
            c, d = min(size, a + w), min(size, b + h)
            if all(c < p or q < a or d < s or t < b for p, s, q, t in rects):
                rects.append((a, b, c, d))
                break
    p = [r.randint(-size, size) for _ in range(4)]
    if r.random() < 0.8 and p[1] < p[3] or big:
        p[1], p[3] = max(p[1], p[3]), min(p[1], p[3])
    if big:
        p[1], p[3] = r.randint(900000, size), -r.randint(900000, size)
    return "\n".join([" ".join(map(str, [len(rects)] + p))] + [" ".join(map(str, x)) for x in rects]) + "\n"


def brute(s):
    # 在整數格點上做 0-1 最短路：只有遮蔭區外往南的一格要花 1
    from collections import deque
    v = list(map(int, s.split()))
    n, a, b, c, d = v[:5]
    rect = [v[5 + 4 * i:9 + 4 * i] for i in range(n)]
    lo, hi = min([a, b, c, d] + v[5:]) - 1, max([a, b, c, d] + v[5:]) + 1
    dist = {(a, b): 0}
    todo = deque([(a, b)])
    while todo:
        x, y = todo.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            p = (x + dx, y + dy)
            if lo <= p[0] <= hi and lo <= p[1] <= hi:
                pay = dy < 0 and not any(x1 <= x <= x2 and y1 <= y - 1 and y <= y2 for x1, y1, x2, y2 in rect)
                if dist[x, y] + pay < dist.get(p, 10 ** 9):
                    dist[p] = dist[x, y] + pay
                    (todo.append if pay else todo.appendleft)(p)
    return str(dist[c, d])
