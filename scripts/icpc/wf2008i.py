EN = "Password Suspects"
TITLE = "推測可能的密碼"
DIFF = 3
STORY = """有一組長度為 N 的密碼，只由小寫英文字母組成。
已經知道 M 個片段，每個片段都以連續的形式出現在密碼的某個位置；片段之間可以互相重疊。
請計算有多少種密碼符合所有條件；數量不多時還要全部列出來。"""
INP = "第一行兩個整數 N、M。\n接下來 M 行，每行一個由小寫字母組成的片段。"
OUT = "第一行輸出符合條件的密碼總數。\n如果總數在 1 到 42 之間，接著依字典順序由小到大輸出所有密碼，每行一個；否則只輸出第一行。"
LIM = "1 ≤ N ≤ 25；0 ≤ M ≤ 8；片段長度 1 到 10，而且互不相同；保證答案不超過 10^15。"
SOL = """
import sys
from functools import lru_cache
sys.setrecursionlimit(10000)
N, M = map(int, input().split())
words = [input().strip() for _ in range(M)]

# 狀態：目前字串的結尾中，屬於某個片段開頭的最長部分
heads = {""} | {w[:i] for w in words for i in range(1, len(w) + 1)}
LETTERS = "abcdefghijklmnopqrstuvwxyz"
move = {}
for h in heads:
    for c in LETTERS:
        t = h + c
        while t not in heads:
            t = t[1:]
        move[h, c] = t
found = {h: sum(1 << i for i, w in enumerate(words) if h.endswith(w)) for h in heads}
# 走到相同狀態的字母合併計算
group = {}
for h in heads:
    cnt = {}
    for c in LETTERS:
        t = move[h, c]
        cnt[t] = cnt.get(t, 0) + 1
    group[h] = [(t, found[t], k) for t, k in cnt.items()]
FULL = (1 << M) - 1
longest = [0] * (FULL + 1)              # 還沒出現的片段中最長的長度
for mask in range(FULL + 1):
    longest[mask] = max([len(w) for i, w in enumerate(words) if not mask >> i & 1], default=0)


@lru_cache(None)
def count(left, h, mask):
    if longest[mask] > left + len(h):
        return 0
    if left == 0:
        return 1 if mask == FULL else 0
    return sum(k * count(left - 1, t, mask | f) for t, f, k in group[h])


total = count(N, "", 0)
print(total)


def show(left, h, mask, made):
    if left == 0:
        print(made)
        return
    for c in LETTERS:
        t = move[h, c]
        if count(left - 1, t, mask | found[t]):
            show(left - 1, t, mask | found[t], made + c)


if 1 <= total <= 42:
    show(N, "", 0, "")
"""
FIXED = [
    "5 2\naba\nbac\n",
    "1 0\n",
    "3 2\nabc\nabd\n",
    "4 3\nz\nzz\nzzz\n",
    "2 1\nq\n",
]
N_BIG = 3


def gen(r, big):
    if big:
        # 兩個長片段使用不同的字母，不可能重疊，答案就不會超過上限
        w = {"".join(r.choice("abc") for _ in range(r.randint(9, 10))), "".join(r.choice("xyz") for _ in range(r.randint(9, 10)))}
        while len(w) < 8:
            w.add("".join(r.choice("abcxyzmn") for _ in range(r.randint(1, 2))))
        w = sorted(w)
        r.shuffle(w)
        return "\n".join([f"25 {len(w)}"] + w) + "\n"
    n, m = r.randint(1, 6), r.randint(1, 3)
    if r.random() < 0.05:
        return f"{r.randint(1, 2)} 0\n"
    ab = r.choice(["ab", "abc", "abcd"])
    w = ["".join(r.choice(ab) for _ in range(max(1, n - r.randint(0, 2))))]
    for _ in range(m - 1):
        x = "".join(r.choice(ab) for _ in range(r.randint(1, n)))
        if x not in w:
            w.append(x)
    r.shuffle(w)
    return "\n".join([f"{n} {len(w)}"] + w) + "\n"


def brute(s):
    from itertools import product
    tok = s.split()
    n, words = int(tok[0]), tok[2:]
    res = set()
    for at in product(*[range(n - len(w) + 1) for w in words]):    # 試遍每個片段的位置
        cell = [None] * n
        for p, w in zip(at, words):
            for i, c in enumerate(w):
                if cell[p + i] not in (None, c):
                    break
                cell[p + i] = c
            else:
                continue
            break
        else:
            free = [i for i in range(n) if cell[i] is None]
            for fill in product("abcdefghijklmnopqrstuvwxyz", repeat=len(free)):
                for i, c in zip(free, fill):
                    cell[i] = c
                res.add("".join(cell))
    return "\n".join([str(len(res))] + (sorted(res) if len(res) <= 42 else []))
