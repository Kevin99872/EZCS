EN = "According to Bartjens"
TITLE = "插入運算子湊出 2000"
DIFF = 2
STORY = """給你一串數字字元。請在相鄰的字元之間插入 +、-、* (每個間隔最多插入一個，也可以不插入，但整串至少要插入一個)，使算式的值等於 2000。
算式依一般規則計算：先乘後加減，同級由左到右。
被分開後的每個數必須是正確的寫法：0 只能寫成單獨一個 0，其他數不能以 0 開頭。運算子只能放在兩個數之間，不能當作正負號。
請列出所有可行的算式。"""
INP = "一行一個只由數字 0 到 9 組成的字串 (可能以 0 開頭)。"
OUT = """每行輸出一個可行的算式，不含空白與等號，並依 ASCII 字典序由小到大排列 (各字元的大小順序為 * < + < - < 0 < 1 < ... < 9)。
沒有可行的算式時輸出 IMPOSSIBLE。"""
LIM = "字串長度 1 到 9。"
SOL = """
s = input().strip()
n = len(s)
found = []

def go(i, text, done, sign, prod):
    # done 是已確定的加減總和，sign * prod 是目前還在累乘的項
    for j in range(i + 1, n + 1):
        if j > i + 1 and s[i] == "0":
            break
        num = s[i:j]
        cur = prod * int(num)
        if j == n:
            if i > 0 and done + sign * cur == 2000:
                found.append(text + num)
            continue
        total = done + sign * cur
        go(j, text + num + "*", done, sign, cur)
        go(j, text + num + "+", total, 1, 1)
        go(j, text + num + "-", total, -1, 1)

go(0, "", 0, 1, 1)
print("\\n".join(sorted(found)) if found else "IMPOSSIBLE")
"""
FIXED = [
    "450050\n",
    "2000\n",
    "20005\n",
    "20000\n",
    "7\n",
    "125160\n",
]


def gen(r, big):
    if big:
        return "250800000\n"
    k = r.random()
    if k < 0.2:
        s = "".join(r.choice("0123456789") for _ in range(r.randint(1, 6)))
    elif k < 0.6:
        a = r.choice([1, 2, 4, 5, 8, 10, 16, 20, 25, 40, 50, 80, 100, 125, 200, 250, 400, 500, 1000])
        s = f"{a}{2000 // a}"
    elif k < 0.8:
        a = r.randint(1, 1999)
        s = f"{a}{2000 - a}"
    else:
        a = r.randint(1, 99)
        s = f"{2000 + a}{a}"
    while len(s) < 6 and r.random() < 0.4:
        s = r.choice([s + "0", s + "1", "1" + s, "0" + s])
    return s[:7] + "\n"


def brute(s):
    import re
    from itertools import product
    s = s.strip()
    res = []
    for ops in product(["", "+", "-", "*"], repeat=len(s) - 1):
        e = "".join(a + b for a, b in zip(s, ops)) + s[-1]
        if any(ops) and not re.search(r"(^|\D)0\d", e) and eval(e) == 2000:
            res.append(e)
    return "\n".join(sorted(res)) or "IMPOSSIBLE"
