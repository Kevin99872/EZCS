EN = "10-20-30"
TITLE = "湊 10、20、30 的紙牌遊戲"
DIFF = 2
STORY = """牌組有 52 張牌，每張牌有一個點數 1 到 10。桌上有 7 個牌堆，由左到右排列，一開始都是空的。
每次從牌組最上面拿一張牌，放到目前牌堆的尾端，再輪到右邊的下一個牌堆；最右邊之後回到最左邊。牌堆內的牌依放上去的先後排成一列，最早放的是開頭。

每放一張牌後，立刻檢查這個牌堆。只要牌堆至少有 3 張牌，就依下列順序找出第一個點數總和是 10、20 或 30 的組合：
1. 開頭兩張和最後一張
2. 開頭一張和最後兩張
3. 最後三張
找到後把這 3 張拿走，依它們在牌堆中的先後順序，一張一張放到牌組最下面 (最早的先放，所以最後一張會在最底)。接著對剩下的牌堆從第 1 種重新檢查，直到三種都不成立或不足 3 張為止。
如果牌堆的牌全被拿走，這個牌堆就消失，之後都會跳過它。

每次放牌並處理完之後，依序判斷遊戲是否結束：
- 所有牌堆都消失：獲勝。
- 牌組沒有牌了：失敗。
- 目前的狀態 (牌組的順序、每個牌堆的內容、下一張牌要放的牌堆) 之前出現過：平手。
牌只看點數，點數相同的牌視為一樣。請輸出遊戲結果，以及到結束為止總共放了幾張牌 (最前面的 7 張也算)。"""
INP = "共 4 行，每行 13 個整數，合起來是牌組由上到下的點數。"
OUT = "輸出一行：結果與放牌次數，以一個空白分隔。獲勝是 Win，失敗是 Loss，平手是 Draw。"
LIM = "點數 1 到 9 各 4 張，點數 10 共 16 張。"
SOL = """
from collections import deque

deck = deque()
for _ in range(4):
    deck.extend(map(int, input().split()))
piles = [[] for _ in range(7)]
turn = deque(range(7))      # 還存在的牌堆，最前面的是下一個要放的
seen = set()
count = 0
while True:
    i = turn.popleft()
    p = piles[i]
    p.append(deck.popleft())
    count += 1
    while len(p) >= 3:
        n = len(p)
        for pick in ((0, 1, n - 1), (0, n - 2, n - 1), (n - 3, n - 2, n - 1)):
            if sum(p[k] for k in pick) in (10, 20, 30):
                deck.extend(p[k] for k in pick)
                for k in reversed(pick):
                    del p[k]
                break
        else:
            break
    if p:
        turn.append(i)
    if not turn:
        result = "Win"
        break
    if not deck:
        result = "Loss"
        break
    state = (tuple(deck), turn[0], tuple(map(tuple, piles)))
    if state in seen:
        result = "Draw"
        break
    seen.add(state)
print(result, count)
"""


def _deal(r):
    d = [v for v in range(1, 10) for _ in range(4)] + [10] * 16
    r.shuffle(d)
    return "\n".join(" ".join(map(str, d[i:i + 13])) for i in range(0, 52, 13)) + "\n"


def _fixed():
    # 以固定種子發牌，三種結果各取一筆
    import random
    r, got = random.Random(1996), {}
    while len(got) < 3:
        s = _deal(r)
        got.setdefault(brute(s).split()[0], s)
    return [got["Win"], got["Loss"], got["Draw"]]


N_BIG = 3


def gen(r, big):
    return _deal(r)


def _step(state):
    # 狀態轉移寫成純函式：牌組與牌堆都是字串，10 以 A 表示
    deck, piles, i = state
    p, deck = piles[i] + deck[0], deck[1:]
    again = True
    while again and len(p) >= 3:
        again = False
        for head in (2, 1, 0):
            tail = 3 - head
            three = p[:head] + p[len(p) - tail:]
            if sum(int(c, 16) for c in three) % 10 == 0:
                p, deck, again = p[head:len(p) - tail], deck + three, True
                break
    piles = piles[:i] + (p,) + piles[i + 1:]
    j = (i + 1) % 7
    while j != i and not piles[j] and any(piles):
        j = (j + 1) % 7
    return deck, piles, j


def brute(s):
    # 平手時用 Brent 演算法求出尾長與週期，第一次重複發生在兩者之和
    state = ("".join("%X" % int(x) for x in s.split()), ("",) * 7, 0)
    for k in range(7):
        state = (state[0][1:], tuple(state[0][0] if j == k else c for j, c in enumerate(state[1])), (k + 1) % 7)
    start, slow, power, length, steps = state, state, 1, 0, 7
    while True:
        state = _step(state)
        steps, length = steps + 1, length + 1
        if not any(state[1]):
            return f"Win {steps}"
        if not state[0]:
            return f"Loss {steps}"
        if state == slow:
            break
        if length == power:
            slow, power, length = state, power * 2, 0
    a = b = start
    for _ in range(length):
        b = _step(b)
    tail = 0
    while a != b:
        a, b, tail = _step(a), _step(b), tail + 1
    return f"Draw {7 + tail + length}"


FIXED = _fixed()
