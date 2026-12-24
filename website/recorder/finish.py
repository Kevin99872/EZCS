"""把錄影原檔轉成網站用的素材。

用法: python finish.py <錄影輸出資料夾> [ffmpeg 路徑] [只處理的片段 ...]
輸出: website/public/media/{片段}.{語言}.mp4 / .webp / .vtt、shots/*.webp，
      以及 website/src/content/media.json (長度與章節時間取自實際錄影)
需要 Pillow。
"""
import json
import shutil
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

from PIL import Image

CLIPS = ["hero", "import", "exam", "ai", "themes"]
LANGS = ["zh", "en"]
SITE = Path(__file__).resolve().parent.parent
MEDIA = SITE / "public" / "media"

# 原檔是 BT.601；瀏覽器會把 HD 影片當成 BT.709，不轉換並標記的話顏色會偏
COLOR = ("scale=in_color_matrix=bt601:in_range=tv:out_color_matrix=bt709:out_range=tv,"
         "setparams=colorspace=bt709:color_primaries=bt709:color_trc=bt709:range=tv")


def encode(ffmpeg, raw, name):
    """壓成網頁可直接播放的 H.264：faststart 讓影片不必整個下載完才開始播"""
    subprocess.run([
        ffmpeg, "-hide_banner", "-loglevel", "error", "-y", "-i", str(raw / f"{name}.raw.mkv"),
        "-vf", COLOR, "-c:v", "libx264", "-preset", "slow", "-crf", "23", "-pix_fmt", "yuv420p", "-g", "150",
        "-movflags", "+faststart", "-an", str(MEDIA / f"{name}.mp4"),
    ], check=True)
    return name


def to_webp(source, target):
    target.parent.mkdir(parents=True, exist_ok=True)
    Image.open(source).convert("RGB").save(target, "WEBP", quality=80, method=6)


def main():
    raw = Path(sys.argv[1])
    ffmpeg = sys.argv[2] if len(sys.argv) > 2 else "ffmpeg"
    MEDIA.mkdir(parents=True, exist_ok=True)
    names = [f"{c}.{l}" for c in (sys.argv[3:] or CLIPS) for l in LANGS if (raw / f"{c}.{l}.raw.mkv").exists()]

    with ThreadPoolExecutor(2) as pool:
        for name in pool.map(lambda n: encode(ffmpeg, raw, n), names):
            print("完成", name)

    index_file = SITE / "src" / "content" / "media.json"
    index = json.loads(index_file.read_text(encoding="utf-8")) if index_file.exists() else {}
    for name in names:
        clip, lang = name.split(".")
        to_webp(raw / f"{name}.png", MEDIA / f"{name}.webp")
        if (raw / f"{name}.vtt").exists():
            shutil.copyfile(raw / f"{name}.vtt", MEDIA / f"{name}.vtt")
        index.setdefault(clip, {})[lang] = json.loads((raw / f"{name}.json").read_text(encoding="utf-8"))

    for shot in (raw / "shots").glob("*.png"):
        to_webp(shot, MEDIA / "shots" / f"{shot.stem}.webp")

    index_file.parent.mkdir(parents=True, exist_ok=True)
    index_file.write_text(json.dumps(index, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
