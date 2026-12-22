"""Рисует иконки репозиториев и аватары авторов. Все картинки нарисованы кодом, чужих изображений нет."""
import math
from PIL import Image, ImageDraw, ImageChops

S = 512  # рисуем крупно и уменьшаем, чтобы края были гладкими


def rgb(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def gradient(top, bottom):
    line = Image.new("RGBA", (1, S))
    t, b = rgb(top), rgb(bottom)
    for y in range(S):
        k = y / (S - 1)
        line.putpixel((0, y), tuple(round(t[i] + (b[i] - t[i]) * k) for i in range(4)))
    return line.resize((S, S))


def rounded(img, radius=116):
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, S - 1, S - 1), radius, fill=255)
    img.putalpha(ImageChops.multiply(img.getchannel("A"), mask))
    return img


W = rgb("#ffffff")


def aurora(d):
    d.ellipse((250, 90, 420, 260), fill=rgb("#ffd76a"))
    for box in ((90, 250, 250, 410), (170, 180, 350, 380), (290, 260, 430, 410)):
        d.ellipse(box, fill=W)
    d.rectangle((165, 330, 360, 410), fill=W)


def chef(d):
    for box in ((110, 130, 260, 280), (180, 90, 335, 260), (255, 130, 405, 280)):
        d.ellipse(box, fill=W)
    d.polygon([(155, 230), (360, 230), (345, 350), (170, 350)], fill=W)
    d.rounded_rectangle((165, 368, 350, 415), 18, fill=W)


def trail(d):
    d.ellipse((330, 100, 400, 170), fill=rgb("#fff1b8"))
    d.polygon([(50, 410), (205, 150), (350, 410)], fill=W)
    d.polygon([(250, 410), (355, 245), (465, 410)], fill=rgb("#d5f5e3"))
    d.polygon([(205, 150), (160, 226), (190, 215), (210, 238), (232, 212), (248, 228)], fill=rgb("#5cc79a"))


def pixel(d):
    rows = ["..X..X..", "..XXXX..", ".XXXXXX.", ".X.XX.X.", "XXXXXXXX", "X.XXXX.X", "..X..X..", ".XX..XX."]
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch == "X":
                d.rectangle((96 + x * 40, 96 + y * 40, 136 + x * 40, 136 + y * 40), fill=W)


def rocket(d):
    d.polygon([(256, 70), (330, 190), (330, 340), (182, 340), (182, 190)], fill=W)
    d.polygon([(182, 260), (110, 360), (182, 350)], fill=rgb("#ffb3c1"))
    d.polygon([(330, 260), (402, 360), (330, 350)], fill=rgb("#ffb3c1"))
    d.ellipse((216, 180, 296, 260), fill=rgb("#4338ca"))
    d.polygon([(215, 355), (297, 355), (256, 450)], fill=rgb("#ffd166"))


def flower(d):
    for i in range(6):
        a = math.radians(60 * i + 30)
        x, y = 256 + 98 * math.cos(a), 256 + 98 * math.sin(a)
        d.ellipse((x - 74, y - 74, x + 74, y + 74), fill=W)
    d.ellipse((196, 196, 316, 316), fill=rgb("#ffcf4a"))


def stack(d):
    for y, c in ((330, "#c7f0ea"), (245, "#e3f8f5"), (160, "#ffffff")):
        d.polygon([(256, y - 75), (420, y), (256, y + 75), (92, y)], fill=rgb(c), outline=rgb("#0f766e"), width=8)


def page(d):
    d.rounded_rectangle((90, 115, 422, 397), 34, fill=W)
    d.rectangle((90, 175, 422, 187), fill=rgb("#f59e0b"))
    for i, c in enumerate(("#ef4444", "#f59e0b", "#22c55e")):
        d.ellipse((118 + i * 38, 134, 142 + i * 38, 158), fill=rgb(c))
    d.rounded_rectangle((122, 215, 250, 360), 16, fill=rgb("#fde3b0"))
    for y in (222, 268, 314):
        d.rounded_rectangle((275, y, 390, y + 24), 12, fill=rgb("#fbc97a"))


