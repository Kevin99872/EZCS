EN = "Consanguine Calculations"
TITLE = "親子血型推算"
DIFF = 1
STORY = """每個人有兩個 ABO 基因 (各為 A、B、O 之一) 與兩個 Rh 基因 (各為 + 或 -)。
ABO 血型的判定：AA、AO 是 A 型，BB、BO 是 B 型，AB 是 AB 型，OO 是 O 型。
Rh 的判定：兩個基因中至少有一個 + 就是 +，兩個都是 - 才是 -。血型寫成 ABO 型加上 Rh，例如 AB-。
小孩從父母雙方各得到一個 ABO 基因與一個 Rh 基因，都是從對方的兩個之中任取一個。
現在知道父母與小孩三人之中兩人的血型，請列出第三人所有可能的血型。"""
INP = "一行三個以空白分隔的字串，依序為父母其中一人、父母另一人、小孩的血型，其中恰好一個是問號 ?。字母 O 是大寫英文字母。"
OUT = """輸出一行，列出問號所有可能的血型，以一個空白分隔，順序固定為 A+ A- B+ B- AB+ AB- O+ O-。
如果沒有任何血型符合，輸出 IMPOSSIBLE。"""
LIM = "已知的血型一定是 A+、A-、B+、B-、AB+、AB-、O+、O- 之一。"
SOL = """
from itertools import product
TYPES = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"]


def blood(g1, g2, r1, r2):
    abo = "".join(sorted({g1, g2} - {"O"})) or "O"
    return abo + ("+" if "+" in (r1, r2) else "-")


people = {t: [] for t in TYPES}      # 每種血型可能的基因組合
for g in product("ABO", "ABO", "+-", "+-"):
    people[blood(*g)].append(g)


def possible(x, y, child):
    for p in people[x]:
        for q in people[y]:
            for i, j, k, m in product((0, 1), repeat=4):
                if blood(p[i], q[j], p[2 + k], q[2 + m]) == child:
                    return True
    return False


line = input().split()
answer = []
for t in TYPES:
    if possible(*[t if v == "?" else v for v in line]):
        answer.append(t)
print(*answer if answer else ["IMPOSSIBLE"])
"""
FIXED = [
    "A- B- ?\n",
    "? O+ AB+\n",
    "O- O- ?\n",
    "A- ? B+\n",
    "? AB- A-\n",
]


def gen(r, big):
    t = ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"]
    v = [r.choice(t) for _ in range(3)]
    v[0 if big else r.randint(0, 2)] = "?"
    return " ".join(v) + "\n"


N_BIG = 3


def brute(s):
    # 不列舉基因，直接用遺傳規則判斷
    def ok(x, y, c):
        a, b, k = x[:-1], y[:-1], c[:-1]
        if c[-1] == "+" and x[-1] == y[-1] == "-":
            return False
        if k == "O":
            return "AB" not in (a, b)
        if k == "AB":
            return ("A" in a and "B" in b) or ("B" in a and "A" in b)
        if k not in a and k not in b:
            return False
        # 有一方給 k，另一方給 k 或 O；只有 AB 不能給 O，但 AB 本身能給 k
        return True

    v = s.split()
    res = [t for t in "A+ A- B+ B- AB+ AB- O+ O-".split() if ok(*[t if x == "?" else x for x in v])]
    return " ".join(res) or "IMPOSSIBLE"
