"""Снимает скриншоты приложения на демо-данных и перезаписывает SK1.png ... в папке назначения.

    python shoot.py --exe <SourceGit.exe> --out <папка для скриншотов>

Каждый кадр снимает отдельная копия приложения со своей папкой data (портативный режим),
поэтому настройки пользователя и его открытый SourceGit не затрагиваются.
"""
import argparse
import ctypes
import json
import os
import shutil
import string
import subprocess
import sys
import tempfile
import time
from concurrent.futures import ThreadPoolExecutor
from ctypes import wintypes
from pathlib import Path

from generate import remove
from PIL import Image, ImageChops, ImageStat

HERE = Path(__file__).resolve().parent
user32, gdi32 = ctypes.windll.user32, ctypes.windll.gdi32
user32.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))
for f in ("GetWindowDC", "GetWindow"):
    getattr(user32, f).restype = ctypes.c_void_p
for f in ("CreateCompatibleDC", "CreateCompatibleBitmap", "SelectObject"):
    getattr(gdi32, f).restype = ctypes.c_void_p

# Клики в логических пикселях окна.
NEW_TAB, CHANGES, TREE = (594, 24), (25, 169), (25, 269)  # кнопка "+" и пункты левого меню репозитория
COMMIT = (560, 159)  # вторая строка графа: "feat: play radar animation"
FILE = (450, 340)  # ForecastCard.tsx в списке unstaged
SHOTS = {
    "SK1": {"theme": "Dark", "clicks": [NEW_TAB]},            # все репозитории
    "SK2": {"theme": "Dark", "clicks": [COMMIT]},             # граф и информация о коммите
    "SK3": {"theme": "Light", "clicks": [COMMIT]},            # то же в светлой теме
    "SK4": {"theme": "Dark", "clicks": [CHANGES, FILE]},      # локальные изменения
    "SK5": {"theme": "Dark", "clicks": [TREE]},               # дерево коммитов
}


def find_window(pid):
    found = []

    @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    def visit(hwnd, _):
        owner = wintypes.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(owner))
        if owner.value == pid and user32.IsWindowVisible(hwnd) and user32.GetWindowTextLengthW(hwnd):
            found.append(hwnd)
        return True
    user32.EnumWindows(visit, 0)
    return found[0] if found else None


def grab(hwnd):
    r = wintypes.RECT()
    user32.GetClientRect(wintypes.HWND(hwnd), ctypes.byref(r))
    w, h = r.right, r.bottom
    dc = ctypes.c_void_p(user32.GetWindowDC(wintypes.HWND(hwnd)))
    mem = ctypes.c_void_p(gdi32.CreateCompatibleDC(dc))
    bmp = ctypes.c_void_p(gdi32.CreateCompatibleBitmap(dc, w, h))
    gdi32.SelectObject(mem, bmp)
    user32.PrintWindow(wintypes.HWND(hwnd), mem, 3)  # клиентская область, вместе с тем, что рисует видеокарта
    head = (ctypes.c_byte * 40)()
    ctypes.memmove(head, (ctypes.c_int32 * 3)(40, w, -h), 12)
    ctypes.memmove(ctypes.addressof(head) + 12, (ctypes.c_int16 * 2)(1, 32), 4)
    data = ctypes.create_string_buffer(w * h * 4)
    gdi32.GetDIBits(mem, bmp, 0, h, data, head, 0)
    gdi32.DeleteObject(bmp), gdi32.DeleteDC(mem), user32.ReleaseDC(wintypes.HWND(hwnd), dc)
    return Image.frombuffer("RGB", (w, h), data, "raw", "BGRX", 0, 1).copy()


def settle(hwnd, name, quiet=1.2, limit=20):
    """Ждёт, пока картинка перестанет меняться."""
    last, since, stop = grab(hwnd), time.time(), time.time() + limit
    while time.time() < stop:
        time.sleep(.3)
        now = grab(hwnd)
        box = ImageChops.difference(last, now).getbbox()
        if box and box[2] - box[0] <= 4:  # мигает курсор в поле поиска: оставляем кадр, где его не видно (фон тёмный)
            last = min(last, now, key=lambda i: sum(ImageStat.Stat(i.crop(box)).sum))
        elif box:
            last, since = now, time.time()
        elif time.time() - since > quiet and max(ImageStat.Stat(now).stddev) > 4:
            return last
    failed = Path(tempfile.gettempdir()) / f"sourcegit-failed-{name}.png"
    now.save(failed)
    raise RuntimeError(f"{name}: see {failed}, the window keeps changing or stays empty")


def click(hwnd, x, y):
    k = user32.GetDpiForWindow(wintypes.HWND(hwnd)) / 96
    pos = (round(y * k) << 16) | round(x * k)
    for message, keys in ((0x200, 0), (0x201, 1), (0x202, 0)):  # move, down, up: настоящая мышь не двигается
        user32.PostMessageW(wintypes.HWND(hwnd), message, keys, pos)
        time.sleep(.05)
    user32.PostMessageW(wintypes.HWND(hwnd), 0x2A3, 0, 0)  # курсор ушёл из окна, подсветки не остаётся


def shoot(name, shot, exe, demo, work):
    app = work / name
    shutil.copytree(exe.parent, app, ignore=shutil.ignore_patterns("*.pdb", "data"))
    shutil.copytree(demo / "data", app / "data")
    file = app / "data/preference.json"
    p = json.loads(file.read_text(encoding="utf-8"))
    p["Theme"] = shot["theme"]
    p.update(shot.get("preferences", {}))
    file.write_text(json.dumps(p, ensure_ascii=False), encoding="utf-8")

    process = subprocess.Popen([str(app / exe.name)], cwd=app)
    try:
        stop = time.time() + 30
        while not (hwnd := find_window(process.pid)):
            if process.poll() is not None or time.time() > stop:
                raise RuntimeError(f"{name}: the app did not open a window")
            time.sleep(.2)
        image = settle(hwnd, name)
        for x, y in shot["clicks"]:
            click(hwnd, x, y)
            image = settle(hwnd, name)
        return image
    finally:
        process.kill()
        process.wait()


def main():
    a = argparse.ArgumentParser()
    a.add_argument("--exe", type=Path, required=True)
    a.add_argument("--out", type=Path, required=True)
    a.add_argument("--only", nargs="*", default=list(SHOTS))
    a = a.parse_args()
    exe = a.exe.resolve()
    if not exe.exists():
        raise SystemExit(f"{exe} not found, build the app first")

    work = Path(tempfile.mkdtemp(prefix="sourcegit-shots-"))
    # Временный диск, чтобы на скриншотах были пути вида P:\\Projects\\..., а не папка пользователя.
    drive = next(f"{x}:" for x in "PRTUVWXYZ" + string.ascii_uppercase[3:] if not os.path.exists(f"{x}:\\"))
    demo = work / "demo"
    try:
        subprocess.run([sys.executable, str(HERE / "generate.py"), str(demo), "--shown-root", drive], check=True)
        subprocess.run(["subst", drive, str(demo)], check=True)
        try:
            with ThreadPoolExecutor(5) as pool:
                images = dict(zip(a.only, pool.map(lambda n: shoot(n, SHOTS[n], exe, demo, work), a.only)))
        finally:
            subprocess.run(["subst", drive, "/D"], check=True)
        # Старые файлы заменяются, только когда сняты все кадры.
        a.out.mkdir(parents=True, exist_ok=True)
        for name, image in images.items():
            image.save(a.out / f"{name}.png", optimize=True)
            print(f"{name}.png {image.width}x{image.height}")
    finally:
        remove(work)


if __name__ == "__main__":
    main()
