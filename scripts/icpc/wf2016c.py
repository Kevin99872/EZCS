EN = "Ceiling Function"
TITLE = "二元搜尋樹的形狀"
DIFF = 1
STORY = """有 n 個數列，每個數列有 k 個不同的整數。把一個數列由左到右依序插入一棵空的二元搜尋樹：
・樹是空的，這個數就成為根。
・否則和根比較，比較小就插入左子樹，比較大就插入右子樹，對子樹重複同樣的規則。
插入過程不做任何平衡調整。只看樹的形狀 (哪些位置有節點，左右有別)，不看節點上的數值，請問這 n 個數列總共產生幾種不同的形狀？"""
INP = """第一行兩個整數 n、k。
接下來 n 行，每行 k 個不同的整數，代表一個數列。"""
OUT = "輸出不同形狀的數量。"
LIM = "1 ≤ n ≤ 50；1 ≤ k ≤ 20；1 ≤ 數值 ≤ 1000000。"
SOL = """
n, k = map(int, input().split())
shapes = set()
for _ in range(n):
    tree = {}                      # 位置編號 -> 數值；根是 1，左右子節點是 2i、2i+1
    for v in map(int, input().split()):
        i = 1
        while i in tree:
            i = 2 * i + (v > tree[i])
        tree[i] = v
    shapes.add(frozenset(tree))
print(len(shapes))
"""
FIXED = [
    "4 3\n5 2 8\n1 2 3\n20 30 10\n3 2 1\n",
    "1 1\n7\n",
    "3 4\n4 3 2 1\n9 7 5 3\n1 9 2 8\n",
    "2 2\n1 2\n2 1\n",
]


def gen(r, big):
    n, k = (50, 20) if big else (r.randint(1, 8), r.randint(1, 4))
    rows = []
    for _ in range(n):
        a = r.sample(range(1, 1000001 if big else 20), k)
        if big and rows and r.random() < 0.5:
            # 沿用前面某列的大小順序，形狀會相同；偶爾交換最後兩個數
            old = r.choice(rows)
            order, b = sorted(old), sorted(a)
            a = [b[order.index(x)] for x in old]
            if r.random() < 0.3:
                a[-1], a[-2] = a[-2], a[-1]
        rows.append(a)
    return f"{n} {k}\n" + "".join(" ".join(map(str, a)) + "\n" for a in rows)


def brute(s):
    # 用第一個數把其餘分成左右兩邊，遞迴寫出形狀字串
    def shape(a):
        if not a:
            return "."
        return "(" + shape([x for x in a if x < a[0]]) + shape([x for x in a if x > a[0]]) + ")"

    return str(len({shape(list(map(int, line.split()))) for line in s.strip().split("\n")[1:]}))
