EN = "Spreadsheet Calculator"
TITLE = "試算表求值"
DIFF = 2
STORY = """試算表有 R 列、C 行。列由上到下用大寫字母 A、B、C…… 表示，行由左到右用數字 0、1、2…… 表示，例如 B0 是第二列第一行的儲存格。
每個儲存格的內容是下列其中一種：
- 一個整數，可能帶負號。
- 一個算式：由儲存格名稱或不帶正負號的整數組成，彼此以 + 或 - 連接，第一項一定是儲存格名稱。算式也可以只有一個儲存格名稱。

請算出每個儲存格的值。如果有儲存格直接或間接參照到自己，它就無法求值；參照到無法求值的儲存格的算式，也同樣無法求值。"""
INP = """第一行兩個整數 R、C。
接下來 R×C 行，由上到下、同一列由左到右，每行是一個儲存格的內容，中間沒有空白。算式只會參照試算表範圍內的儲存格。"""
OUT = """如果全部都能求值，輸出 R 行，每行 C 個整數，以一個空白分隔。
否則只輸出無法求值的儲存格，依輸入順序每行一個，格式為「名稱: 原本的內容」，冒號後面有一個空白。"""
LIM = "1 ≤ R ≤ 20；1 ≤ C ≤ 10；每個儲存格的內容最多 75 個字元；所有數字與儲存格的值，絕對值都小於 10000。"
SOL = """
import re

R, C = map(int, input().split())
names = [chr(65 + i) + str(j) for i in range(R) for j in range(C)]
text = {k: input().strip() for k in names}
terms = {k: re.findall(r"([+-]?)([A-Z]?[0-9]+)", text[k]) for k in names}
need = {k: 0 for k in names}
users = {k: [] for k in names}
for k in names:
    for sign, x in terms[k]:
        if x[0].isalpha():
            need[k] += 1
            users[x].append(k)
value = {}
todo = [k for k in names if need[k] == 0]
while todo:
    k = todo.pop()
    total = 0
    for sign, x in terms[k]:
        v = value[x] if x[0].isalpha() else int(x)
        total += -v if sign == "-" else v
    value[k] = total
    for u in users[k]:
        need[u] -= 1
        if need[u] == 0:
            todo.append(u)
if len(value) == len(names):
    for i in range(R):
        print(*(value[k] for k in names[i * C:i * C + C]))
else:
    for k in names:
        if k not in value:
            print(f"{k}: {text[k]}")
"""
FIXED = [
    "2 3\n-4\nB2-A0\nA1+10-B1\n7\nB0+B0\nB0-2\n",
    "2 2\nB1+1\nA0-3\n12\nA0+B0\n",
    "1 1\nA0\n",
]
N_BIG = 3


def gen(r, big):
    R, C = (20, 10) if big else (r.randint(1, 3), r.randint(1, 3))
    names = [chr(65 + i) + str(j) for i in range(R) for j in range(C)]
    cyclic = r.random() < 0.35
    while True:
        rank = names[:]
        r.shuffle(rank)
        text, val = {}, {}
        for i, k in enumerate(rank):
            if i == 0 or r.random() < 0.3:
                val[k] = r.randint(-99, 99)
                text[k] = str(val[k])
                continue
            x = r.choice(rank[max(0, i - 20):i])
            text[k], val[k] = x, val[x]
            for _ in range(r.randint(0, 12 if big else 3)):
                sign = r.choice("+-")
                # 值太大時改成往 0 靠近
                x = r.choice(rank[:i])
                if r.random() < 0.3:
                    x, v = (lambda t: (str(t), t))(r.randint(0, 50))
                else:
                    v = val[x]
                if abs(val[k]) > 2000:
                    sign = "-" if (v > 0) == (val[k] > 0) else "+"
                text[k] += sign + x
                val[k] += v if sign == "+" else -v
        if all(abs(v) < 10000 for v in val.values()) and all(len(t) <= 75 for t in text.values()):
            break
    if cyclic:
        for _ in range(r.randint(1, 2)):
            text[r.choice(names)] = r.choice(names) + r.choice(["", "+1", "-" + r.choice(names)])
    return "\n".join([f"{R} {C}"] + [text[k] for k in names]) + "\n"


def brute(s):
    # 反覆掃描整張表，直到沒有新的儲存格能算出來
    first, *rows = s.strip().split("\n")
    R, C = map(int, first.split())
    val = [None] * (R * C)
    for _ in range(R * C):
        for p in range(R * C):
            total, sign, token, ok = 0, 1, "", True
            for ch in rows[p] + "+":
                if ch not in "+-":
                    token += ch
                    continue
                if token:
                    if token[0] >= "A":
                        v = val[(ord(token[0]) - 65) * C + int(token[1])]
                    else:
                        v = int(token)
                    if v is None:
                        ok = False
                        break
                    total += sign * v
                sign, token = (1 if ch == "+" else -1), ""
            if ok:
                val[p] = total
    if None in val:
        return "\n".join(f"{chr(65 + p // C)}{p % C}: {rows[p]}" for p in range(R * C) if val[p] is None)
    return "\n".join(" ".join(map(str, val[i * C:i * C + C])) for i in range(R))
