EN = "Intersecting Dates"
TITLE = "還缺哪些日期"
DIFF = 1
STORY = """已經有 a 段日期的資料，現在又需要 b 段日期的資料。每段都包含頭尾兩天，各段之間可能重疊。
請找出需要但還沒有的所有日期，並整理成最少的區段：重疊或前後相接 (前一段最後一天的隔天就是下一段第一天) 的都要合併成一段。
日期依西曆計算：4、6、9、11 月有 30 天；2 月平年 28 天、閏年 29 天；其餘月份 31 天。年份能被 4 整除但不能被 100 整除，或能被 400 整除時是閏年。"""
INP = """第一行兩個整數 a、b。
接下來 a 行是已經有的區段，再接下來 b 行是需要的區段。每行兩個日期，前者不晚於後者。日期是 8 位數字 YYYYMMDD。"""
OUT = """依時間先後，每行輸出一個缺少的區段，格式為以空白分隔的開始日期與結束日期 (同樣是 YYYYMMDD)；只有一天時，只輸出那一個日期。
沒有缺少任何日期時輸出 none。"""
LIM = "0 ≤ a, b ≤ 100；a + b ≥ 1；日期都合法，介於 17000101 到 21001231。"
SOL = """
from datetime import date

def number(s):
    return date(int(s[:4]), int(s[4:6]), int(s[6:])).toordinal()

def text(d):
    d = date.fromordinal(d)
    return f"{d.year}{d.month:02d}{d.day:02d}"

base = number("17000101")
need = bytearray(number("21001231") - base + 2)
a, b = map(int, input().split())
rows = []
for _ in range(a + b):
    s, t = input().split()
    rows.append((number(s) - base, number(t) - base + 1))
for value, part in ((1, rows[a:]), (0, rows[:a])):
    for s, t in part:
        need[s:t] = bytes([value]) * (t - s)
at = need.find(1)
if at < 0:
    print("none")
while at >= 0:
    end = need.find(0, at)
    print(text(at + base) if end == at + 1 else text(at + base) + " " + text(end - 1 + base))
    at = need.find(1, end)
"""
FIXED = [
    "2 3\n20240110 20240120\n20240215 20240227\n20240105 20240115\n20240201 20240229\n20240301 20240304\n",
    "1 1\n19000101 19001231\n19000228 19000301\n",
    "0 2\n19991231 19991231\n17000101 17000228\n",
    "1 1\n18000228 18000228\n18000227 18000301\n",
    "2 0\n20200101 20200102\n20210101 20210102\n",
]


def _next(d):
    y, m, k = d
    leap = y % 4 == 0 and y % 100 != 0 or y % 400 == 0
    if k < [31, 29 if leap else 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][m - 1]:
        return y, m, k + 1
    return (y, m + 1, 1) if m < 12 else (y + 1, 1, 1)


def _name(d):
    return "%04d%02d%02d" % d


def gen(r, big):
    if big:
        days = [(1700, 1, 1)]
        while days[-1] != (2100, 12, 31):
            days.append(_next(days[-1]))
        a, b, span = 100, 100, 900
    else:
        days = [r.choice([(1899, 12, 20), (1900, 2, 20), (2000, 2, 20), (2023, 4, 25), (2096, 2, 25), (1999, 12, 25)])]
        for _ in range(r.randint(4, 40)):
            days.append(_next(days[-1]))
        a, b, span = r.randint(0, 4), r.randint(1, 4), 9
    out = [f"{a} {b}"]
    for _ in range(a + b):
        i = r.randrange(len(days))
        j = min(len(days) - 1, i + r.choice([0, r.randint(0, span)]))
        out.append(_name(days[i]) + " " + _name(days[j]))
    return "\n".join(out) + "\n"


def brute(s):
    # 逐日列出每段的日期，用集合相減
    v = s.split()
    a, sets = int(v[0]), [set(), set()]
    for i in range(2, len(v), 2):
        d = (int(v[i][:4]), int(v[i][4:6]), int(v[i][6:]))
        while _name(d) <= v[i + 1]:
            sets[i // 2 - 1 >= a].add(d)
            d = _next(d)
    groups = []
    for d in sorted(sets[1] - sets[0]):
        if groups and _next(groups[-1][-1]) == d:
            groups[-1].append(d)
        else:
            groups.append([d])
    return "\n".join(_name(g[0]) + (" " + _name(g[-1]) if len(g) > 1 else "") for g in groups) or "none"
