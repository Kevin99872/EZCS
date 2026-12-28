EN = "Department of Redundancy Department"
TITLE = "多餘的函數相依"
DIFF = 2
STORY = """資料表的欄位以大寫字母表示。函數相依 X->Y (X、Y 是欄位的集合) 表示：只要知道 X 中所有欄位的值，就能決定 Y 中每個欄位的值。
已知一組欄位時，可以反覆套用函數相依：若某條的左邊欄位全部已知，它右邊的欄位也都變成已知。

給定 n 條函數相依，編號 1 到 n。如果從某一條的左邊欄位出發，只使用「其他 n-1 條」就能推得它右邊的所有欄位，這一條就是多餘的。
每一條都分開判斷，判斷時其他各條全部保留 (不會因為已經被判定為多餘而移除)。請找出所有多餘的函數相依。"""
INP = """第一行一個整數 n。
接下來 n 行，每行一條函數相依，格式為 X->Y，X 與 Y 都是非空的大寫字母字串，中間沒有空白。"""
OUT = "輸出一行，由小到大列出所有多餘的編號，以一個空白分隔；如果沒有，輸出 none。"
LIM = "1 ≤ n ≤ 100；同一個字串內的字母不重複；右邊至少有一個字母不在左邊。不同編號的內容可能完全相同。"
SOL = """
n = int(input())
fds = []
for _ in range(n):
    a, b = input().strip().split("->")
    fds.append((set(a), set(b)))
ans = []
for i in range(n):
    known = set(fds[i][0])
    changed = True
    while changed:
        changed = False
        for j in range(n):
            a, b = fds[j]
            if j != i and a <= known and not b <= known:
                known |= b
                changed = True
    if fds[i][1] <= known:
        ans.append(i + 1)
print(*ans if ans else ["none"])
"""
FIXED = [
    "5\nA->BC\nC->D\nAE->D\nD->A\nB->E\n",
    "2\nM->N\nN->M\n",
    "3\nXY->Z\nXY->Z\nZ->X\n",
]
N_BIG = 3


def gen(r, big):
    letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"[:26 if big else 5]
    n = 100 if big else r.randint(1, 6)
    k = r.choice([2, 3, 4]) if big else 2
    out = []
    while len(out) < n:
        a = r.sample(letters, r.randint(1 if not big else k - 1, k))
        b = r.sample(letters, r.randint(1, 2 if not big else 3))
        if not set(b) <= set(a):
            out.append("".join(a) + "->" + "".join(b))
    return "\n".join([str(n)] + out) + "\n"


def brute(s):
    # 語意定義：X->Y 可推得，等於每個對其他各條封閉的欄位集合，只要包含 X 就包含 Y
    _, *rows = s.split()
    names = sorted(set("".join(rows)) - set("->"))
    fds = [tuple(sum(1 << names.index(c) for c in side) for side in x.split("->")) for x in rows]
    res = []
    for i, (x, y) in enumerate(fds):
        others = fds[:i] + fds[i + 1:]
        if all(m & y == y for m in range(1 << len(names)) if m & x == x and all(m & a != a or m & b == b for a, b in others)):
            res.append(str(i + 1))
    return " ".join(res) or "none"
