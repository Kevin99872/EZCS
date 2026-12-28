EN = "Comma Sprinkler"
TITLE = "逗號擴散"
DIFF = 2
STORY = """給一段由小寫英文單字組成的文字，單字之間只會是一個空白、逗號加一個空白，或句號加一個空白；句號代表一句結束。
請反覆套用下面兩條規則，直到無法再增加逗號為止：
・如果某個單字在文字中任何一處的前面有逗號，那麼這個單字每次出現時，前面都要有逗號；但它是句子的第一個單字時不加。
・如果某個單字在文字中任何一處的後面有逗號，那麼這個單字每次出現時，後面都要有逗號；但它是句子的最後一個單字時不加。
已經有逗號的地方不會再加第二個。新加上的逗號同樣會觸發規則。"""
INP = "一行文字，開頭是單字，結尾是單字加上句號，後面沒有空白。"
OUT = "輸出加完逗號後的整行文字，格式和輸入相同。"
LIM = "文字長度為 2 到 12000 個字元。"
SOL = """
words = input().strip().split(" ")
name = [w.strip(",.") for w in words]
after, before = {}, {}         # 同一句中，單字後面接過哪些單字、前面接過哪些單字
for i in range(len(words) - 1):
    if words[i][-1] != ".":
        after.setdefault(name[i], set()).add(name[i + 1])
        before.setdefault(name[i + 1], set()).add(name[i])
comma_after, comma_before = set(), set()
todo = [(name[i], 1) for i in range(len(words)) if words[i][-1] == ","]
while todo:
    w, side = todo.pop()
    if side:
        if w not in comma_after:
            comma_after.add(w)
            todo += [(x, 0) for x in after.get(w, ())]
    elif w not in comma_before:
        comma_before.add(w)
        todo += [(x, 1) for x in before.get(w, ())]
print(" ".join(n + ("." if w[-1] == "." else "," if n in comma_after else "") for w, n in zip(words, name)))
"""
FIXED = [
    "red fox, blue fox. blue sky red cat. sky red dog.\n",
    "a.\n",
    "go, go go. go stop go.\n",
    "no commas here. none here no.\n",
]


def gen(r, big):
    pool = ["".join(r.choice("abcdefghijklmnopqrstuvwxyz") for _ in range(r.randint(1, 7 if big else 2)))
            for _ in range(r.choice([600, 1500]) if big else r.randint(2, 9))]
    size = r.randint(11000, 11990) if big else r.randint(1, 12)
    p = 0.004 if big else r.choice([0.08, 0.2])
    out, total = [], 0
    while total < size if big else len(out) < size:
        x = r.random()
        w = r.choice(pool) + ("," if x < p else "." if x < p + (0.4 if big else 0.25) else "")
        if big and total + len(w) + 1 > 11999:
            break
        out.append(w)
        total += len(w) + 1
    out[-1] = out[-1].strip(",.") + "."
    return " ".join(out) + "\n"


N_BIG = 2


def brute(s):
    # 照規則一輪一輪掃描，直到文字不再改變
    import re
    text = s.strip()
    while True:
        old = text
        for w in set(re.findall("[a-z]+", text)):
            if re.search(rf", {w}\b", text):
                text = re.sub(rf"([a-z]) {w}\b", rf"\1, {w}", text)
            if re.search(rf"\b{w},", text):
                text = re.sub(rf"\b{w} ", f"{w}, ", text)
        if text == old:
            return text
