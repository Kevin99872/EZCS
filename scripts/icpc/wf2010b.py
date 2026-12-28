EN = "Barcodes"
TITLE = "條碼解碼與檢查碼"
DIFF = 2
STORY = """有一種條碼，每個字元由 5 條寬度不一的線組成，顏色依序是黑白黑白黑。用 0 表示窄線、1 表示寬線，編碼如下：
0=00001、1=10001、2=01001、3=11000、4=00101、5=10100、6=01100、7=00011、8=10010、9=10000、減號 -=00100、起訖符號=00110。
整個條碼依序是：起訖符號、訊息 (至少一個字元，由數字與減號組成)、檢查字元 C、檢查字元 K、起訖符號。相鄰兩個字元之間另外有一條窄的白線隔開。

【檢查字元】數字的權值是它本身，減號的權值是 10。
- 訊息最右邊的字元乘以 1，往左依序乘以 2、3、…、10，接著再從 1 開始循環。全部加總除以 11 的餘數，就是 C 的權值。
- 計算 K 時把 C 接在訊息後面，同樣從最右邊的 C 開始往左乘以 1、2、…、9，接著再從 1 開始循環。加總除以 11 的餘數就是 K 的權值。

【寬度誤差】存在一個正實數 x，讓每條窄線的寬度都在 0.95x 到 1.05x 之間、每條寬線的寬度都在 1.9x 到 2.1x 之間 (都包含端點)，寬度才算合格。
掃描方向不固定，讀到的資料可能是整個左右顛倒的，兩種方向都要考慮。請把掃描結果還原成訊息。"""
INP = "第一行一個整數 m，代表線的條數。\n第二行 m 個整數，依掃描順序列出每條線的寬度，第一條是黑線，之後黑白交替。"
OUT = """輸出一行：
- 寬度不合格、線數不對、出現不存在的編碼、起訖符號不對、訊息是空的，或有其他不符合條碼結構的情形，輸出 bad code。
- 結構正確但 C 不對，輸出 bad C。
- C 正確但 K 不對，輸出 bad K。這裡的 K 是用讀到的 C 計算的。
- 全部正確時輸出訊息，不含檢查字元。"""
LIM = "1 ≤ m ≤ 150；寬度是 1 到 200 的整數。"
SOL = """
CODES = "00001 10001 01001 11000 00101 10100 01100 00011 10010 10000 00100 00110".split()
NAMES = "0123456789-*"
m = int(input())
d = list(map(int, input().split()))


def weight(values, cycle):
    return sum((i % cycle + 1) * v for i, v in enumerate(reversed(values))) % 11


def decode():
    # 寬線至少是窄線的 1.9/1.05 倍，窄線之間最多差 1.05/0.95 倍，所以可用最小值的 1.5 倍分界
    low = min(d)
    narrow = [v for v in d if 2 * v < 3 * low]
    wide = [v for v in d if 2 * v >= 3 * low]
    # x 的下限乘以 21、上限乘以 19，再交叉相乘比較
    least = 20 * max(narrow)
    most = 20 * min(narrow)
    if wide:
        least = max(least, 10 * max(wide))
        most = min(most, 10 * min(wide))
    if least * 19 > most * 21:
        return "bad code"
    bits = "".join("0" if 2 * v < 3 * low else "1" for v in d)
    if m % 6 != 5 or m < 29:
        return "bad code"
    if bits[:5] != "00110":
        bits = bits[::-1]
    if "1" in bits[5::6]:
        return "bad code"
    text = ""
    for i in range(0, m, 6):
        if bits[i:i + 5] not in CODES:
            return "bad code"
        text += NAMES[CODES.index(bits[i:i + 5])]
    if text[0] != "*" or text[-1] != "*" or "*" in text[1:-1]:
        return "bad code"
    w = [NAMES.index(c) for c in text[1:-1]]
    if weight(w[:-2], 10) != w[-2]:
        return "bad C"
    if weight(w[:-1], 9) != w[-1]:
        return "bad K"
    return text[1:-3]


print(decode())
"""
_CODE = dict(zip("0123456789-*", "00001 10001 01001 11000 00101 10100 01100 00011 10010 10000 00100 00110".split()))


