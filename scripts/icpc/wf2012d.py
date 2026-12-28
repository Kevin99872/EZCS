EN = "Fibonacci Words"
TITLE = "費氏字串中的出現次數"
DIFF = 2
STORY = """定義一串 01 字串：W(0) = "0"，W(1) = "1"；當 i ≥ 2 時，W(i) 是把 W(i-2) 接在 W(i-1) 後面得到的字串。
所以 W(2) = "10"，W(3) = "101"，W(4) = "10110"，依此類推。
給定 n 和一個 01 字串 p，請計算 p 在 W(n) 中出現幾次。不同的出現位置可以互相重疊，起點不同就算不同次。"""
INP = """第一行一個整數 n。
第二行一個只由 0 和 1 組成的字串 p。"""
OUT = "輸出一個整數，代表出現次數；沒有出現就輸出 0。"
LIM = "0 ≤ n ≤ 100；p 的長度為 1 到 10000。答案小於 2^63。"
SOL = """
n = int(input())
p = input().strip()
L = len(p)


def count(s):
    c, i = 0, s.find(p)
    while i >= 0:
        c += 1
        i = s.find(p, i + 1)
    return c


# 每個字串只記錄 (出現次數, 前 L-1 個字元, 後 L-1 個字元)
def cut(s):
    return s[:L - 1], s[max(0, len(s) - L + 1):]


x, y = "0", "1"
words = [x, y]
while len(words[-2]) < L:
    words.append(words[-1] + words[-2])
if n < len(words):
    print(count(words[n]))
else:
    a = (count(words[-2]),) + cut(words[-2])
    b = (count(words[-1]),) + cut(words[-1])
    for _ in range(n - len(words) + 1):
        # 新增的出現位置一定跨過接合處
        a, b = b, (a[0] + b[0] + count(b[2] + a[1]), b[1], a[2])
    print(b[0])
"""
FIXED = [
    "5\n1\n",
    "0\n1\n",
    "4\n0110\n",
    "100\n0\n",
    "50\n11011\n",
    "90\n000\n",
]


def _word(n):
    a, b = "0", "1"
    for _ in range(n):
        a, b = b, b + a
    return a


def gen(r, big):
    if big:
        w = _word(24)
        k = r.randint(8000, 10000)
        i = r.randint(0, len(w) - k)
        return f"{r.randint(90, 100)}\n{w[i:i + k]}\n"
    n = r.randint(0, 13)
    if r.random() < 0.2:
        p = "".join(r.choice("01") for _ in range(r.randint(1, 4)))
    else:
        w = _word(r.randint(3, 9))
        k = r.randint(1, min(len(w), 12))
        i = r.randint(0, len(w) - k)
        p = w[i:i + k]
    return f"{n}\n{p}\n"


def brute(s):
    n, p = s.split()
    n = int(n)
    if n > 20:                      # 手寫的大 n：先直接數兩個夠長的字串，再用接合處的週期性遞推
        c = {i: brute(f"{i}\n{p}") for i in range(12, 19)}
        c = {i: int(v) for i, v in c.items()}
        extra = {i % 2: c[i] - c[i - 1] - c[i - 2] for i in (17, 18)}
        for i in range(19, n + 1):
            c[i] = c[i - 1] + c[i - 2] + extra[i % 2]
        return str(c[n])
    w = _word(n)
    return str(sum(w[i:i + len(p)] == p for i in range(len(w))))
