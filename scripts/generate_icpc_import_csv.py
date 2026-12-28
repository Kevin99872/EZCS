#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""ICPC 世界總決賽題庫產生器。

執行: PYTHONUTF8=1 python scripts/generate_icpc_import_csv.py          # 驗證全部題目並輸出 CSV / TXT / README
      PYTHONUTF8=1 python scripts/generate_icpc_import_csv.py --check wf1991f wf2019e   # 只驗證指定題目，不輸出

每題一個檔案 scripts/icpc/wf<年份><題號>.py，內容為自行撰寫的中文題意、參考解、測資與暴力解。
不收錄官方題目敘述與官方測資；題目的構想屬於 ICPC 與原作者。

題目檔案需定義:
  EN     官方英文題名                 TITLE  中文題名             DIFF  難度 1-3
  STORY  題意   INP 輸入格式   OUT 輸出格式   LIM 限制
  SOL    Python 參考解 (讀標準輸入)
  FIXED  手寫測資 (第一筆會放進題目敘述當範例)
  gen(r, big)  以 random.Random 產生合法輸入；big=True 產生接近限制的大測資
  brute(s)     與 SOL 不同作法的獨立解，回傳輸出字串 (用小測資交叉比對)
  N_BIG  (可省略) 大測資筆數，預設 1
"""
import csv
import importlib.util
import os
import random
import subprocess
import sys
import tempfile
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "scripts" / "icpc"
OUT = ROOT / "ICPC-problem-list"
CSV_FILE = OUT / "ICPC-problems.csv"
HEADER = ["ProblemCode", "ExamType", "Title", "Description", "Difficulty", "Status",
          "SolutionLanguage", "SolutionCode", "OrderIndex", "IsExample", "TestInput", "ExpectedOutput"]
ARCHIVE = "https://icpcarchive.github.io/ICPC-World-Finals/{y}-ICPC-World-Finals/problems/{p}.html"
LEVELS = {1: "簡單", 2: "中等", 3: "困難"}
RUN_LIMIT = 2.0          # 秒；程式內的判題上限是 5 秒，留餘裕給較慢的電腦
MAX_INPUT = 20000        # 單筆測資字元數上限
CROSS_CHECKS = 300       # 每題以小測資和暴力解比對的次數

# 在同一個程序內連續執行參考解，避免每筆小測資都啟動一次 Python
BATCH = r"""
import sys, io, json, contextlib
code, inputs = json.load(sys.stdin)
prog = compile(code, "<sol>", "exec"); out = []
for s in inputs:
    sys.stdin = io.TextIOWrapper(io.BytesIO(s.encode())); buf = io.StringIO()
    with contextlib.redirect_stdout(buf):
        try: exec(prog, {"__name__": "__main__"})
        except SystemExit: pass
    out.append(buf.getvalue())
