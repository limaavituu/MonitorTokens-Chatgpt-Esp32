"""Renderiza o bitmap incluido e a fonte local Adafruit; nao requer a imagem original."""
from pathlib import Path
import argparse
import math
import re
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--font", type=Path, default=ROOT / ".arduino/libraries/Adafruit_GFX_Library/src/glcdfont.c")
parser.add_argument("--used", type=float, default=94, help="Percentual usado, de 0 a 100; exemplo ficticio")
parser.add_argument("--reset", default="5d 22h", help="Prazo ilustrativo para a previa")
args = parser.parse_args()
if not math.isfinite(args.used) or not 0 <= args.used <= 100:
    parser.error("--used precisa estar entre 0 e 100")
if len(args.reset) > 8 or not args.reset.isascii():
    parser.error("--reset deve ter no maximo 8 caracteres ASCII")
if not args.font.is_file():
    parser.error("Fonte Adafruit nao encontrada. Execute Compilar-Firmware.ps1 ou informe --font com o caminho de glcdfont.c.")

header = (ROOT / "MonitorTokensESP32/chatgpt_logo.h").read_text(encoding="utf-8")
width = int(re.search(r"CHATGPT_LOGO_WIDTH\s*=\s*(\d+)", header).group(1))
height = int(re.search(r"CHATGPT_LOGO_HEIGHT\s*=\s*(\d+)", header).group(1))
bitmap = bytes(int(x, 16) for x in re.findall(r"0x([0-9a-fA-F]{2})", header))
stride = (width + 7) // 8
if len(bitmap) != stride * height:
    raise ValueError("Tamanho de bitmap incompativel com as dimensoes declaradas")
logo = Image.new("1", (width, height))
for y in range(height):
    for x in range(width):
        if bitmap[y * stride + x // 8] & (0x80 >> (x % 8)):
            logo.putpixel((x, y), 255)

font_array = args.font.read_text().split("font[] PROGMEM = {", 1)[1].split("};", 1)[0]
font = bytes(int(x, 16) for x in re.findall(r"0x([0-9A-Fa-f]{2})", font_array))
screen = Image.new("RGB", (128, 64), "black")

def text(x, y, value):
    for character in value:
        for col in range(5):
            bits = font[ord(character) * 5 + col]
            for row in range(8):
                if bits & (1 << row):
                    color = (255, 232, 0) if y + row < 16 else (255, 255, 255)
                    screen.putpixel((x + col, y + row), color)
        x += 6

text(0, 4, "reinicia em")
text(128 - 6 * len(args.reset), 4, args.reset)
left = (128 - width) // 2
screen.paste((255, 255, 255), (left, 16, left + width, 16 + height), logo)
remaining = 100 - args.used
percent = f"{math.ceil(remaining)}%"
text(4, 44, "uso restante")
text(124 - 6 * len(percent), 44, percent)
draw = ImageDraw.Draw(screen)
draw.rectangle((4, 52, 123, 55), outline="white")
fill = math.ceil(118 * remaining / 100)
if fill:
    draw.rectangle((5, 53, 5 + fill - 1, 54), fill="white")
text((128 - 6 * len("Codex / ChatGPT")) // 2, 57, "Codex / ChatGPT")
output = ROOT / "docs"
screen.save(output / "oled-preview-128x64.png")
screen.resize((768, 384), Image.Resampling.NEAREST).save(output / "oled-preview.png")
print("Previas geradas com valores ilustrativos; bitmap do firmware preservado.")
