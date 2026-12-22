"""Собирает демо-данные: репозитории, иконки, аватары и настройки приложения.

    python generate.py <папка> [--shown-root P:/]

<папка> полностью пересоздаётся, но только если её сделал этот же скрипт.
"""
import argparse
import hashlib
import json
import os
import shutil
import stat
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime
from pathlib import Path

import art
import aurora
import others
from repo import PEOPLE

END = datetime(2026, 12, 21, 17, 40)  # дата последнего коммита; фиксирована, чтобы скриншоты не менялись зря
MARKER = ".sourcegit-demo"

# (колонка, группа, emoji группы, [(папка, название, иконка, сборщик)])
GROUPS = [
    (0, "Mobile Apps", "📱", [("aurora-weather", "Aurora Weather", "aurora", aurora.build), ("pocket-chef", "Pocket Chef", "chef", others.pocket_chef),
                              ("trail-buddy", "Trail Buddy", "trail", others.trail_buddy)]),
    (0, "Games", "🎮", [("pixel-quest", "Pixel Quest", "pixel", others.pixel_quest), ("star-courier", "Star Courier", "rocket", others.star_courier)]),
    (0, "Personal", "🏡", [("dotfiles", "Dotfiles", "terminal", others.dotfiles), ("field-notes", "Field Notes", "notebook", others.field_notes)]),
    (1, "Blossom", "🌸", [("blossom-shop", "Blossom Shop", "flower", others.blossom_shop), ("blossom-api", "Blossom API", "stack", others.blossom_api),
                          ("landing-page", "Landing Page", "page", others.landing)]),
    (1, "Open Source", "🧩", [("palette-cli", "Palette CLI", "palette", others.palette), ("tiny-charts", "Tiny Charts", "bars", others.tiny_charts)]),
]
TABS = ["aurora-weather", "blossom-shop", "pixel-quest"]

FACES = {
    "mia": (("#fbcfe8", "#f472b6"), "#ffd9bf", "#8a4b2a", "#7c3aed", "long"),
    "theo": (("#bfdbfe", "#3b82f6"), "#f3c6a5", "#3b2a20", "#0f766e", "beard"),
    "priya": (("#fde68a", "#f59e0b"), "#c98e62", "#1f1722", "#be123c", "bun"),
    "lucas": (("#bbf7d0", "#22c55e"), "#8d5a3b", "#1a1413", "#f8fafc", "curly"),
    "hana": (("#ddd6fe", "#8b5cf6"), "#ffe0c7", "#17131c", "#f43f5e", "long"),
    "owen": (("#fed7aa", "#fb923c"), "#ffd6b8", "#c2551d", "#1e3a8a", "glasses"),
    "zoe": (("#a5f3fc", "#06b6d4"), "#e8b48e", "#e0b04a", "#334155", "curly"),
}


def remove(path: Path):
    def unlock(func, name, _):  # объекты git доступны только для чтения
        os.chmod(name, stat.S_IWRITE)
        func(name)
    shutil.rmtree(path, onexc=unlock)


def clean(out: Path):
    if out.exists():
        if any(out.iterdir()) and not (out / MARKER).exists():
            raise SystemExit(f"{out} is not empty and was not created by this script")
        remove(out)


def main():
    a = argparse.ArgumentParser()
    a.add_argument("out", type=Path)
    a.add_argument("--shown-root", help="корень в путях, которые видит приложение (например диск subst)")
    a = a.parse_args()
    out = a.out.resolve()
    clean(out)
    (out / "data/avatars").mkdir(parents=True)
    (out / "data/repository_icons").mkdir()
    (out / MARKER).touch()
    root = (a.shown_root or out.as_posix()).rstrip("/")

    for key, face in FACES.items():
        art.avatar(out / "data/avatars" / hashlib.md5(PEOPLE[key][1].encode()).hexdigest(), *face)

    # Репозитории не зависят друг от друга, поэтому собираются одновременно.
    with ThreadPoolExecutor(6) as pool:
        jobs = [pool.submit(build, out / "Projects" / folder, END) for *_, repos in GROUPS for folder, _, _, build in repos]
        for job in jobs:
            job.result()

    nodes = []
    for column, group, emoji, repos in GROUPS:
        subs = []
        for folder, name, icon, _ in repos:
            path = out / "Projects" / folder
            art.icon(icon, out / f"data/repository_icons/{icon}.png")
            states = {"LastCommitMessage": "feat: show wind direction on forecast cards" if folder == "aurora-weather" else "",
                      "IsLocalBranchesExpandedInSideBar": True, "IsRemotesExpandedInSideBar": True,
                      "ExpandedBranchNodesInSideBar": ["refs/heads/feature", "refs/heads/fix", "refs/heads/release", "refs/remotes/origin", "refs/remotes/origin/feature"]}
            (path / ".git/sourcegit.uistates").write_text(json.dumps(states), encoding="utf-8")
            subs.append({"Id": f"{root}/Projects/{folder}", "Name": name, "Icon": f"{icon}.png", "IsRepository": True})
        nodes.append({"Id": hashlib.md5(group.encode()).hexdigest(), "Name": group, "Emoji": emoji, "IsRepository": False,
                      "IsExpanded": True, "Column": column, "SubNodes": subs})

    preferences = {
        "Locale": "en_US", "Theme": "Dark", "Check4UpdatesOnStartup": False, "EnableAutoFetch": False,
        "UseTwoColumnsOnWelcome": True, "FindIconOfNewRepositories": False, "HasImportedGitHubAccounts": True, "DateTimeFormat": 2,  # числовая дата: название месяца берётся из языка Windows
        "UseSyntaxHighlighting": True, "ChangeViewMode": 2,
        "Layout": {"LauncherWidth": 1536, "LauncherHeight": 900, "RepositorySidebarWidth": 250,
                   "CommitTreeDetail": {"Height": 0.5, "Width": 0.5, "IsCollapsed": True}},
        "RepositoryNodes": nodes,
        "Workspaces": [{"Name": "Default", "IsActive": True, "RestoreOnStartup": True, "ActiveIdx": 0,
                        "Repositories": [f"{root}/Projects/{t}" for t in TABS]}],
    }
    (out / "data/preference.json").write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")


if __name__ == "__main__":
    main()
