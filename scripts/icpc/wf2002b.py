EN = "Undecodable Codes"
TITLE = "最短的歧義編碼"
DIFF = 3
STORY = """有 m 個互不相同的二進位碼字，每個碼字代表一種符號。把一串符號的碼字依序接在一起，就得到這串符號的編碼。
如果同一個編碼可以由兩串不同的符號得到 (也就是有兩種以上切成碼字的方法)，就稱它有歧義。
輸入保證至少存在一個有歧義的編碼。請找出長度最短的歧義編碼；長度相同時，選字典序最小的 (0 小於 1)。"""
INP = """第一行一個整數 m。
接下來 m 行，每行一個由 0 與 1 組成的碼字。"""
OUT = """第一行輸出該編碼的長度 (位元數)。
第二行輸出該編碼，不換行也不加空白。"""
LIM = "2 ≤ m ≤ 20；每個碼字長度 1 到 20。"
SOL = """
import heapq

words = [input().strip() for _ in range(int(input()))]
# 兩種切法同時往前接，狀態是領先的一方多出來的尾巴
heap = [(len(b), b, b[len(a):]) for a in words for b in words if a != b and b.startswith(a)]
heapq.heapify(heap)
done = set()
while heap:
    size, text, tail = heapq.heappop(heap)
    if not tail:
        print(size)
        print(text)
        break
    if tail in done:
        continue
    done.add(tail)
    for w in words:
        if tail.startswith(w):
            heapq.heappush(heap, (size, text, tail[len(w):]))
        elif w.startswith(tail):
            more = w[len(tail):]
            heapq.heappush(heap, (size + len(more), text + more, more))
"""
FIXED = [
    "4\n10\n110\n011\n1\n",
    "3\n1\n1011\n01\n",
    "2\n" + "0" * 20 + "\n" + "0" * 19 + "\n",
    "5\n10111\n111101\n0000\n01010\n111\n",
]
N_BIG = 3


def _parse(words, limit):
    # 由短到長列出所有可編碼的字串與切法數量，找第一個切法不只一種的
    ways = [{"": 1}]
    for size in range(1, limit + 1):
        now = {}
        for w in words:
            if len(w) <= size:
                for t, c in ways[size - len(w)].items():
                    now[t + w] = now.get(t + w, 0) + c
        ways.append(now)
        many = [t for t, c in now.items() if c > 1]
        if many:
            return min(many)
    return None


def _ambiguous(words):
    todo = [b[len(a):] for a in words for b in words if a != b and b.startswith(a)]
    seen = set(todo)
    while todo:
        t = todo.pop()
        for w in words:
            if w == t:
                return True
            for x in ([t[len(w):]] if t.startswith(w) else []) + ([w[len(t):]] if w.startswith(t) else []):
                if x not in seen:
                    seen.add(x)
                    todo.append(x)
    return False


def gen(r, big):
    while True:
        if big:
            m, low, high = 20, r.choice([3, 5, 7]), 20
        else:
            m, low, high = r.randint(2, 5), 1, r.choice([3, 4, 5])
        ws = {"".join(r.choice("01") for _ in range(r.randint(low, high))) for _ in range(m)}
        if big:
            # 加入彼此重疊的碼字，讓歧義編碼變長
            base = "".join(r.choice("01") for _ in range(200))
            ws = set(list(ws)[:6])
            i = j = 0
            while len(ws) < 20:
                if i <= j:
                    k = r.randint(min(high, max(low, j - i + 1)), high)
                    ws.add(base[i:i + k])
                    i += k
                else:
                    k = r.randint(min(high, max(low, i - j + 1)), high)
                    ws.add(base[j:j + k])
                    j += k
        ws = sorted(ws)
        r.shuffle(ws)
        if len(ws) >= 2 and (_ambiguous(ws) if big else _parse(ws, 11)):
            return "\n".join([str(len(ws))] + ws) + "\n"


def brute(s):
    text = _parse(s.split()[1:], 380)
    return f"{len(text)}\n{text}"