def _checks(msg, dc=0, dk=0):
    """幫訊息加上檢查字元；dc、dk 不是 0 時故意弄錯"""
    s, sym = msg, "0123456789-"
    for cycle, wrong in ((10, dc), (9, dk)):
        total = 0
        for i in range(len(s)):
            total += ((len(s) - 1 - i) % cycle + 1) * sym.index(s[i])
        s += sym[(total + wrong) % 11]
    return s


def _bars(full, r=None, base=20, spread=0.0, flip=False):
    bits = "0".join(_CODE[c] for c in full)
    out = []
    for b in bits:
        w = base * (2 if b == "1" else 1)
        k = int(w * spread)
        out.append(w + (r.randint(-k, k) if r else 0))
    if flip:
        out.reverse()
    return f"{len(out)}\n{' '.join(map(str, out))}\n"


FIXED = [
    _bars("*" + _checks("7") + "*", base=4),
    _bars("*" + _checks("-08", dk=3) + "*", base=9, flip=True),
    _bars("*" + _checks("55", dc=1) + "*", base=1),
    _bars("*" + _checks("")+ "*", base=5),
    "1\n8\n",
]
N_BIG = 3


def gen(r, big):
    n = r.randint(18, 20) if big else r.randint(1, 4)
    msg = "".join(r.choice("0123456789-") for _ in range(n))
    kind = 0 if big else r.random()
    full = "*" + _checks(msg, r.randint(1, 10) if 0.5 < kind < 0.6 else 0, r.randint(1, 10) if 0.55 < kind < 0.7 else 0) + "*"
    if 0.7 < kind < 0.75:                      # 起訖符號不對
        full = r.choice([full[1:], full[:-1], "5" + full[1:], full[:2] + "*" + full[2:]])
    s = _bars(full, r, r.choice([20, 40, 60, 80, 95]), r.choice([0, 0.04, 0.05]), r.random() < 0.5)
    if kind > 0.8:                             # 改壞一條線
        d = s.split()[1:]
        i = r.randrange(len(d))
        d[i] = str(r.choice([1, 200, max(1, int(d[i]) * 2 % 200), int(d[i]) + 4, max(1, int(d[i]) - 4)]))
        if r.random() < 0.2:
            d.pop()
        s = f"{len(d)}\n{' '.join(d)}\n"
    return s


def brute(s):
    from fractions import Fraction as F
    d = list(map(int, s.split()))[1:]
    # x 的可行範圍是閉區間的交集，所以只要試每條線的區間端點
    tries = {F(v * 100, k) for v in set(d) for k in (95, 105, 190, 210)}
    for x in tries:
        kinds = ["0" if F(95, 100) * x <= v <= F(105, 100) * x else "1" if F(19, 10) * x <= v <= F(21, 10) * x else "?" for v in d]
        if "?" in kinds:
            continue
        for bits in ("".join(kinds), "".join(reversed(kinds))):
            out, i, good = "", 0, True
            while good:                        # 一次讀 5 條線與一條分隔線
                hit = [c for c, code in _CODE.items() if bits[i:i + 5] == code]
                good = bool(hit)
                out += hit[0] if hit else ""
                i += 5
                if i >= len(bits):
                    break
                good = good and bits[i] == "0" and i + 1 < len(bits)
                i += 1
            if not good or len(out) < 5 or out[0] != "*" or out[-1] != "*" or out.count("*") != 2:
                continue
            msg, c, k = out[1:-3], out[-3], out[-2]
            if _checks(msg)[-2] != c:
                return "bad C"
            return msg if _checks(msg)[-1] == k else "bad K"
    return "bad code"
