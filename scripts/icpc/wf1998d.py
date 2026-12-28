EN = "Page Selection by Keyword Matching"
TITLE = "關鍵字網頁排名"
DIFF = 1
STORY = """系統依序收到 n 筆紀錄，每筆不是新增一個網頁，就是一次查詢。網頁與查詢都附有 1 到 8 個關鍵字，越前面的越重要：第 1 個權重 8，第 2 個權重 7，依此類推，第 8 個權重 1。
網頁對查詢的分數，是兩邊都有出現的每個關鍵字「網頁中的權重 × 查詢中的權重」的總和。比對關鍵字時不分大小寫。
每遇到一次查詢，就從目前為止已新增的網頁中，選出分數最高的最多 5 個。分數相同時編號小的在前，分數為 0 的網頁不列出。"""
INP = """第一行一個整數 n。
接下來 n 行，每行開頭是一個大寫字母，P 代表新增網頁、Q 代表查詢，後面接著以空白分隔的關鍵字。
網頁與查詢分別依出現順序從 1 開始編號。同一行的關鍵字不會重複 (不分大小寫)。"""
OUT = """每次查詢輸出一行，格式為「Q編號:」，後面依分數由高到低接上各個「 P編號」(每個網頁前有一個空白)。
沒有符合的網頁時，只輸出「Q編號:」。"""
LIM = "1 ≤ n ≤ 100；網頁最多 25 個，查詢至少 1 個；關鍵字為 1 到 20 個英文字母。"
SOL = """
n = int(input())
pages = []
q = 0
for _ in range(n):
    kind, *words = input().split()
    weight = {w.lower(): 8 - i for i, w in enumerate(words)}
    if kind == "P":
        pages.append(weight)
        continue
    q += 1
    rank = []
    for i, page in enumerate(pages, 1):
        score = sum(v * page.get(w, 0) for w, v in weight.items())
        if score > 0:
            rank.append((-score, i))
    rank.sort()
    print(f"Q{q}:" + "".join(f" P{i}" for _, i in rank[:5]))
"""
FIXED = [
    "7\nP tea milk sugar\nP Milk coffee\nQ milk\nP coffee sugar tea\nQ SUGAR Coffee\nQ salt\nQ tea milk\n",
    "9\nQ red\nP red\nP blue Red\nP RED\nP red blue\nP green red\nP red\nP rEd green\nQ reD\n",
]


def gen(r, big):
    vocab = ["ant", "bee", "Cat", "dog", "eel", "fox", "gnu", "hen", "ibis", "jay"]
    if big:
        vocab += ["".join(r.choice("abcdefghijklmnopqrstuvwxyz") for _ in range(20)) for _ in range(6)]
        kinds = ["P"] * 25 + ["Q"] * 75
    else:
        vocab = vocab[:r.randint(3, 10)]
        kinds = ["P"] * r.randint(0, 9) + ["Q"] * r.randint(1, 3)
    r.shuffle(kinds)
    out = [str(len(kinds))]
    for k in kinds:
        ws = r.sample(vocab, r.randint(1, min(8, len(vocab))))
        out.append(" ".join([k] + [r.choice([w, w.upper(), w.lower()]) for w in ws]))
    return "\n".join(out) + "\n"


def brute(s):
    rows = [line.lower().split() for line in s.strip().split("\n")[1:]]
    res = []
    for t, row in enumerate(rows):
        if row[0] != "q":
            continue
        left = {}
        for page in [x for x in rows[:t] if x[0] == "p"]:
            total = 0
            for i in range(1, len(page)):
                for j in range(1, len(row)):
                    if page[i] == row[j]:
                        total += (9 - i) * (9 - j)
            left[len(left) + 1] = total
        line = "Q%d:" % sum(x[0] == "q" for x in rows[:t + 1])
        for _ in range(5):
            top = max(left.values(), default=0)
            if top == 0:
                break
            best = min(p for p in left if left[p] == top)
            line += " P%d" % best
            del left[best]
        res.append(line)
    return "\n".join(res)
