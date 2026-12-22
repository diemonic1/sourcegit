"""Тонкая обёртка над git: детерминированные даты и авторы, без настроек пользователя."""
import os
import random
import subprocess
from datetime import datetime, timedelta
from pathlib import Path

PEOPLE = {
    "mia": ("Mia Larsen", "mia.larsen@example.com"),
    "theo": ("Theo Grant", "theo.grant@example.com"),
    "priya": ("Priya Nair", "priya.nair@example.com"),
    "lucas": ("Lucas Moreau", "lucas.moreau@example.com"),
    "hana": ("Hana Sato", "hana.sato@example.com"),
    "owen": ("Owen Blake", "owen.blake@example.com"),
    "zoe": ("Zoe Adler", "zoe.adler@example.com"),
}


class Repo:
    def __init__(self, path: Path, name: str, end: datetime, commits: int, step_hours: float = 9):
        self.path, self.name = path, name
        self.rnd = random.Random(name)
        self.step = step_hours
        self.now = end - timedelta(hours=step_hours * commits * 1.6)  # с запасом на ночи
        self.end = end
        path.mkdir(parents=True)
        self.git("init", "-q", "-b", "main")
        me = PEOPLE["mia"]
        for k, v in {"user.name": me[0], "user.email": me[1], "core.autocrlf": "false", "core.safecrlf": "false",
                     "commit.gpgsign": "false", "tag.gpgsign": "false", "gc.auto": "0"}.items():
            self.git("config", k, v)

    def git(self, *args, who="mia", ok=True, stdin=None):
        name, mail = PEOPLE[who]
        stamp = self.now.strftime("%Y-%m-%dT%H:%M:%S")
        env = {k: v for k, v in os.environ.items() if not k.startswith("GIT_")}
        env.update(GIT_CONFIG_GLOBAL=os.devnull, GIT_CONFIG_NOSYSTEM="1", GIT_AUTHOR_NAME=name, GIT_AUTHOR_EMAIL=mail,
                   GIT_COMMITTER_NAME=name, GIT_COMMITTER_EMAIL=mail, GIT_AUTHOR_DATE=stamp, GIT_COMMITTER_DATE=stamp,
                   GIT_EDITOR="true")
        r = subprocess.run(["git", *args], cwd=self.path, env=env, input=stdin, capture_output=True, text=True, encoding="utf-8")
        if ok and r.returncode:
            raise RuntimeError(f"{self.name}: git {' '.join(args)}\n{r.stdout}{r.stderr}")
        return r.stdout.strip()

    def tick(self):
        self.now += timedelta(hours=self.step * self.rnd.uniform(.55, 1.4), minutes=self.rnd.randrange(60))
        if not 9 <= self.now.hour < 21:  # ночью никто не работает
            morning = self.now + timedelta(days=1 if self.now.hour >= 21 else 0)
            self.now = morning.replace(hour=9 + self.rnd.randrange(4))
        self.now += timedelta(seconds=self.rnd.randrange(60))
        assert self.now <= self.end, f"{self.name}: increase the number of commits"

    # --- файлы ---
    def write(self, path, text):
        f = self.path / path
        f.parent.mkdir(parents=True, exist_ok=True)
        f.write_text(text.strip("\n") + "\n", encoding="utf-8", newline="\n")

    def add(self, path, text):
        f = self.path / path
        old = f.read_text(encoding="utf-8") if f.exists() else ""
        self.write(path, old + ("\n" if old else "") + text.strip("\n"))

    def sub(self, path, old, new):
        text = (self.path / path).read_text(encoding="utf-8")
        assert text.count(old) == 1, f"{self.name}/{path}: {text.count(old)}x {old!r}"
        self.write(path, text.replace(old, new))

    # --- история ---
    def commit(self, who, message):
        self.tick()
        self.git("add", "-A")
        self.git("commit", "-q", "-F", "-", who=who, stdin=message)

    def branch(self, name, start=None):
        self.git("checkout", "-q", "-b", name, *([start] if start else []))

    def go(self, name):
        self.git("checkout", "-q", name)

    def merge(self, who, branch, message=None, delete=False):
        self.tick()
        self.git("merge", "-q", "--no-ff", "-m", message or f"Merge branch '{branch}'", branch, who=who)
        if delete:
            self.git("branch", "-q", "-D", branch)

    def tag(self, name, message=None):
        self.git("tag", *(["-a", "-m", message] if message else []), name)

    # --- фейковый сервер: только ссылки refs/remotes, сеть не нужна ---
    def remote(self, slug, name="origin"):
        self.git("remote", "add", name, f"https://git.example.com/{slug}.git")

    def pushed(self, branch, at=None, track=True, name="origin"):
        self.git("update-ref", f"refs/remotes/{name}/{branch}", at or branch)
        if track and self.git("branch", "--list", branch):
            self.git("branch", "-q", f"--set-upstream-to={name}/{branch}", branch)

    def default(self, branch="main", name="origin"):
        self.git("symbolic-ref", f"refs/remotes/{name}/HEAD", f"refs/remotes/{name}/{branch}")

    def stash(self, message, untracked=False):
        self.git("stash", "push", "-q", *(["-u"] if untracked else []), "-m", message)
