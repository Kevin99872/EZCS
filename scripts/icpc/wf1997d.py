EN = "RAID!"
TITLE = "磁碟陣列的資料還原"
DIFF = 2
STORY = """d 顆磁碟編號 1 到 d，每顆有 b 個區塊，每個區塊有 s 個位元。各磁碟的第 r 個區塊合稱第 r 列 (r 從 1 開始)。

每一列有一個同位區塊，其餘 d-1 個是資料區塊。第 1 列的同位區塊在磁碟 1，第 2 列在磁碟 2，依此類推，第 d 列在磁碟 d，第 d+1 列又回到磁碟 1。
檢查方式：同一列中，取出各磁碟區塊裡相同位置的位元 (共 d 個，包含同位區塊)，其中 1 的個數必須是偶數 (E) 或奇數 (O)，由輸入指定。

有些位元無法讀取，以 x 表示。下列任一情況發生時，整組磁碟就是無效的：
- 某一列的某個位置有兩個以上的 x。
- 某一列的某個位置沒有 x，但 1 的個數不符合規定。
只有一個 x 時，可以由其他位元推算出來。

如果有效，請還原全部資料：由第 1 列到第 b 列，每列依磁碟編號由小到大，把資料區塊的內容依序接起來 (不含同位區塊)。"""
INP = """第一行三個整數 d、s、b。
第二行一個字母 E 或 O。
接下來 d 行，第 i 行是磁碟 i 的內容，長度 s×b，由字元 0、1、x 組成，依序是第 1 個到第 b 個區塊。"""
OUT = """無效時只輸出一行 invalid。
有效時第一行輸出 valid；第二行以大寫十六進位輸出還原的資料，每 4 個位元一位數，位元數不是 4 的倍數時，在最後面補 0。"""
LIM = "2 ≤ d ≤ 6；1 ≤ s ≤ 64；1 ≤ b ≤ 50。"
SOL = """
d, s, b = map(int, input().split())
odd = input().strip() == "O"
disk = [list(input().strip()) for _ in range(d)]
ok = True
for p in range(s * b):
    column = [row[p] for row in disk]
    lost = column.count("x")
    parity = (column.count("1") + odd) % 2
    if lost > 1 or lost == 0 and parity:
        ok = False
        break
    if lost:
        disk[column.index("x")][p] = str(parity)
if ok:
    bits = ""
    for r in range(b):
        for i in range(d):
            if i != r % d:
                bits += "".join(disk[i][r * s:r * s + s])
    bits += "0" * (-len(bits) % 4)
    print("valid")
    print("".join("%X" % int(bits[i:i + 4], 2) for i in range(0, len(bits), 4)))
else:
    print("invalid")
"""
FIXED = [
    "3 2 3\nE\n1101x0\n01x011\n101101\n",
    "3 2 2\nO\n1x01\n0x11\n0001\n",
    "2 3 2\nO\n010011\n101x00\n",
    "6 1 1\nE\nx\n1\n0\n1\n1\n1\n",
]
N_BIG = 3


def gen(r, big):
    d, s, b = (6, 64, 50) if big else (r.randint(2, 4), r.randint(1, 3), r.randint(1, 4))
    kind = r.choice("EO")
    disk = [["0"] * (s * b) for _ in range(d)]
    for p in range(s * b):
        v = [r.randint(0, 1) for _ in range(d - 1)]
        v.append((sum(v) + (kind == "O")) % 2)
        r.shuffle(v)
        lost = r.randrange(d) if r.random() < 0.4 else -1
        for i in range(d):
            disk[i][p] = "x" if i == lost else str(v[i])
    # 少數測資再弄壞一個位元，可能變成無效
    if r.random() < (0.3 if big else 0.4):
        i, p = r.randrange(d), r.randrange(s * b)
        disk[i][p] = r.choice("01x")
    return "\n".join([f"{d} {s} {b}", kind] + ["".join(row) for row in disk]) + "\n"


def brute(s):
    # 每個位置枚舉 x 的所有填法，必須恰好有一種符合規定
    from itertools import product
    head, kind, *disk = s.split("\n")
    d, size, b = map(int, head.split())
    blocks = []
    for r in range(b):
        row = [disk[i][r * size:(r + 1) * size] for i in range(d)]
        fixed = [""] * d
        for column in zip(*row):
            fits = [v for v in product("01", repeat=d)
                    if all(c in ("x", y) for c, y in zip(column, v)) and v.count("1") % 2 == "EO".index(kind)]
            if len(fits) != 1:
                return "invalid"
            fixed = [a + y for a, y in zip(fixed, fits[0])]
        blocks += fixed[:r % d] + fixed[r % d + 1:]
    text = "".join(blocks)
    while len(text) % 4:
        text += "0"
    return "valid\n" + format(int("1" + text, 2), "X")[1:]
