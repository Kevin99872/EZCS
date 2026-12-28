EN = "Message Decoding"
TITLE = "分段編碼的訊息解碼"
DIFF = 1
STORY = """把由 0 和 1 組成的「鍵」依下列順序排成一列：先排長度 1 的，再排長度 2、3……，同長度的依二進位數值由小到大排，但全部都是 1 的字串不算鍵。所以開頭依序是 0、00、01、10、000、001、……、110、0000。
給定一個標頭字串，第 k 個鍵就代表標頭的第 k 個字元 (空白也算字元，不同的鍵可能代表相同字元)。

編碼內容是一串 0 和 1，由若干段組成。每段的前 3 個位元是這一段的鍵長 L (二進位)，後面接著若干個長度都是 L 的鍵，最後以 L 個 1 表示這一段結束。
如果某一段的鍵長是 000，代表整個內容結束。請把所有鍵依序換成字元後輸出。"""
INP = """第一行是標頭字串，可能含有空白，但開頭與結尾不是空白。
第二行一個整數 k，接下來 k 行是編碼內容，每行都是非空的 01 字串。換行只是排版，可能出現在任何位置，請先把這 k 行接起來再解碼。"""
OUT = "輸出一行解碼後的訊息。保證訊息不是空的，而且開頭與結尾不是空白。"
LIM = "標頭長度 1 到 247，由可顯示的 ASCII 字元與空白組成；1 ≤ k ≤ 100；編碼內容總長不超過 10000，格式一定正確，用到的鍵都有對應的字元。"
SOL = """
head = input()
k = int(input())
bits = "".join(input().strip() for _ in range(k))
key = {}
i = 0
for L in range(1, 8):
    for v in range(2 ** L - 1):
        if i < len(head):
            key[format(v, "b").zfill(L)] = head[i]
        i += 1
out = []
p = 0
while True:
    L = int(bits[p:p + 3], 2)
    p += 3
    if L == 0:
        break
    while bits[p:p + L] != "1" * L:
        out.append(key[bits[p:p + L]])
        p += L
    p += L
print("".join(out))
"""
FIXED = [
    "cat dog\n2\n0110100011110101\n01100101010000111000\n",
    "Z\n3\n0\n0100\n1000\n",
]


def gen(r, big):
    chars = [chr(c) for c in range(33, 127)] + [" "] * 8
    n = 247 if big else r.randint(1, 14)
    head = [r.choice(chars) for _ in range(n)]
    for i in (0, -1):
        if head[i] == " ":
            head[i] = "x"
    keys, L = [], 1
    while len(keys) < n:
        keys += [format(v, f"0{L}b") for v in range(2 ** L - 1)]
        L += 1
    keys = keys[:n]
    segs = []
    for _ in range(60 if big else r.randint(1, 3)):
        L = r.randint(1, len(keys[-1]))
        same = [i for i in range(n) if len(keys[i]) == L]
        segs.append([L] + [r.choice(same) for _ in range(r.randint(1, 18 if big else 4))])
    # 訊息的頭尾不能是空白，改用標頭第一個字元
    if head[segs[0][1]] == " ":
        segs.insert(0, [1, 0])
    if head[segs[-1][-1]] == " ":
        segs.append([1, 0])
    bits = "".join(format(s[0], "03b") + "".join(keys[i] for i in s[1:]) + "1" * s[0] for s in segs) + "000"
    k = r.randint(1, min(len(bits), 40 if big else 4))
    cut = [0] + sorted(r.sample(range(1, len(bits)), k - 1)) + [len(bits)]
    return "\n".join(["".join(head), str(k)] + [bits[a:b] for a, b in zip(cut, cut[1:])]) + "\n"


def brute(s):
    # 逐位元的狀態機，鍵的位置用公式直接算
    head, _, *rest = s.split("\n")
    need, val, size, res = 3, 0, 0, ""
    for c in "".join(rest):
        val, need = val * 2 + (c == "1"), need - 1
        if need:
            continue
        if size == 0:
            size = need = val
            if val == 0:
                break
        elif val == 2 ** size - 1:
            size, need = 0, 3
        else:
            res += head[2 ** size - 1 - size + val]
            need = size
        val = 0
    return res
