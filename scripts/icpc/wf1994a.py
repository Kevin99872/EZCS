EN = "Borrowers"
TITLE = "圖書歸架順序"
DIFF = 1
STORY = """書架上的書依作者排序，作者相同時依書名排序，都是用 ASCII 順序比較字串。
一開始 n 本書全部都在書架上。接著依序處理 q 個指令：
- BORROW "書名"：這本書從書架上借走。
- RETURN "書名"：這本書還回櫃台，但還沒放回書架。
- SHELVE：把櫃台上所有的書放回書架。

執行 SHELVE 時，要先把櫃台上的書依同樣的規則排序，再一本一本放回去。每放一本就輸出一行說明，指出它應該放在目前書架上哪一本書的後面 (包括這次剛放回去的書)；如果它會成為書架上的第一本書，就說明要放在最前面。"""
INP = """第一行一個整數 n。
接下來 n 行，每行一本書，格式為："書名" by 作者
再下一行一個整數 q。
接下來 q 行，每行一個指令，格式如上，書名前後有雙引號。"""
OUT = """每個 SHELVE 依歸架順序，每本書輸出一行，格式是下列其中一種：
Put "書名" after "前一本的書名"
Put "書名" first
這些行之後再輸出一行 END；櫃台沒有書時只輸出 END。"""
LIM = """1 ≤ n ≤ 100；1 ≤ q ≤ 200；書名與作者的長度都是 1 到 80，由可顯示的 ASCII 字元與空白組成，不含雙引號，開頭與結尾不是空白；書名都不相同。
只會借走在書架上的書，只會歸還已借走的書；至少有一個 SHELVE。"""
SOL = """
n = int(input())
author = {}
for _ in range(n):
    _, title, rest = input().split('"')
    author[title] = rest[4:]
shelf = set(author)
desk = []

def order(t):
    return author[t], t

for _ in range(int(input())):
    line = input().strip()
    if line == "SHELVE":
        for t in sorted(desk, key=order):
            before = [u for u in shelf if order(u) < order(t)]
            if before:
                print(f'Put "{t}" after "{max(before, key=order)}"')
            else:
                print(f'Put "{t}" first')
            shelf.add(t)
        print("END")
        desk = []
    else:
        cmd, t, _ = line.split('"')
        if cmd == "BORROW ":
            shelf.remove(t)
        else:
            desk.append(t)
"""
FIXED = [
    '4\n"Red Tea" by Lin\n"Blue Sky" by Wu\n"Apple" by Lin\n"Old Map" by Chen\n9\nBORROW "Red Tea"\nBORROW "Old Map"\nRETURN "Red Tea"\nSHELVE\n'
    'BORROW "Apple"\nBORROW "Red Tea"\nRETURN "Apple"\nRETURN "Old Map"\nSHELVE\n',
    '1\n"by" by by\n4\nSHELVE\nBORROW "by"\nRETURN "by"\nSHELVE\n',
]


def gen(r, big):
    n, q = (100, 200) if big else (r.randint(1, 5), r.randint(1, 10))
    pool = "abcXYZ" if not big else "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789,.'! "
    titles, books = set(), []
    while len(titles) < n:
        t = "".join(r.choice(pool) for _ in range(r.randint(3, 25) if big else r.randint(1, 2))).strip()
        if t and t not in titles:
            titles.add(t)
            books.append(t)
    writers = [r.choice("ABCabc") + r.choice(["", " K.", "o"]) for _ in range(12 if big else 3)]
    out = [str(n)] + [f'"{t}" by {r.choice(writers)}' for t in books] + [str(q)]
    shelf, away, desk = books[:], [], []
    for i in range(q):
        x = r.random()
        if i == q - 1 or x < (0.08 if big else 0.2):
            out.append("SHELVE")
            shelf, desk = shelf + desk, []
        elif shelf and (x < 0.55 or not away):
            t = shelf.pop(r.randrange(len(shelf)))
            away.append(t)
            out.append(f'BORROW "{t}"')
        elif away:
            t = away.pop(r.randrange(len(away)))
            desk.append(t)
            out.append(f'RETURN "{t}"')
        else:
            out.append("SHELVE")
            shelf, desk = shelf + desk, []
    return "\n".join(out) + "\n"


def brute(s):
    # 固定的總排序加上狀態陣列，往前找最近一本在架上的書
    rows = s.strip().split("\n")
    n = int(rows[0])
    books = []
    for x in rows[1:n + 1]:
        k = x.index('"', 1)
        books.append((x[k + 5:], x[1:k]))
    books.sort()
    where, res = ["shelf"] * n, []
    for x in rows[n + 2:]:
        if x != "SHELVE":
            i = [b[1] for b in books].index(x[8:-1])
            where[i] = "away" if x[0] == "B" else "desk"
            continue
        for i in range(n):
            if where[i] == "desk":
                j = i - 1
                while j >= 0 and where[j] != "shelf":
                    j -= 1
                res.append(f'Put "{books[i][1]}" ' + (f'after "{books[j][1]}"' if j >= 0 else "first"))
                where[i] = "shelf"
        res.append("END")
    return "\n".join(res)
