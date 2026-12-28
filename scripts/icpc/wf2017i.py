EN = "Secret Chamber at Mount Rushmore"
TITLE = "密室文件的字母轉換"
DIFF = 1
STORY = """有 m 條字母轉換規則，規則「a b」表示字母 a 可以換成字母 b (反過來不一定可以)。
每個字母都可以連續套用任意次規則，也可以完全不換。
現在有 n 組單字，請判斷每組的第一個單字能不能逐字轉換成第二個單字；長度不同一定不行。"""
INP = """第一行兩個整數 m、n。
接下來 m 行，每行兩個不同的小寫字母 a b，代表一條規則，同一條規則不會重複出現。
再接下來 n 行，每行兩個以空白分隔的小寫單字。"""
OUT = "共 n 行，可以轉換輸出 yes，否則輸出 no。"
LIM = "1 ≤ m ≤ 500；1 ≤ n ≤ 50；單字長度 1 到 50。"
SOL = """
m, n = map(int, input().split())
reach = {c: {c} for c in "abcdefghijklmnopqrstuvwxyz"}
for _ in range(m):
    a, b = input().split()
    reach[a].add(b)
for k in reach:
    for i in reach:
        if k in reach[i]:
            reach[i] |= reach[k]
for _ in range(n):
    s, t = input().split()
    ok = len(s) == len(t) and all(y in reach[x] for x, y in zip(s, t))
    print("yes" if ok else "no")
"""
FIXED = [
    "4 4\na b\nb c\nd e\ne d\naad cbe\ncat bat\nded eee\nab abc\n",
    "1 2\nx y\nxyz yyz\nyx xx\n",
]


def gen(r, big):
    letters = "abcdefghijklmnopqrstuvwxyz"[:26 if big else 4]
    pairs = [(a, b) for a in letters for b in letters if a != b]
    m, n = (30, 50) if big else (r.randint(1, 6), r.randint(1, 4))
    out = [f"{m} {n}"] + [" ".join(p) for p in r.sample(pairs, m)]
    for _ in range(n):
        k = r.randint(1, 3)
        w = [r.choice(letters) for _ in range(k)]
        v = [c if r.random() < 0.5 else r.choice(letters) for c in w]
        if r.random() < 0.1:
            v.append(r.choice(letters))
        out.append("".join(w) + " " + "".join(v))
    return "\n".join(out) + "\n"


def brute(s):
    lines = s.split("\n")
    m, n = map(int, lines[0].split())
    rules = [line.split() for line in lines[1:m + 1]]

    def can(x, y):
        seen, todo = {x}, [x]
        while todo:
            c = todo.pop()
            for a, b in rules:
                if a == c and b not in seen:
                    seen.add(b)
                    todo.append(b)
        return y in seen

    res = []
    for line in lines[m + 1:m + 1 + n]:
        a, b = line.split()
        res.append("yes" if len(a) == len(b) and all(can(p, q) for p, q in zip(a, b)) else "no")
    return "\n".join(res)
