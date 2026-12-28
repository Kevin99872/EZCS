EN = "Variable Radix Huffman Encoding"
TITLE = "R 進位霍夫曼編碼"
DIFF = 2
STORY = """有 N 個字母 (依序是大寫 A、B、C……)，已知各自的出現次數，要用數字 0 到 R-1 組成的字串替每個字母編碼。

先把每個字母各自當成一個節點。如果 N 不能寫成 k×(R-1)+R (k 是非負整數) 的形式，就加入最少個數的「虛擬節點」，讓節點總數符合這個形式；虛擬節點的次數是 0。
接著重複合併，直到只剩一個節點：
- 依次數由小到大選出 R 個節點。次數相同時，代表字母較早的優先。一個節點的代表字母，是它包含的所有字母中最早的那個；虛擬節點比所有字母都晚。
- 依照上述選出的順序，分別給這 R 個節點編號 0、1、……、R-1，然後合併成一個新節點，次數是它們的總和。

一個字母的編碼，是把包含它的節點在各次合併中得到的編號接起來，最後一次合併得到的編號放在最前面，第一次的放在最後面。"""
INP = """第一行兩個整數 R、N。
第二行 N 個整數，依序是各字母的出現次數。"""
OUT = """第一行輸出一個整數：每個字母的「出現次數 × 編碼長度」的總和。
接下來 N 行，依字母順序輸出「字母: 編碼」，冒號後面有一個空白。虛擬節點不輸出。"""
LIM = "2 ≤ R ≤ 10；2 ≤ N ≤ 26；出現次數 1 到 999。"
SOL = """
import heapq

R, N = map(int, input().split())
f = list(map(int, input().split()))
total = N
while total < R or (total - R) % (R - 1):
    total += 1
code = [""] * total
heap = [(f[i] if i < N else 0, i, [i]) for i in range(total)]
heapq.heapify(heap)
while len(heap) > 1:
    weight, members = 0, []
    for digit in range(R):
        w, _, group = heapq.heappop(heap)
        for i in group:
            code[i] = str(digit) + code[i]
        weight += w
        members += group
    heapq.heappush(heap, (weight, min(members), members))
print(sum(f[i] * len(code[i]) for i in range(N)))
for i in range(N):
    print(f"{chr(65 + i)}: {code[i]}")
"""
FIXED = [
    "3 4\n6 2 9 4\n",
    "10 3\n5 5 1\n",
    "2 6\n1 1 1 1 1 1\n",
    "2 12\n1 2 3 5 8 13 21 34 55 89 144 233\n",
]
N_BIG = 3


def gen(r, big):
    R = r.randint(2, 6) if big else r.randint(2, 5)
    N = r.randint(22, 26) if big else r.randint(2, 7)
    top = r.choice([30, 999]) if big else r.choice([3, 9, 40])
    return f"{R} {N}\n" + " ".join(str(r.randint(1, top)) for _ in range(N)) + "\n"


def brute(s):
    # 建出整棵樹再往下走訪得到編碼，並以枚舉碼長確認總長度是最佳值
    from fractions import Fraction
    R, N, *f = map(int, s.split())
    forest = [(f[i], chr(65 + i), chr(65 + i)) for i in range(N)]
    extra = 0
    while not any(k * (R - 1) + R == N + extra for k in range(30)):
        extra += 1
    forest += [(0, "~", None)] * extra
    while len(forest) > 1:
        forest.sort(key=lambda t: t[:2])
        kids, forest = forest[:R], forest[R:]
        forest.append((sum(k[0] for k in kids), min(k[1] for k in kids), kids))
    code = {}

    def walk(node, path):
        if isinstance(node[2], list):
            for d, kid in enumerate(node[2]):
                walk(kid, path + str(d))
        elif node[2]:
            code[node[2]] = path

    walk(forest[0], "")
    total = sum(f[ord(c) - 65] * len(p) for c, p in code.items())
    if N <= 7:
        order, best = sorted(f, reverse=True), [10 ** 9]

        def lengths(i, low, room, cost):
            if i == N:
                best[0] = min(best[0], cost)
                return
            for k in range(low, N):
                if Fraction(N - i, 1) / R ** (N - 1) <= room and Fraction(1, R ** k) <= room:
                    lengths(i + 1, k, room - Fraction(1, R ** k), cost + k * order[i])

        lengths(0, 1, Fraction(1), 0)
        assert best[0] == total, "總長度不是最佳值"
    return "\n".join([str(total)] + [f"{c}: {code[c]}" for c in sorted(code)])
