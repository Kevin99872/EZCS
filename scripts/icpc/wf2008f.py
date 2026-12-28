EN = "Glenbow Museum"
TITLE = "一名警衛看得完的平面圖"
DIFF = 2
STORY = """考慮每個內角都是 90 度或 270 度的多邊形 (邊不相交、相鄰兩邊互相垂直)。
任選一個頂點出發，逆時針走一圈，90 度角記為 R，270 度角記為 O，得到的字串稱為角度字串。長方形的角度字串是 RRRR。
如果多邊形內部存在一個位置，從那裡可以直接看到多邊形裡的每一個點 (視線不能穿出多邊形)，就稱它是「好的」多邊形。
如果一個角度字串能對應到至少一個好的多邊形，就稱它是好的字串。邊長可以自由決定。
請問長度為 L 的好字串有幾個？從不同頂點出發得到的不同字串要分開計算，內容相同的字串只算一次。"""
INP = "一行一個整數 L。"
OUT = "輸出一個整數，代表長度為 L 的好字串個數，可能是 0。"
LIM = "1 ≤ L ≤ 1000。"
SOL = """
from math import comb
L = int(input())
# 繞一圈要轉 360 度，所以 R 比 O 多 4 個；兩個 O 相鄰 (頭尾也算相鄰) 就一定有看不到的地方
if L < 4 or L % 2:
    print(0)
else:
    k = (L - 4) // 2               # O 的個數
    r = L - k                      # R 的個數
    # r 個 R 的前後共有 r+1 個空位，每個空位最多放一個 O，再扣掉最前與最後都放的情形
    total = comb(r + 1, k)
    if k >= 2:
        total -= comb(r - 1, k - 2)
    print(total)
"""
FIXED = ["8\n", "1\n", "7\n", "2\n", "10\n"]


def gen(r, big):
    if big:
        return f"{r.randint(470, 500) * 2}\n"
    return f"{r.choice([1, 2, 3, 5, 7, 8, 9, 10, 11, 12])}\n"


N_BIG = 2
_memo = {}


def brute(s):
    from itertools import product
    L = int(s)
    if L in _memo:
        return _memo[L]
    k = max(1, L // 2 - 1)                    # 每一側最多用到這麼多種座標
    grid = range(-k, k + 1)

    def good(turns):
        """警衛站在原點，直接找出頂點座標：往東、北、西、南走的邊必須分別在原點的南、東、北、西側"""
        for y0 in range(-k, 0):
            for x0 in grid:
                now, d = {(x0, y0)}, 0
                for t in turns:
                    nxt = set()
                    for x, y in now:
                        if d == 0 and y < 0:
                            nxt |= {(a, y) for a in range(x + 1, k + 1)}
                        elif d == 1 and x > 0:
                            nxt |= {(x, b) for b in range(y + 1, k + 1)}
                        elif d == 2 and y > 0:
                            nxt |= {(a, y) for a in range(-k, x)}
                        elif d == 3 and x < 0:
                            nxt |= {(x, b) for b in range(-k, y)}
                    now, d = nxt, (d + (1 if t == "R" else 3)) % 4
                    if not now:
                        break
                if (x0, y0) in now:
                    return True
        return False

    _memo[L] = str(sum(good(t) for t in product("RO", repeat=L) if t.count("R") - t.count("O") == 4))
    return _memo[L]
