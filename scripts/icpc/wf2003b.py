EN = "Light Bulbs"
TITLE = "接錯線的燈泡開關"
DIFF = 2
STORY = """有 n 顆燈泡排成一列，由左到右編號 1 到 n，另外有 n 個開關。按下開關 i 會讓燈泡 i-1、i、i+1 中實際存在的燈泡全部反轉 (亮變暗、暗變亮)。所以頭尾兩個開關各影響 2 顆燈泡，n = 1 時開關只影響唯一的那顆燈泡。
燈泡的狀態用一個整數表示：把它寫成 n 位的二進位，最左邊的位元是燈泡 1，1 是亮、0 是暗。
給定初始狀態 A 與目標狀態 B，n 是 A 與 B 中較大者的二進位位數。請找出按最少次開關就能從 A 變成 B 的方法。
開關的按法同樣用一個整數表示：寫成 n 位二進位後，最左邊的位元是開關 1，1 代表要按、0 代表不按。如果最少次數的方法不只一種，選整數值最小的。"""
INP = "一行兩個十進位整數 A、B。"
OUT = "以十進位輸出代表按法的整數；無法達成時輸出 impossible。"
LIM = "0 ≤ A, B < 10^100，且至少一個大於 0。"
SOL = """
a, b = map(int, input().split())
n = max(a, b).bit_length()
diff = [int(c) for c in bin(a ^ b)[2:].zfill(n)]
plans = []
for first in (0, 1):
    # 決定開關 1 之後，燈泡 i 只剩開關 i+1 能調整，其餘開關跟著確定
    press = [0, first]
    for i in range(n):
        press.append(diff[i] ^ press[i] ^ press[i + 1])
    if press[n + 1] == 0:
        press = press[1:n + 1]
        plans.append((sum(press), int("".join(map(str, press)), 2)))
print(min(plans)[1] if plans else "impossible")
"""
FIXED = [
    "9 6\n",
    "1 0\n",
    "2 1\n",
    "21 21\n",
    "0 31\n",
    "0 1180591620717411303423\n",
]
N_BIG = 3


def gen(r, big):
    if big:
        a, b = r.randint(10 ** 99, 10 ** 100 - 1), r.randint(10 ** 98, 10 ** 100 - 1)
    else:
        top = 2 ** r.randint(1, 9) - 1
        a, b = r.randint(0, top), r.randint(0, top)
        if a == b == 0:
            a = 1
    return f"{a} {b}\n"


def brute(s):
    a, b = map(int, s.split())
    n = max(a, b).bit_length()
    if n > 12:
        # 大測資改用高斯消去法求出所有解
        rows = []
        for i in range(n):
            mask = sum(1 << j for j in (i - 1, i, i + 1) if 0 <= j < n)
            rows.append([mask, (a ^ b) >> i & 1])
        pivots = []
        k = 0
        for c in range(n):
            p = next((i for i in range(k, n) if rows[i][0] >> c & 1), None)
            if p is None:
                continue
            rows[k], rows[p] = rows[p], rows[k]
            for i in range(n):
                if i != k and rows[i][0] >> c & 1:
                    rows[i] = [rows[i][0] ^ rows[k][0], rows[i][1] ^ rows[k][1]]
            pivots.append(c)
            k += 1
        if any(v for _, v in rows[k:]):
            return "impossible"
        free = [c for c in range(n) if c not in pivots]
        sols = []
        for pick in range(1 << len(free)):
            x = sum(1 << c for i, c in enumerate(free) if pick >> i & 1)
            for (mask, v), c in zip(rows, pivots):
                if v ^ (bin(mask & x & ~(1 << c)).count("1") & 1):
                    x |= 1 << c
            sols.append((bin(x).count("1"), x))
        return str(min(sols)[1])
    best = None
    for press in range(1 << n):
        x = a
        for i in range(n):
            if press >> i & 1:
                for j in (i - 1, i, i + 1):
                    if 0 <= j < n:
                        x ^= 1 << j
        if x == b and (best is None or (bin(press).count("1"), press) < best):
            best = (bin(press).count("1"), press)
    return str(best[1]) if best else "impossible"
