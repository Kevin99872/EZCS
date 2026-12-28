EN = "Delivery Service"
TITLE = "定時往返的快遞網路"
DIFF = 3
STORY = """有 n 個城市，公司會依序雇用 m 位快遞員。第 i 位快遞員晚上待在城市 a_i，中午待在城市 b_i：
每天早上從 a_i 出發，中午到達 b_i，下午離開，傍晚回到 a_i，天天如此。

包裹必須一直由快遞員帶著，不能寄放在任何地方。兩位快遞員同一時間待在同一個城市時，可以互相轉交包裹，
也就是晚上待在同一城市的人可以互相轉交，中午待在同一城市的人也可以互相轉交；但一個只在晚上、另一個只在中午待在同一城市的兩人碰不到面。
快遞員待在某個城市時 (晚上或中午都可以)，能向該城市的客戶收件，也能把包裹交給該城市的客戶。運送天數沒有限制。

如果包裹可以從城市 u 送到城市 v，也可以從 v 送到 u，就說這兩個城市相通。
請在每雇用一位快遞員之後，求出有幾對城市 (u < v) 相通。"""
INP = """第一行兩個整數 n、m。
接下來 m 行，第 i 行兩個不同的整數 a_i b_i。可能有多位快遞員的 a、b 完全相同。"""
OUT = "共 m 行，第 i 行輸出雇用前 i 位快遞員之後，相通的城市對數。"
LIM = "2 ≤ n ≤ 1500；1 ≤ m ≤ 1500；1 ≤ a_i, b_i ≤ n，且 a_i ≠ b_i。"
SOL = """
n, m = map(int, input().split())
# 每個城市拆成「晚上」(v) 和「中午」(v + n) 兩點，快遞員把 a 的晚上和 b 的中午連在一起。
# 兩個城市相通，等同它們的兩點之中有任一點在同一個連通塊
comp = list(range(2 * n))
member = [[v] for v in range(2 * n)]
touch = [1] * (2 * n)               # 連通塊碰到幾個不同的城市
both = {}                           # 兩點分別在連通塊 x、y 的城市數，這些城市彼此會被重複計算
for v in range(n):
    both[v, v + n] = 1
total = 0


def pair(x, y):
    return (x, y) if x < y else (y, x)


for _ in range(m):
    a, b = map(int, input().split())
    x, y = comp[a - 1], comp[b - 1 + n]
    if x != y:
        if len(member[x]) > len(member[y]):
            x, y = y, x
        # 把小的 x 併入大的 y，只需更新 x 裡的城市
        for p in member[x]:
            if comp[p] == y:            # 已經隨同城市的另一點搬過去
                continue
            other = comp[p + n if p < n else p - n]
            touch[x] -= 1
            total -= touch[x]
            if other == x:
                # 晚上和中午都在 x，處理第一點時整個城市一起搬走
                comp[p] = y
                comp[p + n if p < n else p - n] = y
                total += touch[y]
                touch[y] += 1
                continue
            key = pair(x, other)
            both[key] -= 1
            total += both[key]
            if other != y:
                key = pair(y, other)
                total -= both.get(key, 0)
                both[key] = both.get(key, 0) + 1
                total += touch[y]
                touch[y] += 1
            comp[p] = y
        member[y] += member[x]
        member[x] = []
    print(total)
"""
FIXED = [
    "5 5\n1 2\n3 1\n3 2\n4 5\n1 5\n",
    "2 3\n1 2\n1 2\n2 1\n",
    "3 3\n1 2\n2 3\n3 1\n",
]
N_BIG = 2


def gen(r, big):
    n, m = (1500, 1500) if big else (r.randint(2, 7), r.randint(1, 9))
    out = [f"{n} {m}"]
    for _ in range(m):
        out.append(" ".join(map(str, r.sample(range(1, n + 1), 2))))
    return "\n".join(out) + "\n"


def brute(s):
    # 每次都重新搜尋：從每個城市收件，看包裹能轉交到哪些快遞員手上
    v = list(map(int, s.split()))
    n, m = v[:2]
    men, res = [], []
    for i in range(m):
        men.append((v[2 + 2 * i], v[3 + 2 * i]))
        go = {}
        for u in range(1, n + 1):
            has = [c for c in men if u in c]
            for c in has:
                has += [d for d in dict.fromkeys(men) if d not in has and (d[0] == c[0] or d[1] == c[1])]
            go[u] = {x for c in has for x in c}
        res.append(sum(b in go[a] and a in go[b] for a in go for b in go if a < b))
    return "\n".join(map(str, res))
