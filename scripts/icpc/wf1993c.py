EN = "Kissin' Cousins"
TITLE = "最近的親屬關係"
DIFF = 3
STORY = """依序處理 n 個指令，記錄親屬關係並回答詢問。名字不同就是不同的人。
- 「R a b k」：記錄一個關係。k = 0 表示 a 和 b 是手足，也就是有一個共同的父或母 (這個人沒有給名字，每次都視為新的人)；k ≥ 1 表示 b 是 a 往上第 k 代的長輩 (k = 1 是父母，k = 2 是祖父母，依此類推)，中間各代都是沒有給名字的新的人。
- 「F a b」：只根據在它之前的 R 指令，回答 a 和 b 最近的關係。

兩人的關係有兩種：
- 直系：其中一人是另一人往上第 p 代的長輩 (p ≥ 1)，記為 descendant-p。
- 旁系：兩人有共同長輩，與該長輩分別相差 s 代和 t 代 (s, t ≥ 1)，記為 cousin-m-n，其中 m = min(s, t) - 1，n = |s - t|。

一個人可以有任意多個父母，兩人之間也可能同時有好幾種關係。直系一律比旁系近；直系之間 p 較小的較近；旁系之間 m 較小的較近，m 相同時 n 較小的較近。"""
INP = """第一行一個整數 n。
接下來 n 行，每行一個指令，格式如上，各項以一個空白分隔。"""
OUT = "每個 F 指令輸出一行：descendant-p、cousin-m-n (其中 p、m、n 換成數字)，或是 not related (兩人沒有任何關係)。"
LIM = """1 ≤ n ≤ 200；名字由 1 到 5 個英文字母組成，區分大小寫；每個指令中的 a 和 b 不同；0 ≤ k ≤ 99。
至少有一個 F 指令；不會出現某人是自己長輩的情況。"""
SOL = """
import heapq

up = {}

def ancestors(a):
    # 各長輩與 a 相差的最少代數
    dist = {}
    heap = [(0, a)]
    while heap:
        d, x = heapq.heappop(heap)
        if x in dist:
            continue
        dist[x] = d
        for y, k in up.get(x, []):
            if y not in dist:
                heapq.heappush(heap, (d + k, y))
    return dist

for i in range(int(input())):
    q = input().split()
    if q[0] == "R":
        a, b, k = q[1], q[2], int(q[3])
        if k:
            up.setdefault(a, []).append((b, k))
        else:
            parent = "#" + str(i)
            up.setdefault(a, []).append((parent, 1))
            up.setdefault(b, []).append((parent, 1))
        continue
    a, b = q[1], q[2]
    da, db = ancestors(a), ancestors(b)
    if b in da or a in db:
        print(f"descendant-{da.get(b) or db.get(a)}")
        continue
    both = [(min(da[c], db[c]) - 1, abs(da[c] - db[c])) for c in da if c in db]
    if both:
        print("cousin-%d-%d" % min(both))
    else:
        print("not related")
"""
FIXED = [
    "9\nR Amy Bob 1\nR Cat Bob 3\nF Amy Cat\nF Cat Bob\nR Dan Amy 0\nF Dan Cat\nR Eve Dan 2\nF Eve Amy\nF Amy Bob\n",
    "7\nF x y\nR x P 5\nR y P 7\nF y x\nR x Q 2\nR y Q 20\nF x y\n",
    "5\nR a b 9\nR a c 2\nR c b 3\nF b a\nF a A\n",
]
N_BIG = 3


def gen(r, big):
    import string
    if big:
        people = list({"".join(r.choice(string.ascii_letters) for _ in range(r.randint(3, 5))) for _ in range(30)})
        people.sort()
        r.shuffle(people)
    else:
        people = r.sample(["A", "b", "Cy", "Dee", "Eva", "eva"], r.randint(3, 6))
    n = 200 if big else r.randint(3, 11)
    out = []
    # people 中較後面的人是較早的世代，親子關係只往後連，所以不會有循環
    for i in range(n):
        a, b = sorted(r.sample(range(len(people)), 2))
        if i == n - 1 or r.random() < 0.4:
            if r.random() < 0.5:
                a, b = b, a
            out.append(f"F {people[a]} {people[b]}")
        elif r.random() < 0.15:
            out.append(f"R {people[b]} {people[a]} 0")
        else:
            k = r.randint(1, 99) if big and r.random() < 0.3 else r.randint(1, 4)
            out.append(f"R {people[a]} {people[b]} {k}")
    return "\n".join([str(n)] + out) + "\n"


def brute(s):
    # 把中間各代都建成真正的節點，列出所有往上走的路徑長度
    parents, res, fresh = {}, [], [0]

    def new():
        fresh[0] += 1
        return fresh[0]

    def lengths(a):
        layer, d, got = {a}, 0, set()
        while layer:
            got |= {(x, d) for x in layer}
            layer = {y for x in layer for y in parents.get(x, [])}
            d += 1
        return got

    for line in s.strip().split("\n")[1:]:
        q = line.split()
        if q[0] == "R":
            a, b, k = q[1], q[2], int(q[3])
            if k == 0:
                p = new()
                parents.setdefault(a, []).append(p)
                parents.setdefault(b, []).append(p)
            while k > 0:
                p = b if k == 1 else new()
                parents.setdefault(a, []).append(p)
                a, k = p, k - 1
            continue
        found = []
        for x, i in lengths(q[1]):
            for y, j in lengths(q[2]):
                if x == y:
                    found.append((0, max(i, j), 0) if min(i, j) == 0 else (1, min(i, j) - 1, abs(i - j)))
        if not found:
            res.append("not related")
        else:
            kind, u, v = min(found)
            res.append(f"cousin-{u}-{v}" if kind else f"descendant-{u}")
    return "\n".join(res)
