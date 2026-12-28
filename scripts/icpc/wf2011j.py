EN = "Pyramids"
TITLE = "用完所有石塊的金字塔"
DIFF = 3
STORY = """用相同大小的正方體石塊蓋金字塔，每一層都是實心的正方形，由下往上越來越小。金字塔分成兩種：
- 陡的 (H)：底層邊長 b，往上每層邊長減 1，直到邊長 1。例如 b = 3 需要 9 + 4 + 1 = 14 塊。
- 緩的 (L)：底層邊長 b，往上每層邊長減 2，直到邊長 1 或 2。例如 b = 5 需要 25 + 9 + 1 = 35 塊。
每座金字塔至少要有兩層，所以 H 的 b 至少是 2，L 的 b 至少是 3。
現在有 c 塊石塊，要蓋一座以上的金字塔，把石塊剛好用完，而且任兩座的「種類與底層邊長」不能完全相同。請依下列優先順序決定蓋法：
1. 金字塔的座數最少。
2. 用掉最多石塊的那一座，用的石塊越多越好；接著第二大的那一座越多越好，依此類推。
在本題的範圍內，不同的金字塔所需的石塊數都不相同，所以最佳蓋法只有一種。"""
INP = "一行一個整數 c。"
OUT = "由大到小輸出每座金字塔，寫成底層邊長加上種類，例如 4L，以一個空白分隔。\n沒有辦法剛好用完時輸出 impossible。"
LIM = "1 ≤ c ≤ 200000。"
SOL = """
c = int(input())
kinds = []
for step, letter, b in ((1, "H", 2), (2, "L", 3)):
    while True:
        cubes = sum(k * k for k in range(b, 0, -step))
        if cubes > c:
            break
        kinds.append((cubes, f"{b}{letter}"))
        b += 1
kinds.sort()
full = (1 << (c + 1)) - 1

# layers[k][i] 的第 s 個位元：用最小的 i 種金字塔中的 k 座，能不能剛好用掉 s 塊
layers = [[1] * (len(kinds) + 1)]
while layers[-1][-1] and not layers[-1][-1] >> c & 1:
    before, row = layers[-1], [0]
    for i, (cubes, _) in enumerate(kinds):
        row.append(row[-1] | (before[i] << cubes & full))
    layers.append(row)

if not layers[-1][-1]:
    print("impossible")
else:
    answer, i = [], len(kinds)
    for k in range(len(layers) - 1, 0, -1):
        # 找出可以當最大一座的金字塔中，最大的那一種
        while True:
            i -= 1
            cubes, name = kinds[i]
            if cubes <= c and layers[k - 1][i] >> (c - cubes) & 1:
                break
        answer.append(name)
        c -= cubes
    print(*answer)
"""
FIXED = ["49\n", "7\n", "5\n", "10\n", "1\n", "131\n"]
N_BIG = 3


def gen(r, big):
    if big:
        return f"{r.randint(180000, 200000)}\n"
    c = r.randint(1, 260)
    return f"{c if c not in (28, 29) else 30}\n"


_memo = {}


def brute(s):
    if not _memo:
        size = {}
        for b in range(2, 12):
            size[f"{b}H"] = b * (b + 1) * (2 * b + 1) // 6
            if b > 2:
                size[f"{b}L"] = b * (b + 1) * (b + 2) // 6
        names = [k for k in size if size[k] <= 260]

        def go(i, pick, total):                # 列出總和不超過 260 的所有組合，留下最好的
            if total > 260:
                return
            if i == len(names):
                pick = sorted(pick, key=lambda k: -size[k])
                rank = (-len(pick), [size[k] for k in pick])
                if pick and (total not in _memo or rank > _memo[total][0]):
                    _memo[total] = rank, " ".join(pick)
                return
            go(i + 1, pick, total)
            go(i + 1, pick + [names[i]], total + size[names[i]])

        go(0, [], 0)
    return _memo.get(int(s), (0, "impossible"))[1]
