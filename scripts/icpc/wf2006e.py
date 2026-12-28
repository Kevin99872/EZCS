EN = "Bit Compressor"
TITLE = "還原壓縮位元"
DIFF = 3
STORY = """有一種壓縮 01 字串的方法：找出原字串中每一段極大的連續 1 (左右都不能再延伸)，設長度為 n。
如果 n 的二進位寫法 (沒有前導 0) 的位數嚴格小於 n，就把這一段換成 n 的二進位寫法，否則保持不變；所有的 0 也都保持不變。
例如 0111110 有一段長度 5 的 1，會變成 01010；而 11 的長度是 2，二進位 10 並沒有比較短，所以不變。
現在只知道原字串的長度 L、原字串中 1 的個數 N，以及壓縮後的字串，請問有多少個不同的原字串符合這些資料？"""
INP = "第一行兩個整數 L、N。\n第二行是壓縮後的 01 字串。"
OUT = "輸出一個整數，代表符合的原字串個數；資料有誤、沒有任何原字串符合時輸出 0。"
LIM = "1 ≤ L ≤ 16000；0 ≤ N ≤ L；壓縮後的字串長度 1 到 40。"
SOL = """
L, N = map(int, input().split())
code = input().strip() + "0"       # 補一個 0，每段 1 後面就一定接著 0
size, zeros = len(code), L - N + 1

# ways[i][z] = {1 的個數: 還原方式數}：讀完前 i 個字，已經放了 z 個 0
ways = [[{} for _ in range(size + 1)] for _ in range(size + 1)]
ways[0][0][0] = 1
for i in range(size):
    # 從位置 i 開始的一段 1 可能是多長，以及下一個位置
    steps = []
    if code[i] == "0":
        steps.append((i + 1, 0))
    else:
        for j in range(i + 1, size):
            if code[j] == "0":
                part = code[i:j]
                if part in ("1", "11"):
                    steps.append((j + 1, len(part)))
                if 3 <= int(part, 2) <= N:
                    steps.append((j + 1, int(part, 2)))
    for z in range(size):
        for ones, c in ways[i][z].items():
            for j, n in steps:
                if ones + n <= N:
                    t = ways[j][z + 1]
                    t[ones + n] = t.get(ones + n, 0) + c
print(ways[size][zeros].get(N, 0) if zeros <= size else 0)
"""
FIXED = [
    "7 6\n10101\n",
    "5 3\n1100\n",
    "3 3\n11\n",
    "2 2\n10\n",
    "11 9\n1101101\n",
    "4 0\n0000\n",
]
N_BIG = 4


def _pack(s):
    out = []
    for part in s.split("0"):
        b = bin(len(part))[2:]
        out.append(b if len(b) < len(part) else part)
    return "0".join(out)


def gen(r, big):
    if big:
        mode = r.randint(0, 2)
        while True:
            if mode:
                runs = [r.choice([1, 2, 3, 5, r.randint(4, 40), r.randint(1000, 6000)]) for _ in range(r.randint(6, 14))]
            else:                              # 還原方式很多的情形
                k = r.randint(2, 6)
                runs = [5] * k + [1] * (20 - 2 * k)
                r.shuffle(runs)
            s = "0".join("1" * k for k in runs)
            if len(s) <= 16000 and 34 <= len(_pack(s)) <= 40:
                return f"{len(s)} {s.count('1')}\n{_pack(s)}\n"
    n = r.randint(1, 13)
    if r.random() < 0.15:
        c = "".join(r.choice("01") for _ in range(r.randint(1, 7)))
        return f"{n} {r.randint(0, n)}\n{c}\n"
    p = r.choice([0.5, 0.7, 0.8, 0.9])
    s = "".join("1" if r.random() < p else "0" for _ in range(n))
    k = s.count("1")
    if r.random() < 0.15:
        k = max(0, k - 1)
    return f"{n} {k}\n{_pack(s)}\n"


def brute(s):
    from itertools import combinations
    from re import sub
    a, code = s.split("\n")[:2]
    n, k = map(int, a.split())
    c = 0
    for pos in combinations(range(n), k):      # 列出所有原字串，照定義壓縮後比對
        t = "".join("1" if i in pos else "0" for i in range(n))
        c += sub("1+", lambda m: min(m[0], bin(len(m[0]))[2:], key=len), t) == code
    return str(c)
