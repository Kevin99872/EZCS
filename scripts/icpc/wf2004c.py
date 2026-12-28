EN = "Image Is Everything"
TITLE = "六面照片推測積木"
DIFF = 3
STORY = """一個物體放在 N×N×N 的格子裡，每一格最多放一個單位方塊，每個方塊整塊只塗一種顏色。方塊不必相連，也可以一個都沒有。
從六個方向正對物體各拍一張 N×N 的照片。照片的每個位置，顯示那條視線上最先碰到的方塊顏色；整條視線都沒有方塊時顯示「.」。
設 x 由左到右、y 由上到下、z 由前到後，都是 0 到 N-1。照片第 r 列 (由上往下)、第 c 行 (由左往右) 的字元，對應的視線如下 (r、c 從 0 開始)：
前面：x = c，y = r，z 由 0 往 N-1 看。
左面：z = N-1-c，y = r，x 由 0 往 N-1 看。
後面：x = N-1-c，y = r，z 由 N-1 往 0 看。
右面：z = c，y = r，x 由 N-1 往 0 看。
上面：x = c，z = N-1-r，y 由 0 往 N-1 看。
下面：x = c，z = r，y 由 N-1 往 0 看。
請求出符合六張照片的物體，最多可能有幾個方塊。"""
INP = """第一行一個整數 N。
接下來 N 行，第 r+1 行有 6 個以空白分隔的字串，依序是前、左、後、右、上、下六張照片的第 r 列，每個字串長度為 N。
顏色以大寫字母表示。輸入保證至少有一個符合的物體。"""
OUT = "輸出最多的方塊數。"
LIM = "1 ≤ N ≤ 10。"
SOL = """
n = int(input())
rows = [input().split() for _ in range(n)]
N = range(n)

def ray(view, r, c):
    # 依視線順序列出經過的格子 (x, y, z)
    if view == 0:
        return [(c, r, k) for k in N]
    if view == 1:
        return [(k, r, n - 1 - c) for k in N]
    if view == 2:
        return [(n - 1 - c, r, n - 1 - k) for k in N]
    if view == 3:
        return [(n - 1 - k, r, c) for k in N]
    if view == 4:
        return [(c, k, n - 1 - r) for k in N]
    return [(c, n - 1 - k, r) for k in N]

alive = {(x, y, z) for x in N for y in N for z in N}
looks = []
for r in N:
    for v in range(6):
        for c in N:
            color = rows[r][v][c]
            if color == ".":
                alive -= set(ray(v, r, c))
            else:
                looks.append((ray(v, r, c), color))
# 先假設全滿，同一方塊被看到不同顏色就一定不存在，重複到不再變動
paint = {}
changed = True
while changed:
    changed = False
    for path, color in looks:
        for p in path:
            if p in alive:
                if paint.setdefault(p, color) == color:
                    break
                alive.discard(p)
                changed = True
print(len(alive))
"""
FIXED = [
    "2\n.B B. B. .B RB RG\nRG RR GR GG RG RG\n",
    "2\nAC .A CA C. .A AC\n.A A. A. .A AC .A\n",
    "1\n. . . . . .\n",
]
N_BIG = 2


def _photos(n, cube):
    def look(cells):
        return next((cube[p] for p in cells if p in cube), ".")

    a, b = range(n), range(n - 1, -1, -1)
    out = [str(n)]
    for r in a:
        out.append(" ".join([
            "".join(look([(c, r, k) for k in a]) for c in a),
            "".join(look([(k, r, z) for k in a]) for z in b),
            "".join(look([(x, r, k) for k in b]) for x in b),
            "".join(look([(k, r, z) for k in b]) for z in a),
            "".join(look([(c, k, n - 1 - r) for k in a]) for c in a),
            "".join(look([(c, k, r) for k in b]) for c in a)]))
    return "\n".join(out) + "\n"


def gen(r, big):
    n = 10 if big else r.choice([1, 2, 2, 2, 2, 2, 2, 2])
    fill = r.choice([0.3, 0.6]) if big else r.choice([0.2, 0.5, 0.8, 1])
    kinds = "ABCDE"[:r.randint(3, 5) if big else r.randint(1, 3)]
    cube = {(x, y, z): r.choice(kinds) for x in range(n) for y in range(n) for z in range(n) if r.random() < fill}
    return _photos(n, cube)


def brute(s):
    # 列舉所有方塊組合，檢查每條視線
    v = s.split()
    n, v = int(v[0]), v[1:]
    size = n ** 3
    rays = []
    for i, text in enumerate(v):
        r, view = divmod(i, 6)
        for c, ch in enumerate(text):
            m = n - 1 - c
            cells = [[(c, r, k), (k, r, m), (m, r, k), (k, r, c), (c, k, n - 1 - r), (c, k, r)][view] for k in range(n)]
            if view in (2, 3, 5):
                cells.reverse()
            rays.append(([x * n * n + y * n + z for x, y, z in cells], ch))
    best = -1
    for mask in range(1 << size):
        seen = {}
        for cells, ch in rays:
            hit = next((p for p in cells if mask >> p & 1), None)
            if (hit is None) != (ch == ".") or (hit is not None and seen.setdefault(hit, ch) != ch):
                break
        else:
            best = max(best, bin(mask).count("1"))
    return str(best)
