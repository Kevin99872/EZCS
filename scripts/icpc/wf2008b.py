EN = "Always an Integer"
TITLE = "多項式是否恆為整數"
DIFF = 2
STORY = """給定一個整數係數多項式 P(n) 與正整數 D。
請判斷是不是對每一個正整數 n，P(n) 都能被 D 整除；如果不是，請找出最小的反例 n。"""
INP = """一行沒有空白的算式，格式為 (P)/D。
P 由一項以上相加而成，次方由大到小且不重複，係數都不是 0。每一項的寫法：
- 次方 E ≥ 2 寫成 Cn^E；一次方寫成 Cn；零次方只寫係數 C。
- 有 n 的項，係數是 1 時省略 1，係數是 -1 時只寫負號。
- 除了第一項以外，正的項前面有 +；負的項前面是 -。"""
OUT = "如果永遠整除，輸出 Always an integer；否則輸出一個整數，代表讓 P(n) 不能被 D 整除的最小正整數 n。"
LIM = "0 ≤ E ≤ 100；1 ≤ D < 2^31；係數絕對值小於 2^31。"
SOL = """
import re
body, den = input().strip()[1:].split(")/")
den = int(den)
terms = []
for sign, num, var, exp in re.findall(r"([+-]?)(\\d*)(n?)\\^?(\\d*)", body):
    if num or var:
        c = int(num or 1)
        e = int(exp or 1) if var else 0
        terms.append((-c if sign == "-" else c, e))
# d 次多項式只要在連續 d+1 個整數上都整除，就會永遠整除
for n in range(1, terms[0][1] + 2):
    if sum(c * pow(n, e, den) for c, e in terms) % den:
        print(n)
        break
else:
    print("Always an integer")
"""
FIXED = [
    "(n^3+3n^2+2n)/12\n",
    "(n^5-n)/30\n",
    "(-7)/7\n",
    "(5)/3\n",
    "(-n+1)/2147483647\n",
]
N_BIG = 3


def _text(poly, den):
    out = ""
    for e in sorted(poly, reverse=True):
        c = poly[e]
        if c:
            out += "-" if c < 0 else "+" if out else ""
            out += (str(abs(c)) if e == 0 or abs(c) != 1 else "") + ("" if e == 0 else "n" if e == 1 else f"n^{e}")
    return f"({out})/{den}\n"


def _falling(k, shift):
    """(n+shift)(n+shift-1)...，共 k 個因式"""
    p = {0: 1}
    for i in range(k):
        q = {}
        for e, c in p.items():
            q[e + 1] = q.get(e + 1, 0) + c
            q[e] = q.get(e, 0) + c * (shift - i)
        p = q
    return p


def gen(r, big):
    if big:
        mode = r.randint(0, 2)
        if mode == 0:                          # C(n,12) 或它的一半
            return _text(_falling(12, 0), 479001600 * r.randint(1, 2))
        p, d = {}, 2730                        # n^(e+12) - n^e 永遠是 2730 的倍數
        for e in range(1, 88):
            c = r.randint(-10 ** 6, 10 ** 6)
            p[e + 12] = p.get(e + 12, 0) + c
            p[e] = p.get(e, 0) - c
        return _text(p, d if mode == 1 else d * 11)
    if r.random() < 0.5:
        p = {e: r.randint(-6, 6) for e in range(r.randint(0, 5) + 1)}
        d = r.randint(1, 6)
    else:
        k = r.randint(1, 5)
        c = r.randint(1, 4)
        p = {e: c * v for e, v in _falling(k, r.randint(-1, 3)).items()}
        d = r.choice([1, 2, 6, 24, 120][:k]) * r.randint(1, 4)
    if not any(p.values()):
        p[1] = -1
    return _text(p, d)


def brute(s):
    top, d = s.strip().split("/")
    d = int(d)
    expr = "".join("*n" if c == "n" and i and top[i - 1].isdigit() else c for i, c in enumerate(top)).replace("^", "**")
    # P(n) 除以 D 的餘數以 D 為週期 (D 很大時只檢查前 1000 個)
    for n in range(1, min(d, 1000) + 1):
        if eval(expr) % d:
            return str(n)
    return "Always an integer"
