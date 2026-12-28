EN = "Morse Mismatches"
TITLE = "沒有間隔的摩斯電碼"
DIFF = 2
STORY = """給定 c 個字元的電碼表、一本有 w 個單字的字典，以及 q 個收到的電碼。電碼由 . 和 - 組成；一個單字的電碼是各字元的電碼直接相連，中間沒有間隔。

對每個收到的電碼 M，找出字典中最符合的單字：
1. 如果有單字的電碼和 M 完全相同，從這些單字中選字元數最少的；一樣少時選字典順序最小的。符合的單字只有一個時直接輸出該單字；有兩個以上時，在選出的單字後面加上 !。
2. 如果沒有完全相同的，傳輸時可能在尾端漏掉或多出一些符號。只考慮「電碼是 M 的開頭部分」或「M 是電碼的開頭部分」的單字，選電碼長度與 M 相差最少的；相同時選字元數最少的；再相同時選字典順序最小的。在選出的單字後面加上 ?。
3. 如果連這樣的單字都沒有，輸出 none。

字典順序以 ASCII 比較，數字比大寫字母小。"""
INP = """第一行三個整數 c、w、q。
接下來 c 行，每行一個字元與它的電碼，以一個空白分隔。
接下來 w 行，每行一個單字。
接下來 q 行，每行一個收到的電碼。"""
OUT = "共 q 行，依序輸出每個電碼的結果。"
LIM = """1 ≤ c ≤ 36；1 ≤ w ≤ 100；1 ≤ q ≤ 100。
電碼表的字元是大寫字母或數字，各不相同，電碼長度 1 到 6。單字長度 1 到 10，各不相同，只使用電碼表中的字元。收到的電碼長度 1 到 80。"""
SOL = """
c, w, q = map(int, input().split())
table = dict(input().split() for _ in range(c))
words = []
for _ in range(w):
    s = input().strip()
    words.append((len(s), s, "".join(table[x] for x in s)))
words.sort()
for _ in range(q):
    m = input().strip()
    same = [s for n, s, code in words if code == m]
    near = [(abs(len(code) - len(m)), n, s) for n, s, code in words
            if code.startswith(m) or m.startswith(code)]
    if same:
        print(same[0] + ("!" if len(same) > 1 else ""))
    elif near:
        print(min(near)[2] + "?")
    else:
        print("none")
"""
FIXED = [
    "5 5 5\nE .\nT -\nA .-\nN -.\nS ...\nTEN\nSEA\nET\nA\nNET\n-.-.\n.-\n-..-\n....\n--\n",
    "3 3 4\n1 .----\n2 ..---\nB -...\nB1\n12\n2B2\n-...\n-....-----.\n.\n..---\n",
]


_MORSE = dict(zip("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789",
                  ".- -... -.-. -.. . ..-. --. .... .. .--- -.- .-.. -- -. --- .--. --.- .-. ... - ..- ...- .-- -..- -.-- --.. "
                  "----- .---- ..--- ...-- ....- ..... -.... --... ---.. ----.".split()))
N_BIG = 2


def gen(r, big):
    if big:
        table = dict(_MORSE)
        chars, w, q, size = "ETIANMSURWDKGO", 100, 100, 10
    else:
        chars = r.sample("ABC12", r.randint(1, 4))
        table = {x: "".join(r.choice(".-") for _ in range(r.randint(1, 3))) for x in chars}
        w, q, size = r.randint(1, 6), r.randint(1, 4), 4
    words = []
    for _ in range(w * 3):
        s = "".join(r.choice(chars) for _ in range(r.randint(3 if big else 1, r.choice([4, size]) if big else size)))
        if s not in words and len(words) < w:
            words.append(s)
    got = []
    for _ in range(q):
        m = "".join(table[x] for x in r.choice(words))
        t = r.random()
        if t < 0.3 and len(m) > 1:
            m = m[:-r.randint(1, min(3, len(m) - 1))]
        elif t < 0.55:
            m += "".join(r.choice(".-") for _ in range(r.randint(1, 3)))
        elif t < 0.7:
            m = "".join(r.choice(".-") for _ in range(r.randint(1, 12)))
        got.append(m)
    return "\n".join([f"{len(table)} {len(words)} {q}"] + [f"{a} {b}" for a, b in table.items()] + words + got) + "\n"


def brute(s):
    # 反過來解碼：把 M (或增減尾端後的 M) 切成字元，列出所有可能的單字再查字典
    rows = s.strip().split("\n")
    c, w, q = map(int, rows[0].split())
    table = [x.split() for x in rows[1:c + 1]]
    words = set(rows[c + 1:c + w + 1])
    longest = max(map(len, words))
    starts = {x[:i] for x in words for i in range(longest + 1)}

    def decode(m):
        found, todo = set(), [("", m)]
        while todo:
            head, rest = todo.pop()
            if not rest:
                found.add(head)
            for ch, code in table:
                if rest[:len(code)] == code and head + ch in starts:
                    todo.append((head + ch, rest[len(code):]))
        return found & words

    res = []
    for m in rows[c + w + 1:]:
        hit, mark = decode(m), "?"
        if hit:
            mark = "!" if len(hit) > 1 else ""
        longer, d = [m], 0
        while not hit and d < 13:
            d += 1
            longer = [x + y for x in longer for y in ".-"] if d <= 12 else []
            hit = {x for t in longer for x in decode(t)} | (decode(m[:-d]) if d < len(m) else set())
        res.append(min(hit, key=lambda x: (len(x), x)) + mark if hit else "none")
    return "\n".join(res)
