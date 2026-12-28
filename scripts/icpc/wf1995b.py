EN = "Tempus et mobilius"
TITLE = "滾珠時鐘的循環週期"
DIFF = 2
STORY = """一個時鐘用 n 顆編號不同的球計時。所有球一開始依序排在佇列中，另外有三條空的軌道：分鐘軌最多放 4 顆，五分鐘軌最多放 11 顆，小時軌最多放 11 顆。

每過一分鐘，取出佇列最前面的球，依下列規則移動：
1. 球先到分鐘軌。如果軌道還沒滿，就放在上面，這一分鐘結束。
2. 如果分鐘軌已滿，軌道上的球全部倒回佇列尾端，順序與放上去時相反 (最後放上的最先回到佇列)，軌道變空；這顆球則繼續前往五分鐘軌。
3. 五分鐘軌的規則相同：沒滿就放上去；已滿就以相反順序把軌道上的球倒回佇列，這顆球繼續前往小時軌。
4. 小時軌也相同：沒滿就放上去；已滿就以相反順序把軌道上的球倒回佇列，最後這顆球自己也回到佇列尾端。

每過 12 小時，所有球都會回到佇列，但順序可能不同。請問最少要經過幾個整天 (一天 24 小時，至少 1 天)，佇列的順序才會和一開始完全相同？"""
INP = "一行一個整數 n。"
OUT = "輸出一個整數，最少的天數。"
LIM = "27 ≤ n ≤ 127。"
SOL = """
from collections import deque
from math import gcd

n = int(input())
queue = deque(range(n))
tracks = [[], [], []]
size = [4, 11, 11]
for _ in range(24 * 60):
    ball = queue.popleft()
    for t, limit in zip(tracks, size):
        if len(t) < limit:
            t.append(ball)
            break
        queue.extend(reversed(t))
        t.clear()
    else:
        queue.append(ball)
# 一天是一個固定的排列，答案是各循環長度的最小公倍數
p = list(queue)
seen = [False] * n
ans = 1
for i in range(n):
    length = 0
    while not seen[i]:
        seen[i] = True
        i = p[i]
        length += 1
    if length:
        ans = ans * length // gcd(ans, length)
print(ans)
"""
FIXED = ["35\n", "123\n", "127\n", "46\n"]
N_BIG = 3


def gen(r, big):
    # 小測資只用週期短的球數，讓暴力解能逐分鐘模擬到恢復為止
    if big:
        return f"{r.randint(72, 126)}\n"
    return f"{r.choice([27, 28, 30, 32, 35, 39, 40, 48, 53, 54, 65, 67, 71, 86])}\n"


_memo = {}


def brute(s):
    n = int(s)
    if _memo.get(n) is None:
        _memo[n] = _simulate(n)
    return str(_memo[n])


def _simulate(n):
    # 不用排列的性質，逐分鐘模擬直到順序恢復；天數太多時改成逐日套用
    start = list(range(n))
    q, a, b, c, days = start[:], [], [], [], 0
    first = None
    while True:
        for _ in range(1440):
            x = q.pop(0)
            if len(a) < 4:
                a.append(x)
                continue
            q += a[::-1]
            a = []
            if len(b) < 11:
                b.append(x)
                continue
            q += b[::-1]
            b = []
            if len(c) < 11:
                c.append(x)
                continue
            q += c[::-1] + [x]
            c = []
        days += 1
        if q == start:
            return days
        if days == 1:
            first = q[:]
        if days == 90:
            while q != start:
                q = [q[i] for i in first]
                days += 1
            return days
