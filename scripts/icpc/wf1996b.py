EN = "Calling Circles"
TITLE = "通話圈分組"
DIFF = 2
STORY = """給定 m 筆通話紀錄，「a b」表示 a 打電話給 b。
如果 a 打給 b，或是 a 打給某人、那人再打給別人，這樣一路傳下去可以到達 b，就說 a 能聯絡到 b。
兩個人如果能互相聯絡到對方，就屬於同一個通話圈。不能和任何其他人互相聯絡的人，自己單獨成為一圈。
請把所有出現過的人分成各個通話圈。"""
INP = """第一行一個整數 m。
接下來 m 行，每行兩個以空白分隔的名字 a b，代表一筆通話紀錄，同樣的紀錄可能重複出現。"""
OUT = """每個通話圈輸出一行，圈內的名字依 ASCII 順序由小到大排列，以一個空白分隔。
各行之間依該行第一個名字的 ASCII 順序由小到大排列。"""
LIM = "1 ≤ m ≤ 500；最多 25 個不同的人；名字由 1 到 25 個英文字母組成，區分大小寫；同一筆紀錄的 a 和 b 不同。"
SOL = """
calls = [input().split() for _ in range(int(input()))]
people = sorted({x for c in calls for x in c})
reach = {x: {x} for x in people}
for a, b in calls:
    reach[a].add(b)
for k in people:
    for x in people:
        if k in reach[x]:
            reach[x] |= reach[k]
done = set()
for x in people:
    if x not in done:
        circle = [y for y in people if y in reach[x] and x in reach[y]]
        done.update(circle)
        print(*circle)
"""
FIXED = [
    "6\nTom Amy\nAmy Joe\nJoe Tom\nJoe Zoe\nZoe Kim\nKim Zoe\n",
    "3\nb a\na C\nb C\n",
    "4\nx y\nx y\ny x\nx y\n",
]
N_BIG = 3


def gen(r, big):
    if big:
        letters = "abcdefghijklmnopqrstuvwxyz"
        names = sorted({r.choice(letters).upper() + "".join(r.choice(letters) for _ in range(r.randint(2, 24))) for _ in range(24)})
        r.shuffle(names)
        # 分成幾群：群內任意通話，跨群只往後面的群打，才會有多個通話圈
        group = [r.randrange(7) for _ in names]
        calls = []
        while len(calls) < 400:
            a, b = r.sample(range(len(names)), 2)
            if group[a] <= group[b]:
                calls.append(f"{names[a]} {names[b]}")
    else:
        names = r.sample(["Al", "al", "B", "Cat", "Di", "E"], r.randint(2, 6))
        calls = [" ".join(r.sample(names, 2)) for _ in range(r.randint(1, 9))]
    return "\n".join([str(len(calls))] + calls) + "\n"


def brute(s):
    # 列舉所有不重複經過同一人的通話路徑，再依定義分組
    w = s.split()[1:]
    calls, people = list(zip(w[::2], w[1::2])), set(w)
    linked = set()

    def go(path):
        linked.add((path[0], path[-1]))
        for a, b in calls:
            if a == path[-1] and b not in path:
                go(path + [b])

    for x in people:
        go([x])
    groups = {tuple(sorted(y for y in people if (x, y) in linked and (y, x) in linked)) for x in people}
    return "\n".join(" ".join(g) for g in sorted(groups))
