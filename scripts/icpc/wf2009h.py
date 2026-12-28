EN = "The Ministers' Major Mess"
TITLE = "讓每位委員滿意的表決"
DIFF = 3
STORY = """有 B 個議案與 M 位委員，每個議案最後不是通過就是否決。
每位委員對其中 k 個議案表達了意見 (1 ≤ k ≤ 4)，每個意見是希望通過 (y) 或希望否決 (n)。
只有在被採納的意見數嚴格超過 k 的一半時，這位委員才會滿意。
請判斷能不能讓所有委員都滿意；如果可以，再指出哪些議案的結果是唯一確定的。"""
INP = """第一行兩個整數 B、M。
接下來 M 行，每行先是 k，後面接著 k 組意見，每組是議案編號與 y 或 n，全部以空白分隔。同一位委員不會對同一個議案重複表態。"""
OUT = """無法讓所有委員滿意時輸出 impossible。
否則輸出一個長度為 B 的字串，第 i 個字元對應議案 i：在所有可行的表決結果中都通過則為 y，都否決則為 n，兩種情形都有則為 ?。"""
LIM = "1 ≤ B ≤ 100；1 ≤ M ≤ 500。"
SOL = """
B, M = map(int, input().split())
# 節點 2*i 表示議案 i 通過，2*i+1 表示否決；reach 用位元記錄選了某個結果後必須跟著成立的結果
reach = [1 << v for v in range(2 * B)]
for _ in range(M):
    v = input().split()
    want = [2 * (int(b) - 1) + (c == "n") for b, c in zip(v[1::2], v[2::2])]
    for x in want:
        if len(want) <= 2:
            reach[x ^ 1] |= 1 << x          # 每個意見都必須採納
        else:
            for y in want:                   # 最多一個不採納，其餘都要採納
                if y != x:
                    reach[x ^ 1] |= 1 << y
for k in range(2 * B):
    for i in range(2 * B):
        if reach[i] >> k & 1:
            reach[i] |= reach[k]

yes_side = sum(1 << 2 * i for i in range(B))
ok = [not (s & (s >> 1) & yes_side) for s in reach]      # 沒有議案同時通過又否決
answer = ""
for i in range(B):
    yes, no = ok[2 * i], ok[2 * i + 1]
    if not yes and not no:
        answer = "impossible"
        break
    answer += "?" if yes and no else "y" if yes else "n"
print(answer)
"""
FIXED = [
    "4 3\n3 1 y 2 y 3 n\n2 4 y 1 n\n1 4 y\n",
    "2 2\n1 2 y\n1 2 n\n",
    "5 1\n4 1 y 2 n 3 y 4 y\n",
    "3 3\n2 1 y 2 y\n3 1 n 2 n 3 y\n1 3 y\n",
]
N_BIG = 3


def gen(r, big):
    B, M = (100, r.choice([60, 150, 500])) if big else (r.randint(1, 6), r.randint(1, 5))
    plan = [r.choice("yn") for _ in range(B)]
    keep = 0 if big else r.random() * 0.4      # 小測資允許互相矛盾
    out = [f"{B} {M}"]
    for _ in range(M):
        k = min(B, r.choice([3, 4, 4, 4]) if big and r.random() < 0.97 else r.randint(1, 4))
        pick = r.sample(range(B), k)
        votes = [plan[b] for b in pick]
        if k > 2 and r.random() < 0.7:         # 最多一個意見和預設結果不同
            j = r.randrange(k)
            votes[j] = "n" if votes[j] == "y" else "y"
        votes = [r.choice("yn") if r.random() < keep else v for v in votes]
        out.append(" ".join([str(k)] + [f"{b + 1} {v}" for b, v in zip(pick, votes)]))
    return "\n".join(out) + "\n"


def brute(s):
    from itertools import product
    rows = [line.split() for line in s.strip().split("\n")]
    B = int(rows[0][0])
    good = []
    for plan in product("yn", repeat=B):       # 試遍所有表決結果
        if all(2 * sum(plan[int(b) - 1] == c for b, c in zip(v[1::2], v[2::2])) > int(v[0]) for v in rows[1:]):
            good.append(plan)
    if not good:
        return "impossible"
    return "".join(c[0] if len(set(c)) == 1 else "?" for c in zip(*good))
