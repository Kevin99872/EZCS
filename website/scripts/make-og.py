# 產生社群預覽圖 public/og.{zh,en}.png (1200x630)，外觀與網站的編輯器風格一致
# 用法：python scripts/make-og.py <NotoSansTC[wght].ttf 的路徑> <CascadiaCode.ttf 的路徑>   需要 Pillow
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parent.parent / "public"
CHROME, PANEL, LINE, TEXT, SOFT = "#e6e9ee", "#ffffff", "#ccd2db", "#1b2230", "#525c6e"
GREEN, STATUS = "#08714c", "#2b3ac4"


def font(size, weight=700):
    f = ImageFont.truetype(sys.argv[1], size)
    f.set_variation_by_axes([weight])
    return f


def mono(size):
    return ImageFont.truetype(sys.argv[2], size)


for lang, title, note in (
    ("zh", ("考前，先在", "自己的電腦", "考一次"), "免費的程式考照練習軟體"),
    ("en", ("Sit the exam", "on your own", "computer first"), "Free certification practice"),
):
    image = Image.new("RGB", (1200, 630), PANEL)
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, 1200, 84), fill=CHROME)
    draw.line((0, 84, 1200, 84), fill=LINE, width=2)
    icon = Image.open(root / "icon.png").convert("RGBA").resize((52, 52), Image.LANCZOS)
    image.paste(icon, (28, 16), icon)
    draw.text((96, 42), "EZCS", font=font(34), fill=TEXT, anchor="lm")

    size, step = (72, 98) if lang == "zh" else (62, 92)
    for i, line in enumerate(title):
        y = 190 + i * step
        draw.text((58, y), str(i + 1), font=mono(26), fill=SOFT, anchor="rm")
        draw.text((90, y), line, font=font(size), fill=TEXT, anchor="lm")
    end = 90 + draw.textlength(title[-1], font=font(size))
    draw.rectangle((end + 10, y - size * 0.46, end + 16, y + size * 0.46), fill=GREEN)

    shot = Image.open(root / f"media/shots/exam.{lang}.webp").convert("RGB").resize((1067, 600), Image.LANCZOS)
    draw.rectangle((568, 130, 1200, 630), fill=CHROME, outline=LINE, width=2)
    image.paste(shot, (570, 132))

    draw.rectangle((0, 552, 1200, 630), fill=STATUS)
    draw.text((28, 591), note, font=font(30, 500), fill="white", anchor="lm")
    image.save(root / f"og.{lang}.png", optimize=True)
