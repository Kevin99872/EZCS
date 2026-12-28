EN = "Page Hopping"
TITLE = "平均點擊次數"
DIFF = 1
STORY = """有 m 條單向的網頁連結，連結 a b 表示在網頁 a 點一下可以到網頁 b。只有出現在連結中的網頁才存在，而且從任何一個網頁出發，都保證能到達其他每一個網頁。
對每一組起點與終點不同的有序配對 (a 到 b 與 b 到 a 算兩組)，求出最少點擊次數，再計算所有配對的平均值。"""
INP = """第一行一個整數 m。
接下來 m 行，每行兩個整數 a b。a 與 b 不同，同一條連結不會重複出現。"""
OUT = "以最簡分數「p/q」輸出平均值，中間沒有空白；平均值是整數時 q 為 1，例如 2/1。"
LIM = "2 ≤ m ≤ 2000；網頁編號 1 到 100，編號不一定連續。"
SOL = """
from math import gcd

link = {}
for _ in range(int(input())):
    a, b = map(int, input().split())
    link.setdefault(a, []).append(b)
total = 0
for start in link:
    dist = {start: 0}
    queue = [start]
    for u in queue:
        for v in link[u]:
            if v not in dist:
                dist[v] = dist[u] + 1
                queue.append(v)
    total += sum(dist.values())
pairs = len(link) * (len(link) - 1)
g = gcd(total, pairs)
print(f"{total // g}/{pairs // g}")
"""
FIXED = [
    "6\n5 8\n8 5\n8 3\n3 9\n9 8\n5 3\n",
    "2\n100 1\n1 100\n",
    "4\n1 2\n2 3\n3 4\n4 1\n",
]
N_BIG = 2


def gen(r, big):
    n = 100 if big else r.randint(2, 7)
    names = r.sample(range(1, 101), n)
    links = {(names[i], names[i - 1]) for i in range(n)}
    extra = r.choice([100, 1900]) if big else r.randint(0, n * 2)
    for _ in range(extra):
        a, b = r.sample(names, 2)
        links.add((a, b))
    links = sorted(links)
    r.shuffle(links)
    return "\n".join([str(len(links))] + [f"{a} {b}" for a, b in links]) + "\n"


def brute(s):
    from fractions import Fraction
    edges = [tuple(map(int, line.split())) for line in s.strip().split("\n")[1:]]
    nodes = sorted({x for e in edges for x in e})
    d = {(a, b): 0 if a == b else 10 ** 6 for a in nodes for b in nodes}
    for e in edges:
        d[e] = 1
    for k in nodes:
        for i in nodes:
            for j in nodes:
                d[i, j] = min(d[i, j], d[i, k] + d[k, j])
    f = Fraction(sum(d.values()), len(nodes) * (len(nodes) - 1))
    return f"{f.numerator}/{f.denominator}"
