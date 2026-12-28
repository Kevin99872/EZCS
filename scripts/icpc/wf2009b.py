EN = "My Bad"
TITLE = "找出故障的邏輯閘"
DIFF = 2
STORY = """一個沒有迴路的邏輯電路有 N 個輸入、G 個邏輯閘與 U 個輸出。邏輯閘有四種：
a 是 AND、o 是 OR、x 是 XOR，都有兩個輸入；n 是 NOT，只有一個輸入。
電路中最多有一個邏輯閘故障，故障方式有三種：輸出永遠和正確值相反 (INVERT)、輸出永遠是 0 (ZERO)、輸出永遠是 1 (ONE)。
故障的閘對每次觀察都以同一種方式出錯，其他閘則依收到的輸入正常運算。
現在有 B 次觀察紀錄，每次記下電路的輸入與實際輸出。請依下列規則判斷：
1. 如果所有紀錄都和正常電路的輸出相同，視為沒有故障。
2. 否則檢查每一種「哪個閘、哪種故障方式」的組合；如果恰好一種組合能解釋全部的紀錄，就是答案。
3. 如果有兩種以上的組合都能解釋，視為無法判斷。"""
INP = """第一行三個整數 N、G、U。
接下來 G 行，依序描述邏輯閘 1 到 G：先是種類 (a、o、x、n)，後面是它的輸入來源。i3 表示電路的第 3 個輸入，g3 表示邏輯閘 3 的輸出；來源可以是編號更大的閘。
下一行 U 個整數，依序為每個電路輸出所連接的邏輯閘編號。
下一行一個整數 B。
最後 B 行，每行 N + U 個 0 或 1，前 N 個是電路的輸入，後 U 個是觀察到的輸出。"""
OUT = """輸出一行：
- 沒有故障輸出 OK。
- 找到唯一的組合時，輸出閘的編號與故障方式，例如 3 INVERT、3 ZERO 或 3 ONE。
- 無法判斷輸出 UNKNOWN。"""
LIM = "1 ≤ N ≤ 8；1 ≤ G, U ≤ 19；1 ≤ B ≤ 2^N；每次觀察的電路輸入都不相同；保證紀錄一定能用「沒有故障」或某一種組合解釋。"
SOL = """
import sys
data = iter(sys.stdin.read().split())
N, G, U = (int(next(data)) for _ in range(3))
gates = []
for _ in range(G):
    kind = next(data)
    gates.append((kind, [next(data) for _ in range(1 if kind == "n" else 2)]))
taps = [int(next(data)) - 1 for _ in range(U)]
B = int(next(data))
# 每條線用一個整數表示，第 b 個位元是第 b 次觀察的值
wires = [0] * (N + U)
for b in range(B):
    for i in range(N + U):
        wires[i] |= int(next(data)) << b
ALL = (1 << B) - 1

# 排出計算順序：來源都算好的閘才能算
order, done = [], set()
while len(order) < G:
    for g in range(G):
        if g not in done and all(s[0] == "i" or int(s[1:]) - 1 in done for s in gates[g][1]):
            order.append(g)
            done.add(g)


def explains(bad, how):
    out = [0] * G
    for g in order:
        kind, src = gates[g]
        v = [(wires if s[0] == "i" else out)[int(s[1:]) - 1] for s in src]
        if kind == "a":
            r = v[0] & v[1]
        elif kind == "o":
            r = v[0] | v[1]
        elif kind == "x":
            r = v[0] ^ v[1]
        else:
            r = v[0] ^ ALL
        if g == bad:
            r = {"INVERT": r ^ ALL, "ZERO": 0, "ONE": ALL}[how]
        out[g] = r
    return all(out[t] == wires[N + i] for i, t in enumerate(taps))


if explains(-1, ""):
    print("OK")
else:
    fit = [f"{g + 1} {how}" for g in range(G) for how in ("INVERT", "ZERO", "ONE") if explains(g, how)]
    print(fit[0] if len(fit) == 1 else "UNKNOWN")
"""
FIXED = [
    "2 2 2\nx i1 i2\na g1 i2\n1 2\n3\n0 1 1 0\n1 1 0 0\n1 0 1 0\n",
    "1 1 1\nn i1\n1\n1\n0 1\n",
    "2 1 1\no i1 i2\n1\n2\n0 0 1\n0 1 0\n",
    "1 2 1\nn g2\nn i1\n1\n2\n0 1\n1 0\n",
]
N_BIG = 3


def _eval(gates, x, g, bad, how):
    """直接照定義遞迴計算閘 g 的輸出"""
    kind, src = gates[g]
    v = [x[int(s[1:]) - 1] if s[0] == "i" else _eval(gates, x, int(s[1:]) - 1, bad, how) for s in src]
    r = {"a": min(v), "o": max(v), "x": sum(v) % 2, "n": 1 - v[0]}[kind]
    return r if g != bad else {"INVERT": 1 - r, "ZERO": 0, "ONE": 1}[how]


def gen(r, big):
    N, G, U = (8, 19, 19) if big else (r.randint(1, 3), r.randint(1, 4), r.randint(1, 3))
    name = list(range(1, G + 1))               # 打亂編號，來源不一定比較小
    r.shuffle(name)
    gates = [None] * G
    for k in range(G):
        kind = r.choice("aoxn")
        src = []
        for _ in range(1 if kind == "n" else 2):
            if k and r.random() < 0.6:
                src.append(f"g{name[r.randint(max(0, k - 6), k - 1)]}")
            else:
                src.append(f"i{r.randint(1, N)}")
        gates[name[k] - 1] = (kind, src)
    taps = [r.randrange(G) for _ in range(U)]
    bad, how = r.choice([-1] + list(range(G)) * (3 if big else 1)), r.choice(["INVERT", "ZERO", "ONE"])
    tests = [[i >> k & 1 for k in range(N)] for i in range(2 ** N)]
    r.shuffle(tests)
    tests = tests[:256 if big else r.randint(1, 2 ** N)]
    out = [f"{N} {G} {U}"] + [" ".join([k] + s) for k, s in gates] + [" ".join(str(t + 1) for t in taps), str(len(tests))]
    for x in tests:
        out.append(" ".join(map(str, x + [_eval(gates, x, t, bad, how) for t in taps])))
    return "\n".join(out) + "\n"


def brute(s):
    rows = [line.split() for line in s.strip().split("\n")]
    N, G, U = map(int, rows[0])
    gates = [(v[0], v[1:]) for v in rows[1:G + 1]]
    taps = [int(v) - 1 for v in rows[G + 1]]
    logs = [list(map(int, v)) for v in rows[G + 3:]]

    def fit(bad, how):
        return all(_eval(gates, v[:N], t, bad, how) == v[N + i] for v in logs for i, t in enumerate(taps))

    if fit(-1, ""):
        return "OK"
    res = [f"{g + 1} {how}" for g in range(G) for how in ("INVERT", "ZERO", "ONE") if fit(g, how)]
    assert res
    return res[0] if len(res) == 1 else "UNKNOWN"
