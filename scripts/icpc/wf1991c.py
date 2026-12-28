EN = "Concurrency Simulator"
TITLE = "多程式輪流執行模擬"
DIFF = 1
STORY = """n 個程式共用一顆 CPU 與 26 個變數 a 到 z (初值都是 0)，程式依輸入順序編號 1 到 n，一開始也依此順序排在就緒佇列。
每次取出就緒佇列最前面的程式執行，並給它 q 單位時間。只要它這一輪已用的時間小於 q，就能再執行下一個敘述；敘述一旦開始就一定會做完，即使超過 q。時間用完但還沒結束的程式排到就緒佇列最後面。

敘述有五種：
- 「x = c」：把變數 x 設為 c。
- 「print x」：輸出變數 x 目前的值。
- 「lock」：如果沒有任何程式持有鎖，就取得鎖。否則這次執行失敗，程式立刻讓出 CPU (剩下的時間作廢)，排到等待佇列最後面，下次輪到它時要重新執行同一個 lock。
- 「unlock」：釋放鎖。如果等待佇列不是空的，把其中最前面的一個程式移到就緒佇列的最前面。目前的程式若還有時間，會繼續執行。
- 「end」：程式結束，換下一個程式。

請模擬到所有程式都結束為止。"""
INP = """第一行七個整數 n t1 t2 t3 t4 t5 q，其中 t1 到 t5 依序是設定變數、print、lock、unlock、end 所需的時間。
接著依序是 n 個程式，每行一個敘述，每個程式的最後一行是 end，而且 end 只會出現在最後一行。
設定變數的敘述在等號兩邊各有一個空白。"""
OUT = "每執行一次 print 就輸出一行「編號: 值」，冒號後面有一個空白。"
LIM = """1 ≤ n ≤ 10；1 ≤ t1 到 t5 ≤ 20；1 ≤ q ≤ 100；0 ≤ c ≤ 99。
每個程式在 end 之前最多 25 個敘述；lock 與 unlock 一定成對出現且不會巢狀。所有程式合計至少有一個 print。"""
SOL = """
from collections import deque

n, t1, t2, t3, t4, t5, q = map(int, input().split())
prog = []
for _ in range(n):
    p = []
    while not p or p[-1] != ["end"]:
        p.append(input().split())
    prog.append(p)
pc = [0] * n
var = {}
ready = deque(range(n))
blocked = deque()
locked = False
while ready:
    i = ready.popleft()
    used = 0
    while used < q:
        s = prog[i][pc[i]]
        if s[0] == "end":
            break
        if s[0] == "lock":
            if locked:
                blocked.append(i)
                break
            locked = True
            used += t3
        elif s[0] == "unlock":
            locked = False
            used += t4
            if blocked:
                ready.appendleft(blocked.popleft())
        elif s[0] == "print":
            print(f"{i + 1}: {var.get(s[1], 0)}")
            used += t2
        else:
            var[s[0]] = int(s[2])
            used += t1
        pc[i] += 1
    else:
        # 時間用完才排回就緒佇列；結束或被擋住時會 break
        ready.append(i)
"""
FIXED = [
    "2 1 1 1 1 1 2\nlock\nx = 7\nprint x\nunlock\nend\nprint x\nlock\nx = 5\nunlock\nprint x\nend\n",
    "1 3 2 1 1 1 1\nprint z\nz = 99\nprint z\nend\n",
    "3 2 3 1 1 1 4\nlock\nk = 1\nprint k\nunlock\nlock\nk = 2\nprint k\nunlock\nend\nlock\nprint k\nk = 3\nunlock\nprint k\nend\nend\n",
]


def gen(r, big):
    n = 10 if big else r.randint(1, 4)
    top = 5 if big else 3
    names = "abcdefghijklmnopqrstuvwxyz"[:6 if big else 2]
    out = [" ".join(map(str, [n] + [r.randint(1, top) for _ in range(5)] + [r.randint(1, 10 if big else 6)]))]

    def simple():
        x = r.choice(names)
        return f"print {x}" if r.random() < 0.5 else f"{x} = {r.randint(0, 99)}"

    for i in range(n):
        size, p = (r.randint(20, 25) if big else r.randint(0, 8)), []
        while len(p) < size:
            if size - len(p) >= 3 and r.random() < 0.4:
                k = r.randint(1, min(4, size - len(p) - 2))
                p += ["lock"] + [simple() for _ in range(k)] + ["unlock"]
            else:
                p.append(simple())
        if i == n - 1 and not p:
            p = ["print a"]
        out += p + ["end"]
    if not any(x.startswith("print") for x in out):
        out.insert(-1, "print a")
    return "\n".join(out) + "\n"


def brute(s):
    # 以時鐘逐單位推進，每個敘述拆成「開始」與「剩餘時間」
    lines = s.strip().split("\n")
    n, *cost, q = map(int, lines[0].split())
    code, cur = [], []
    for x in lines[1:]:
        cur.append(x)
        if x == "end":
            code.append(cur)
            cur = []
    ready, wait, owner, mem, res = [[i, c] for i, c in enumerate(code, 1)], [], None, [0] * 26, []
    run, clock, busy = None, 0, 0
    while run or ready:
        if run is None:
            run, clock, busy = ready[0], 0, 0
            ready = ready[1:]
        if busy:
            busy -= 1
            clock += 1
            continue
        if clock >= q:
            ready = ready + [run]
            run = None
            continue
        who, rest = run
        x = rest[0]
        if x == "end":
            run = None
        elif x == "lock" and owner is not None:
            wait = wait + [run]
            run = None
        else:
            run = [who, rest[1:]]
            if x == "lock":
                owner, busy = who, cost[2]
            elif x == "unlock":
                owner, busy = None, cost[3]
                ready, wait = wait[:1] + ready, wait[1:]
            elif x.startswith("print "):
                res.append(f"{who}: {mem[ord(x[6]) - 97]}")
                busy = cost[1]
            else:
                mem[ord(x[0]) - 97] = int(x.split("=")[1])
                busy = cost[0]
    return "\n".join(res)
