EN = "Go with the Flow"
TITLE = "排版中最長的空白河流"
DIFF = 2
STORY = """把 n 個單字依序排進寬度為 W 的版面，每個字元和空白都佔 1 格，靠左對齊。同一行相鄰的單字之間剛好一個空白；每行都盡量多放，下一個單字放不下才換行。單字不能拆開，所以 W 至少要等於最長單字的長度。
「河流」是一串位在連續幾行的空白，每行恰好取一個，而且下一行的空白位置和上一行的空白位置最多相差 1 格。只有單字之間的空白才算，行尾的空位不算。河流的長度是它經過的行數。
請找出能讓最長的河流盡可能長的寬度 W；如果有多個寬度同樣好，選最小的。"""
INP = """第一行一個整數 n。
接下來若干行，共有 n 個由大小寫英文字母組成的單字，以空白或換行分隔。輸入中的換行位置和排版無關。"""
OUT = "輸出兩個整數，以一個空白分隔：選擇的寬度 W，以及這時最長河流的長度。"
LIM = "2 ≤ n ≤ 400；每個單字長度 1 到 15。"
SOL = """
import sys

n, *words = sys.stdin.read().split()
size = [len(w) for w in words]
best, width = 0, 0
W = max(size)
while True:
    lines, far = 1, 0              # far：這個寬度下目前最長的河流
    prev, cur = {}, {}             # 空白位置 -> 以此結尾的河流長度
    pos = size[0]
    for k in size[1:]:
        if pos + 1 + k <= W:
            t = max(prev.get(pos - 1, 0), prev.get(pos, 0), prev.get(pos + 1, 0)) + 1
            cur[pos] = t
            if t > far:
                far = t
            pos += 1 + k
        else:
            lines += 1
            prev, cur, pos = cur, {}, k
    if far > best:
        best, width = far, W
    if lines <= best:              # 版面越寬行數不會變多，河流不可能更長了
        break
    W += 1
print(width, best)
"""
FIXED = [
    "8\nwe can go up\nto see an old map\n",
    "2\nab c\n",
    "6\nabcdefgh a b c d e\n",
    "9\nI am so very glad\nthat\nyou came by today\n",
]


def gen(r, big):
    n = r.randint(380, 400) if big else r.randint(2, 11)
    longest = r.choice([5, 15]) if big else r.randint(1, 5)
    words = ["".join(r.choice("abcdefghijklmnopqrstuvwxyzABCXYZ") for _ in range(r.randint(1, longest)))
             for _ in range(n)]
    out, i = [], 0
    while i < n:
        k = r.randint(1, 12)
        out.append(" ".join(words[i:i + k]))
        i += k
    return f"{n}\n" + "\n".join(out) + "\n"


N_BIG = 2


def brute(s):
    # 每個寬度都實際排出文字，再從每個空白往下遞迴找最長的河流
    words = s.split()[1:]
    best = (0, 0)
    for w in range(max(map(len, words)), len(" ".join(words)) + 1):
        lines = [words[0]]
        for x in words[1:]:
            if len(lines[-1] + " " + x) <= w:
                lines[-1] += " " + x
            else:
                lines.append(x)

        def down(i, j):
            if not (i < len(lines) and 0 <= j < len(lines[i]) and lines[i][j] == " "):
                return 0
            return 1 + max(down(i + 1, j + t) for t in (-1, 0, 1))

        far = max(down(i, j) for i in range(len(lines)) for j in range(len(lines[i])))
        if far > best[1]:
            best = (w, far)
    return f"{best[0]} {best[1]}"
