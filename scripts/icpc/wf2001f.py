EN = "A Major Problem"
TITLE = "大調移調"
DIFF = 2
STORY = """音名由大寫字母 A 到 G 組成，後面可以加上 # (升半音) 或 b (降半音)。一個八度分成 12 個半音，從 C 開始循環排列如下，同一格內的不同寫法是同一個音高：
C=B#、C#=Db、D、D#=Eb、E=Fb、F=E#、F#=Gb、G、G#=Ab、A、A#=Bb、B=Cb，之後回到 C。
從某個音開始，依序往上走 2、2、1、2、2、2、1 個半音，可得到 8 個音，最後一個音就是起始音，這就是以起始音為主音的大調音階。大調音階的寫法必須符合：
1. 前 7 個音的字母依 A、B、C、D、E、F、G、A、... 的循環順序，從主音的字母開始每個字母恰好用一次。
2. 只能使用不加記號、單一個 # 或單一個 b 的寫法，而且同一個音階中不能同時有 # 與 b。
如果某個主音寫不出符合規則的音階，它就不是有效的大調。例如 F 大調是 F G A Bb C D E F；G# 則不是有效的大調。
給定來源大調 X、目標大調 Y 與一串音名，請把每個音換成目標音階中相同位置的音。音名的寫法必須和來源音階中的寫法完全相同才算在音階內，只有音高相同不算。"""
INP = """第一行兩個音名 X Y，以空白分隔。
第二行一個整數 n。
第三行 n 個音名，以空白分隔。"""
OUT = """X 不是有效的大調時，只輸出一行「bad key X」；X 有效但 Y 無效時，只輸出一行「bad key Y」(X、Y 以實際的音名代入)。
兩者都有效時輸出 n 行，依序是每個音轉換後的音名；不在來源音階內的音則輸出 bad note。"""
LIM = "1 ≤ n ≤ 100；所有音名都是一個大寫字母 A 到 G，後面最多加一個 # 或 b。"
SOL = """
base = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
mark = {"": 0, "#": 1, "b": -1}

def scale(key):
    pitch = base[key[0]] + mark[key[1:]]
    at = "ABCDEFG".index(key[0])
    notes = []
    for i, step in enumerate((2, 2, 1, 2, 2, 2, 1)):
        letter = "ABCDEFG"[(at + i) % 7]
        for m, d in mark.items():
            if (base[letter] + d - pitch) % 12 == 0:
                notes.append(letter + m)
        pitch += step
    text = "".join(notes)
    return notes if len(notes) == 7 and not ("#" in text and "b" in text) else None

x, y = input().split()
input()
a, b = scale(x), scale(y)
if a is None:
    print("bad key", x)
elif b is None:
    print("bad key", y)
else:
    change = dict(zip(a, b))
    for note in input().split():
        print(change.get(note, "bad note"))
"""
FIXED = [
    "G Eb\n4\nF# D Gb A\n",
    "D# Fb\n1\nD\n",
    "Bb G#\n2\nBb D\n",
    "Cb C#\n8\nCb Db Eb Fb Gb Ab Bb B\n",
]


def gen(r, big):
    names = [a + b for a in "ABCDEFG" for b in ("", "#", "b")]
    good = "C D E F G A B C# F# Cb Gb Db Ab Eb Bb".split()
    k = 100 if big else r.randint(1, 8)
    keys = [r.choice(good if big or r.random() < 0.85 else names) for _ in range(2)]
    return f"{keys[0]} {keys[1]}\n{k}\n" + " ".join(r.choice(names) for _ in range(k)) + "\n"


def brute(s):
    # 依五度圈逐一加上升降記號，列出全部有效的大調
    table = {}
    for m, order, first in (("#", "FCGDAEB", "CGDAEBFC"), ("b", "BEADGCF", "CFBEADGC")):
        for k in range(8):
            notes = [c + (m if c in order[:k] else "") for c in "ABCDEFG"]
            i = "ABCDEFG".index(first[k])
            table[notes[i]] = notes[i:] + notes[:i]
    lines = s.strip().split("\n")
    x, y = lines[0].split()
    for k in (x, y):
        if k not in table:
            return "bad key " + k
    return "\n".join(table[y][table[x].index(t)] if t in table[x] else "bad note" for t in lines[2].split())
