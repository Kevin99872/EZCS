EN = "Petri Net Simulation"
TITLE = "派翠網模擬"
DIFF = 1
STORY = """有 p 個位置與 t 個轉移。每個位置放著若干個代幣，每個轉移有一串輸入位置與一串輸出位置，同一個位置可以在串列中重複出現。
轉移發動時，輸入串列中每出現一次某位置，就從該位置拿走 1 個代幣；接著輸出串列中每出現一次某位置，就在該位置放入 1 個代幣。所有輸入位置的代幣都夠拿時，這個轉移才可以發動 (例如位置 2 在輸入串列出現兩次，就至少要有 2 個代幣)。
每一步都發動「目前可以發動的轉移中編號最小的那一個」，最多發動 f 次。若還沒發動滿 f 次就沒有任何轉移可以發動，模擬提前結束。"""
INP = """第一行一個整數 p。
第二行 p 個整數，依序是位置 1 到 p 的初始代幣數。
第三行一個整數 t。
接下來 t 行，每行描述一個轉移，由若干個非零整數組成，最後以 0 結尾：-x 表示輸入位置 x，x 表示輸出位置 x。每個轉移至少有一個輸入位置與一個輸出位置。
最後一行一個整數 f。"""
OUT = """第一行：若成功發動滿 f 次 (不論之後還能不能再發動)，輸出「still live after f transitions」；否則輸出「dead after k transitions」，k 是實際發動的次數。f 與 k 都以數字表示。
第二行：先輸出「Places with tokens:」，再依編號由小到大，對每個代幣數大於 0 的位置接上「 編號 (代幣數)」(編號前後各有一個空白)。"""
LIM = "1 ≤ p, t ≤ 99；每個初始代幣數 0 到 100；每個轉移最多 10 個非零整數；1 ≤ f ≤ 1000。"
SOL = """
p = int(input())
have = [0] + list(map(int, input().split()))
rules = []
for _ in range(int(input())):
    need, change = {}, {}
    for x in map(int, input().split()):
        if x < 0:
            need[-x] = need.get(-x, 0) + 1
        if x:
            change[abs(x)] = change.get(abs(x), 0) + (1 if x > 0 else -1)
    rules.append((need, change))
f = int(input())
done = 0
while done < f:
    for need, change in rules:
        if all(have[x] >= c for x, c in need.items()):
            for x, c in change.items():
                have[x] += c
            done += 1
            break
    else:
        break
print(f"still live after {f} transitions" if done == f else f"dead after {done} transitions")
print("Places with tokens:" + "".join(f" {i} ({c})" for i, c in enumerate(have) if c))
"""
FIXED = [
    "3\n4 1 0\n2\n-1 -2 3 0\n-3 -1 2 0\n50\n",
    "2\n0 0\n1\n-1 2 2 0\n5\n",
    "4\n0 3 0 1\n2\n-2 -2 -4 1 0\n-1 1 3 0\n3\n",
]


def gen(r, big):
    p = 99 if big else r.randint(1, 4)
    t = 99 if big else r.randint(1, 4)
    out = [str(p), " ".join(str(r.randint(0, 100 if big else 3)) for _ in range(p)), str(t)]
    for _ in range(t):
        a = [-r.randint(1, p) for _ in range(r.randint(1, 5 if big else 3))]
        b = [r.randint(1, p) for _ in range(r.randint(1, 5 if big else 3))]
        row = a + b
        r.shuffle(row)
        out.append(" ".join(map(str, row + [0])))
    out.append(str(1000 if big else r.randint(1, 12)))
    return "\n".join(out) + "\n"


def brute(s):
    # 把每個代幣當成獨立物品，逐一嘗試移除
    lines = [list(map(int, x.split())) for x in s.strip().split("\n")]
    bag = [i + 1 for i, c in enumerate(lines[1]) for _ in range(c)]
    moves, f = lines[3:-1], lines[-1][0]
    text = f"still live after {f} transitions"
    for k in range(f):
        after = None
        for mv in moves:
            trial = list(bag)
            try:
                for x in mv:
                    if x < 0:
                        trial.remove(-x)
            except ValueError:
                continue
            after = trial + [x for x in mv if x > 0]
            break
        if after is None:
            text = f"dead after {k} transitions"
            break
        bag = after
    return text + "\nPlaces with tokens:" + "".join(f" {i} ({bag.count(i)})" for i in sorted(set(bag)))