def palette(d):
    for i, c in enumerate(("#ff6b6b", "#ffd166", "#4ecdc4", "#7c9cff")):
        x, y = 104 + (i % 2) * 160, 104 + (i // 2) * 160
        d.rounded_rectangle((x, y, x + 144, y + 144), 36, fill=rgb(c))


def bars(d):
    for x, h, c in ((105, 120, "#dbeafe"), (185, 200, "#ffffff"), (265, 160, "#dbeafe"), (345, 280, "#ffffff")):
        d.rounded_rectangle((x, 400 - h, x + 62, 400), 18, fill=rgb(c))


def terminal(d):
    d.line([(120, 165), (215, 256), (120, 347)], fill=rgb("#4ade80"), width=44, joint="curve")
    d.rounded_rectangle((245, 325, 400, 367), 20, fill=W)


def notebook(d):
    d.rounded_rectangle((130, 90, 400, 422), 30, fill=W)
    d.rectangle((180, 90, 194, 422), fill=rgb("#f9a8d4"))
    for y in (165, 225, 285):
        d.rounded_rectangle((225, y, 360, y + 20), 10, fill=rgb("#e2b6d0"))
    for y in (140, 220, 300, 380):
        d.ellipse((110, y - 16, 150, y + 16), fill=rgb("#831843"))


ICONS = {
    "aurora": (aurora, "#38bdf8", "#4f46e5"), "chef": (chef, "#fb923c", "#dc2626"),
    "trail": (trail, "#34d399", "#047857"), "pixel": (pixel, "#c084fc", "#7e22ce"),
    "rocket": (rocket, "#6366f1", "#1e1b4b"), "flower": (flower, "#f9a8d4", "#db2777"),
    "stack": (stack, "#2dd4bf", "#0f766e"), "page": (page, "#fcd34d", "#ea580c"),
    "palette": (palette, "#475569", "#1e293b"), "bars": (bars, "#60a5fa", "#1d4ed8"),
    "terminal": (terminal, "#374151", "#111827"), "notebook": (notebook, "#f472b6", "#9d174d"),
}


def icon(name, file):
    draw, top, bottom = ICONS[name]
    img = gradient(top, bottom)
    draw(ImageDraw.Draw(img))
    rounded(img).resize((128, 128), Image.LANCZOS).save(file)


def avatar(file, bg, skin, hair, shirt, style):
    img = gradient(*bg)
    d = ImageDraw.Draw(img)
    skin, dark, hair, shirt = rgb(skin), rgb("#2b2130"), rgb(hair), rgb(shirt)
    if style == "long":
        d.rounded_rectangle((120, 110, 392, 420), 130, fill=hair)
    elif style == "bun":
        d.ellipse((196, 30, 316, 150), fill=hair)
    elif style == "curly":
        for i in range(11):
            a = math.radians(170 + i * 20)
            x, y = 256 + 118 * math.cos(a), 215 + 118 * math.sin(a)
            d.ellipse((x - 52, y - 52, x + 52, y + 52), fill=hair)
    d.ellipse((66, 385, 446, 700), fill=shirt)
    d.rounded_rectangle((214, 320, 298, 430), 40, fill=skin)
    d.ellipse((152, 118, 360, 362), fill=skin)
    # чёлка: верхняя часть чуть большего овала
    d.chord((144, 100, 368, 350), 188, 352, fill=hair)
    if style == "beard":
        d.chord((152, 150, 360, 372), 10, 170, fill=hair)
        d.rounded_rectangle((222, 296, 290, 316), 10, fill=skin)
    d.ellipse((202, 232, 226, 260), fill=dark)
    d.ellipse((286, 232, 310, 260), fill=dark)
    if style == "glasses":
        for x in (214, 298):
            d.ellipse((x - 36, 210, x + 36, 282), outline=dark, width=9)
        d.line((250, 244, 262, 244), fill=dark, width=9)
    if style != "beard":
        d.arc((218, 262, 294, 322), 20, 160, fill=dark, width=9)
    img.convert("RGB").resize((256, 256), Image.LANCZOS).save(file, "PNG")
