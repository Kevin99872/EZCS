EN = "Pattern Matching Prelims"
TITLE = "影像的重心位置"
DIFF = 1
STORY = """一張灰階影像有 R 列、C 行，每格是一個 0 到 100 的整數。
重心列是這樣決定的：對第 i 列，計算它上方所有格子的總和與下方所有格子的總和 (第 i 列本身不算，沒有格子時總和是 0)，兩者相差的絕對值最小的那一列就是重心列；如果有好幾列一樣小，取列號最大的。
重心行的決定方式相同，改成比較左邊所有格子與右邊所有格子的總和；一樣小時取行號最大的。"""
INP = """第一行兩個整數 R、C。
接下來 R 行，每行 C 個整數，為影像的內容。"""
OUT = "輸出一行兩個整數：重心列與重心行的編號，以一個空白分隔。編號都從 1 開始，列由上往下，行由左往右。"
LIM = "1 ≤ R, C；R + C ≤ 100。"
SOL = """
R, C = map(int, input().split())
g = [list(map(int, input().split())) for _ in range(R)]

def center(sums):
    total = sum(sums)
    before = 0
    best = None
    for i, x in enumerate(sums):
        diff = abs(before - (total - before - x))
        if best is None or diff <= best:
            best = diff
            ans = i + 1
        before += x
    return ans

print(center([sum(row) for row in g]), center([sum(col) for col in zip(*g)]))
"""
FIXED = [
    "3 4\n10 0 20 5\n0 30 0 40\n5 5 10 0\n",
    "2 3\n0 0 0\n0 0 0\n",
    "1 5\n100 0 0 0 100\n",
    "1 1\n7\n",
]
N_BIG = 3


def gen(r, big):
    R, C = r.choice([(50, 50), (60, 40), (35, 65), (90, 10)]) if big else (r.randint(1, 5), r.randint(1, 5))
    top = 100 if big else r.choice([1, 3, 100])
    # 各列各行的明暗不同，重心才不會總是在正中間
    a, b = [r.random() for _ in range(R)], [r.random() for _ in range(C)]
    if big:
        a, b = [x if i % 7 else 1 for i, x in enumerate(sorted(a))], sorted(b, reverse=r.random() < 0.5)
    return "\n".join([f"{R} {C}"] + [" ".join(str(int(r.randint(0, top) * a[i] * b[j] + r.random())) for j in range(C)) for i in range(R)]) + "\n"


def brute(s):
    # 每個候選都重新加總一次，從編號最大的開始找最小值
    v = list(map(int, s.split()))
    R, C = v[:2]
    cell = {(i, j): v[2 + i * C + j] for i in range(R) for j in range(C)}

    def gap(axis, k):
        return abs(sum(x for p, x in cell.items() if p[axis] < k) - sum(x for p, x in cell.items() if p[axis] > k))

    return " ".join(str(min(range(size - 1, -1, -1), key=lambda k: gap(axis, k)) + 1) for axis, size in ((0, R), (1, C)))
