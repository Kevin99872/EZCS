# 產生社群預覽圖 public/og.{zh,en}.png (1200x630)
# 用法：python scripts/make-og.py <ChironGoRoundTC[wght].ttf 的路徑>   需要 Pillow
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parent.parent / "public"
INK, PENCIL = "#2b3ac4", "#aab2f5"


def font(size):
    f = ImageFont.truetype(sys.argv[1], size)
    f.set_variation_by_axes([700])
    return f


for lang, title, note in (
    ("zh", "考前，先在\n自己的電腦\n考一次", "免費的程式考照練習軟體"),
    ("en", "Sit the exam\non your own\ncomputer first", "Free certification practice"),
):
    image = Image.new("RGB", (1200, 630), INK)
    draw = ImageDraw.Draw(image)
    for y in range(40, 600, 28):
        draw.rectangle((28, y, 48, y + 7), fill=PENCIL)
    icon = Image.open(root / "icon.png").convert("RGBA").resize((72, 72), Image.LANCZOS)
    image.paste(icon, (80, 52), icon)
    draw.text((168, 88), "EZCS", font=font(44), fill="white", anchor="lm")
    draw.multiline_text((88, 178), title, font=font(70 if lang == "zh" else 62), fill="white", spacing=22)
    draw.text((88, 560), note, font=font(30), fill="#d9ddff", anchor="lm")
    shot = Image.open(root / f"media/shots/exam.{lang}.webp").convert("RGB").resize((1120, 630), Image.LANCZOS)
    mask = Image.new("L", shot.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, *shot.size), 16, fill=255)
    image.paste(shot, (580, 90), mask)
    image.save(root / f"og.{lang}.png", optimize=True)
