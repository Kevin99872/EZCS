EN = "Towers of Powers"
TITLE = "完全 b 進位展開"
DIFF = 2
STORY = """把正整數 n 寫成 b 進位的總和：每一項是「係數 × b 的某次方」，係數介於 1 到 b-1，係數為 0 的項省略，次方由大到小排列。
接著對每個指數做同樣的展開，再對指數的指數展開，直到所有層都展開為止，這就是 n 的完全 b 進位展開。
請依下列規則把它寫成一行式子：
1. 0 次方的項只寫係數。
2. 1 次方的項寫成「係數*b」。
3. 更高次方的項寫成「係數*b^(指數的展開式)」。如果指數的展開式只是一個數字 (沒有 +、*、^)，就不加括號，寫成「係數*b^指數」。
4. 第 2、3 條中係數是 1 時，省略開頭的「1*」。
5. 項與項之間用一個 + 連接，整個式子沒有空白。"""
INP = "一行兩個整數 n、b。"
OUT = "輸出一行「n = 式子」，其中 n 以數字表示，等號前後各一個空白。所有數字都用十進位寫。"
LIM = "1 ≤ n ≤ 2147483647；2 ≤ b ≤ 2147483647。"
SOL = """
n, b = map(int, input().split())

def expand(x):
    terms = []
    e = 0
    while x:
        x, d = divmod(x, b)
        if d and e == 0:
            terms.append(str(d))
        elif d:
            t = (f"{d}*" if d > 1 else "") + str(b)
            if e > 1:
                p = expand(e)
                t += "^" + (p if p.isdigit() else f"({p})")
            terms.append(t)
        e += 1
    return "+".join(reversed(terms))

print(f"{n} = {expand(n)}")
"""
FIXED = [
    "293 4\n",
    "1 2\n",
    "7 10\n",
    "1023 2\n",
    "1200012 11\n",
    "2147483647 2147483647\n",
]


def gen(r, big):
    if big:
        return "2147483647 2\n"
    b = r.choice([2, 2, 3, 3, 4, 5, 7, 10, 12, 60])
    n = r.randint(1, 10 ** r.randint(1, 9))
    return f"{n} {b}\n"


def brute(s):
    # 由小到大先建好所有指數的展開式，再用反覆減去最大次方的方式組合
    n, b = map(int, s.split())
    table = {0: ""}

    def build(x):
        parts = []
        while x > 0:
            e = 0
            while b ** (e + 1) <= x:
                e += 1
            c = x // b ** e
            x -= c * b ** e
            if e == 0:
                piece = [str(c)]
            elif e == 1:
                piece = [str(c), "*", str(b)]
            elif any(ch in table[e] for ch in "+*^"):
                piece = [str(c), "*", str(b), "^(", table[e], ")"]
            else:
                piece = [str(c), "*", str(b), "^", table[e]]
            parts.append("".join(piece[2:] if e and c == 1 else piece))
        return "+".join(parts)

    for i in range(1, 32):
        table[i] = build(i)
    text = build(n)
    assert eval(text.replace("^", "**")) == n
    return f"{n} = {text}"