sys.__stdout__.write(json.dumps(out))
"""


def norm(s):
    lines = [line.rstrip() for line in s.replace("\r\n", "\n").split("\n")]
    while lines and not lines[-1]:
        lines.pop()
    return "\n".join(lines)


def load(path):
    spec = importlib.util.spec_from_file_location(path.stem, path)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    m.key, m.year, m.letter = path.stem, int(path.stem[2:6]), path.stem[6:].upper()
    m.code = f"WF{m.year}{m.letter}"
    return m


def run(code, inp):
    """以獨立程序執行，等同實際判題的方式；回傳 (輸出, 秒數)"""
    with tempfile.TemporaryDirectory() as d:
        f = Path(d) / "main.py"
        f.write_text(code, encoding="utf-8")
        t = time.perf_counter()
        r = subprocess.run([sys.executable, "-X", "utf8", str(f)], input=inp, capture_output=True, text=True,
                           encoding="utf-8", timeout=60)
        t = time.perf_counter() - t
    if r.returncode:
        raise AssertionError("參考解執行失敗:\n" + r.stderr[-800:])
    return norm(r.stdout), t


def build(m):
    """驗證一題，回傳 [(輸入, 輸出)]"""
    import json
    assert m.DIFF in (1, 2, 3), "DIFF 必須是 1-3"
    for name in ("EN", "TITLE", "STORY", "INP", "OUT", "LIM", "SOL"):
        assert getattr(m, name).strip(), f"{name} 是空的"
    code = m.SOL.strip() + "\n"
    r = random.Random(m.key)
    small = list(m.FIXED) + [m.gen(r, False) for _ in range(CROSS_CHECKS)]
    p = subprocess.run([sys.executable, "-X", "utf8", "-c", BATCH], input=json.dumps([code, small]),
                       capture_output=True, text=True, encoding="utf-8", timeout=300)
    assert p.returncode == 0, "參考解在小測資上執行失敗:\n" + p.stderr[-800:]
    answers = [norm(x) for x in json.loads(p.stdout)]
    for s, a in zip(small, answers):
        b = norm(m.brute(s))
        assert a == b, f"與暴力解不一致\n--輸入--\n{s}\n--參考解--\n{a}\n--暴力解--\n{b}"
    assert len(set(answers)) >= min(4, CROSS_CHECKS // 50), f"小測資的答案幾乎都一樣: {set(answers)}"
    # 收錄的測資：手寫、輸出最長的兩筆隨機小測資、大測資
    pool = sorted(set(small[len(m.FIXED):]) - set(m.FIXED), key=lambda s: (len(s), s))
    picked = [pool[len(pool) // 2], pool[-1]] if len(pool) > 1 else pool
    cases = list(m.FIXED) + picked + [m.gen(r, True) for _ in range(getattr(m, "N_BIG", 1))]
    tests, slow = [], 0
    for s in dict.fromkeys(cases):
        assert len(s) <= MAX_INPUT, f"測資過大: {len(s)} 字元"
        out, t = run(code, s)
        if t > RUN_LIMIT:                       # 電腦忙碌時重測一次再判定
            t = min(t, run(code, s)[1])
        assert out, "輸出是空的"
        assert len(out) <= MAX_INPUT, f"輸出過大: {len(out)} 字元"
        slow = max(slow, t)
        tests.append((s if s.endswith("\n") else s + "\n", out + "\n"))
    assert slow <= RUN_LIMIT, f"參考解太慢: {slow:.2f} 秒"
    assert len(tests) >= 4, "測資少於 4 筆"
    assert len({o for _, o in tests}) >= 2, "所有測資的答案都相同"
    m.slow = slow
    return tests


def describe(m, tests):
    inp, out = tests[0]
    return (f"（ICPC 世界總決賽 {m.year} 年 {m.letter} 題 {m.EN}，題意重新撰寫）\n{m.STORY.strip()}\n\n"
            f"【輸入格式】\n{m.INP.strip()}\n\n【輸出格式】\n{m.OUT.strip()}\n\n【限制】\n{m.LIM.strip()}\n\n"
            f"【範例】\n輸入：\n{inp.rstrip()}\n輸出：\n{out.rstrip()}\n\n原題參考：{ARCHIVE.format(y=m.year, p=m.letter)}")


def write(items):
    OUT.mkdir(exist_ok=True)
    for old in OUT.glob("WF*.txt"):
        old.unlink()
    with CSV_FILE.open("w", encoding="utf-8", newline="") as f:
        w = csv.writer(f, quoting=csv.QUOTE_MINIMAL)
        w.writerow(HEADER)
        for m, tests in items:
            desc = describe(m, tests)
            for i, (a, b) in enumerate(tests):
                w.writerow([m.code, "ICPC", m.TITLE, desc, m.DIFF, "Active", "Python", m.SOL.strip() + "\n", i, i < 2, a, b])
            parts = [f"ICPC 世界總決賽 {m.code}  {m.TITLE}\n\n難度：{LEVELS[m.DIFF]}\n\n== 題目 ==\n{desc}\n\n"
                     f"== 參考解法 (Python) ==\n{m.SOL.strip()}\n"]
            parts += [f"\n== 範例 {i + 1} 輸入 ==\n{a.rstrip()}\n== 範例 {i + 1} 輸出 ==\n{b.rstrip()}\n" for i, (a, b) in enumerate(tests[:2])]
            (OUT / f"{m.code}.txt").write_text("".join(parts), encoding="utf-8", newline="\n")
    years = sorted({m.year for m, _ in items})
    count = {d: sum(m.DIFF == d for m, _ in items) for d in LEVELS}
    rows = "\n".join(f"| {m.code} | {m.year} | [{m.EN}]({ARCHIVE.format(y=m.year, p=m.letter)}) | {m.TITLE} | {LEVELS[m.DIFF]} |" for m, _ in items)
    (OUT / "README.md").write_text(f"""# ICPC 世界總決賽 題庫

{years[0]} 到 {years[-1]} 年，每年精選數題，共 {len(items)} 題（{'、'.join(f'{LEVELS[d]} {n} 題' for d, n in count.items())}）。難度是指在這份題庫裡的相對難度，整體比其他題庫難。

## 內容說明

- 題意以中文重新撰寫，輸入格式也簡化成每次執行只處理一筆資料，**和官方題目不完全相同**，不能直接拿來提交到其他解題網站。
- 測資與 Python 參考解都是這個專案自行製作，沒有收錄官方題目敘述、圖片或官方測資。每題都以另一種作法的程式交叉比對過。
- 只挑選答案唯一、可以逐字比對的題目；互動題與允許多種答案的題目沒有收錄。
- 題目的構想屬於 ICPC 與各題作者，本專案與 ICPC 沒有隸屬關係。想看完整原題，請點下表的英文題名。

## 匯入方式

到程式的「匯入」頁貼上 `ICPC-problems.csv` 的連結，按「從網址載入」；或選擇本資料夾的 `ICPC-problems.csv`，再執行匯入。

重新產生：`PYTHONUTF8=1 python scripts/generate_icpc_import_csv.py`

## 題目列表

| 題號 | 年份 | 原題 | 中文題名 | 難度 |
| --- | :---: | --- | --- | :---: |
{rows}
""", encoding="utf-8", newline="\n")


def main():
    args = sys.argv[1:]
    check = args[:1] == ["--check"]
    paths = [SRC / f"{a}.py" for a in args[1:]] if check and args[1:] else sorted(SRC.glob("wf*.py"))

    def job(path):
        try:
            m = load(path)
            return m, build(m), None
        except Exception as ex:                 # 一題失敗仍要列出其他題的結果
            return path.stem, None, f"{type(ex).__name__}: {ex}"

    with ThreadPoolExecutor(max(1, min(4, (os.cpu_count() or 2) // 2))) as pool:
        results = list(pool.map(job, paths))
    failed = [(k, e) for k, _, e in results if e]
    for m, tests, e in results:
        print(f"OK   {m.key} {m.TITLE} ({len(tests)} 筆測資, 最慢 {m.slow:.2f} 秒)" if not e else f"FAIL {m}: {e}")
    if failed:
        sys.exit(f"{len(failed)} 題未通過")
    if not check:
        write([(m, t) for m, t, _ in results])
        print(f"已輸出 {CSV_FILE.relative_to(ROOT)}: {len(results)} 題, {sum(len(t) for _, t, _ in results)} 筆測資")


if __name__ == "__main__":
    main()
