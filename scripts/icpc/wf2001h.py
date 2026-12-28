EN = "Professor Monotonic's Networks"
TITLE = "判斷排序網路"
DIFF = 2
STORY = """有 n 條線，編號 1 到 n，每條線一開始各放一個任意整數。接著依序描述 k 個比較器，比較器「i j」會取出線 i 與線 j 上的數，把較小的放回線 i，較大的放回線 j。注意 i 可能大於 j。
如果不論一開始放什麼數，全部比較器處理完後，線 1 到線 n 的數都由小到大 (可以相等)，這個網路就是排序網路。
每個比較器需要 1 單位時間。沒有共用線的比較器可以同時進行；有共用線的兩個比較器，後面的必須等前面的完成才能開始。每個比較器都會盡早開始，請求出全部完成的時間。"""
INP = """第一行兩個整數 n、k。
接下來 k 行，每行兩個不同的整數 i j，依序描述各個比較器。"""
OUT = """第一行：是排序網路輸出 yes，否則輸出 no。
第二行：輸出全部完成所需的時間，沒有比較器時為 0。"""
LIM = "1 ≤ n ≤ 12；0 ≤ k ≤ 150；n = 1 時 k = 0。"
SOL = """
n, k = map(int, input().split())
# 0-1 原理：只要對所有 0/1 輸入都能排好，就是排序網路。
# 每條線用一個大整數同時記錄 2^n 種輸入下的值
size = 1 << n
line = []
for i in range(n):
    block = ((1 << (1 << i)) - 1) << (1 << i)
    width = 2 << i
    while width < size:
        block |= block << width
        width *= 2
    line.append(block)
ready = [0] * n
for _ in range(k):
    i, j = map(int, input().split())
    i -= 1
    j -= 1
    line[i], line[j] = line[i] & line[j], line[i] | line[j]
    ready[i] = ready[j] = max(ready[i], ready[j]) + 1
print("yes" if all(a & ~b == 0 for a, b in zip(line, line[1:])) else "no")
print(max(ready))
"""
FIXED = [
    "3 3\n2 3\n1 3\n1 2\n",
    "1 0\n",
    "2 1\n2 1\n",
    "4 4\n1 3\n2 4\n1 2\n3 4\n",
    "5 0\n",
]
N_BIG = 2


def gen(r, big):
    n = 12 if big else r.randint(1, 5)
    if n == 1:
        return "1 0\n"
    net = []
    if big or r.random() < 0.6:
        for i in range(n):
            for j in range(n - 1 - i):
                net.append((j + 1, j + 2))
        if not big and r.random() < 0.5:
            net.pop(r.randrange(len(net)))
    for _ in range(150 - len(net) if big else r.randint(0, 4)):
        a, b = sorted(r.sample(range(1, n + 1), 2))
        if not big and r.random() < 0.15:
            a, b = b, a
        net.insert(r.randint(0, len(net)), (a, b))
    if big and r.random() < 0.5:
        net[-1] = (2, 1)
    return "\n".join([f"{n} {len(net)}"] + [f"{a} {b}" for a, b in net]) + "\n"


def brute(s):
    from itertools import permutations
    rows = [tuple(map(int, line.split())) for line in s.strip().split("\n")]
    n, net = rows[0][0], rows[1:]
    good = True
    for p in permutations(range(n)):
        v = [None] + list(p)
        for a, b in net:
            if v[a] > v[b]:
                v[a], v[b] = v[b], v[a]
        if v[1:] != sorted(p):
            good = False
            break
    # 逐個時間單位模擬：前面沒有未完成且共用線的比較器才能開始
    left, time = list(net), 0
    while left:
        busy, wait = set(), []
        for c in left:
            if busy & set(c):
                wait.append(c)
            busy |= set(c)
        left = wait
        time += 1
    return ("yes" if good else "no") + f"\n{time}"
