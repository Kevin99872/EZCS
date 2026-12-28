EN = "Keyboarding"
TITLE = "用方向鍵打字"
DIFF = 2
STORY = """螢幕上有一個 r 列 c 行的虛擬鍵盤，每一格標著它所屬按鍵的字元。同一個字元只有一個按鍵，按鍵可以佔很多格，這些格子一定上下左右相連成一塊。
游標一開始在左上角那一格。你只有五個實體按鈕：上、下、左、右和「選取」。
・按方向鍵時，游標沿著該方向一直移動，停在第一個屬於不同按鍵的格子；如果那個方向上沒有這種格子，游標留在原地。
・按選取時，輸入游標所在按鍵的字元。
字元 * 是結束鍵。請求出依序輸入指定的文字，最後再選取一次結束鍵，最少總共要按幾次實體按鈕。"""
INP = """第一行兩個整數 r、c。
接下來 r 行，每行 c 個字元，只會有大寫字母、數字、減號 - 和星號 *。
最後一行是要輸入的文字，不含星號，長度至少為 1。"""
OUT = "輸出最少的按鈕次數。輸入保證可以完成。"
LIM = "1 ≤ r, c ≤ 25；文字長度 1 到 200。"
SOL = """
r, c = map(int, input().split())
g = "".join(input().strip() for _ in range(r))
text = input().strip() + "*"
size = r * c
go = [[] for _ in range(size)]
for p in range(size):
    y, x = divmod(p, c)
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        a, b = y + dy, x + dx
        while 0 <= a < r and 0 <= b < c:
            if g[a * c + b] != g[p]:
                go[p].append(a * c + b)
                break
            a, b = a + dy, b + dx
# 廣度優先搜尋；typed[p]：到過格子 p 時最多已輸入幾個字，之後字數不更多的狀態都不必再看
typed = [-1] * size
typed[0] = 0
now, step = [(0, 0)], 0
done = False
while not done:
    step += 1
    nxt = []
    for p, k in now:
        if g[p] == text[k]:
            if k + 1 == len(text):
                done = True
                break
            if typed[p] < k + 1:
                typed[p] = k + 1
                nxt.append((p, k + 1))
        for q in go[p]:
            if typed[q] < k:
                typed[q] = k
                nxt.append((q, k))
    now = nxt
print(step)
"""
FIXED = [
    "3 5\nAABBC\nADDDC\nEEF**\nDAF\n",
    "1 2\nX*\nXXX\n",
    "3 4\nPPQQ\nPQQR\nPP**\nRQP\n",
    "2 3\n0-1\n*22\n1-0\n",
]


def gen(r, big):
    while True:
        h, w = (25, 25) if big else (r.randint(1, 4), r.randint(1, 5))
        if h * w < 2:
            continue
        keys = "*" + "".join(r.sample("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-", 37))
        keys = keys[:r.randint(25, 38) if big else r.randint(2, min(7, h * w))]
        # 從隨機種子格往外長，確保每個按鍵都連成一塊
        cells = [(y, x) for y in range(h) for x in range(w)]
        g = dict(zip(r.sample(cells, len(keys)), keys))
        edge = list(g)
        while len(g) < h * w:
            y, x = edge[r.randrange(len(edge))]
            near = [p for p in ((y, x + 1), (y, x - 1), (y + 1, x), (y - 1, x)) if p in cells and p not in g]
            if not near:
                edge.remove((y, x))
                continue
            p = r.choice(near)
            g[p] = g[y, x]
            edge.append(p)
        text = "".join(r.choice(keys[1:]) for _ in range(200 if big else r.randint(1, 5)))
        s = f"{h} {w}\n" + "".join("".join(g[y, x] for x in range(w)) + "\n" for y in range(h)) + text + "\n"
        if brute(s) is not None:
            return s


def brute(s):
    # 逐字處理：先算出目前到各格的最少次數，再用反覆鬆弛求移動到下一個字的最少次數
    _, _, *g, text = s.split()
    h, w = len(g), len(g[0])
    cells = [(y, x) for y in range(h) for x in range(w)]
    move = []
    for y, x in cells:
        for line in ([(y, b) for b in range(x + 1, w)], [(y, b) for b in range(x - 1, -1, -1)],
                     [(a, x) for a in range(y + 1, h)], [(a, x) for a in range(y - 1, -1, -1)]):
            hit = [p for p in line if g[p[0]][p[1]] != g[y][x]]
            if hit:
                move.append(((y, x), hit[0]))
    dist = {(0, 0): 0}
    for ch in text + "*":
        change = True
        while change:
            change = False
            for p, q in move:
                if p in dist and dist[p] + 1 < dist.get(q, 10 ** 9):
                    dist[q] = dist[p] + 1
                    change = True
        dist = {p: d + 1 for p, d in dist.items() if g[p[0]][p[1]] == ch}
        if not dist:
            return None
    return str(min(dist.values()))
