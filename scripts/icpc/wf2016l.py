EN = "Swap Space"
TITLE = "重灌硬碟的備用空間"
DIFF = 2
STORY = """有 n 顆裝滿資料的硬碟，要逐一重新格式化成新的檔案系統，順序可以自己決定。第 i 顆目前的容量是 a (資料量也是 a)，格式化之後容量變成 b。
格式化一顆硬碟之前，必須先把它上面的資料全部移到其他地方；資料可以任意切分，放到已經格式化好的硬碟或另外買的一顆備用硬碟上，只要空間夠就行。格式化完成的硬碟可以馬上拿來放資料。
所有資料在整個過程中都不能遺失，最後允許有資料留在備用硬碟上，也不必回到原本的硬碟。
請問備用硬碟的容量最少要多少，才能把全部硬碟都格式化完？"""
INP = """第一行一個整數 n。
接下來 n 行，每行兩個整數 a、b。"""
OUT = "輸出備用硬碟的最小容量。"
LIM = "1 ≤ n ≤ 900；1 ≤ a, b ≤ 10^9。"
SOL = """
n = int(input())
grow, shrink = [], []
for _ in range(n):
    a, b = map(int, input().split())
    (grow if b >= a else shrink).append((a, b))
grow.sort()                                   # 會變大的：先做需要空間少的
shrink.sort(key=lambda t: -t[1])              # 會變小的：先做格式化後容量大的
free = need = 0
for a, b in grow + shrink:
    need = max(need, a - free)
    free += b - a
print(need)
"""
FIXED = [
    "4\n8 3\n4 9\n7 7\n2 3\n",
    "1\n5 100\n",
    "3\n10 1\n10 6\n10 9\n",
    "3\n1 2\n3 6\n7 20\n",
]


def gen(r, big):
    n = r.randint(850, 900) if big else r.randint(1, 6)
    top = 10 ** 9 if big else r.choice([4, 10, 40])
    rows = []
    for _ in range(n):
        a = r.randint(1, top)
        b = r.randint(max(1, a - top // 10), min(top, a + top // 10)) if big else r.randint(1, top)
        rows.append(f"{a} {b}\n")
    return f"{n}\n" + "".join(rows)


N_BIG = 2


def brute(s):
    # 試所有順序；對每個順序由小到大找出可行的備用容量
    from itertools import permutations
    v = list(map(int, s.split()))[1:]
    best = sum(v[::2])
    for order in set(permutations(zip(v[::2], v[1::2]))):
        x = 0
        while x < best:
            room = x
            for a, b in order:
                if room < a:
                    break
                room += b - a
            else:
                best = x
                break
            x += 1
    return str(best)
