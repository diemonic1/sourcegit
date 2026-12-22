"""Остальные репозитории: у каждого своё состояние, чтобы список на странице репозиториев был разным."""
import re
from repo import Repo

EXT = {"ts": "export function {n}() {{\n  return \"{t}\";\n}}", "py": "def {n}():\n    \"\"\"{t}.\"\"\"\n    return True\n",
       "cs": "public static class {N}\n{{\n    // {t}\n    public static bool IsEnabled => true;\n}}", "css": ".{k} {{\n  display: block;\n}}",
       "md": "## {t}\n\nSee the examples in this folder.", "sh": "# {t}\nalias {n}='git status'"}


def snippet(path, message):
    text = re.sub(r"^\w+: ", "", message).capitalize()
    words = re.findall(r"[a-z]+", text.lower())[:3]
    camel = words[0] + "".join(w.capitalize() for w in words[1:])
    return EXT[path.rsplit(".", 1)[1]].format(n=camel, N=camel[0].upper() + camel[1:], k="-".join(words), t=text)


def play(r, title, about, steps):
    """Шаг: (автор, файл, сообщение) - коммит; ("+", ветка) - новая ветка; (">", ветка) - переход; ("m", ветка) - слияние."""
    r.write("README.md", f"# {title}\n\n{about}")
    r.commit("mia", "Initial commit")
    for s in steps:
        if s[0] == "+":
            r.branch(s[1])
        elif s[0] == ">":
            r.go(s[1])
        elif s[0] == "m":
            r.merge("mia", s[1], delete=True)
        else:
            r.add(s[1], snippet(s[1], s[2]))
            r.commit(s[0], s[2])


def ahead(r, slug, count, branch="main"):
    r.remote(slug)
    r.pushed(branch, f"{branch}~{count}")
    r.default()


def behind(r, slug, count, branch="main"):
    r.remote(slug)
    r.pushed(branch)
    r.default()
    r.git("reset", "-q", "--hard", f"HEAD~{count}")


def pocket_chef(p, end):
    r = Repo(p, "Pocket Chef", end, 12)
    play(r, "Pocket Chef", "Recipes that fit what is left in the fridge.", [
        ("priya", "src/recipes.ts", "feat: recipe list"), ("theo", "src/timer.ts", "feat: cooking timer"),
        ("+", "feature/shopping-list"), ("priya", "src/shopping.ts", "feat: shopping list"),
        ("hana", "src/shopping.css", "style: checked items"), (">", "main"),
        ("owen", "src/units.ts", "fix: grams to ounces"), ("m", "feature/shopping-list"),
        ("mia", "docs/guide.md", "docs: how to add a recipe")])
    r.tag("v1.3.0", "Shopping list")
    ahead(r, "kitchen/pocket-chef", 0)


def trail_buddy(p, end):
    r = Repo(p, "Trail Buddy", end - __import__("datetime").timedelta(days=1), 13)
    play(r, "Trail Buddy", "Offline maps for hiking.", [
        ("lucas", "src/gps.ts", "feat: record a track"), ("lucas", "src/gpx.ts", "feat: export to GPX"),
        ("zoe", "src/elevation.ts", "feat: elevation profile"), ("owen", "src/battery.ts", "perf: save battery in background"),
        ("+", "feature/elevation-chart"), ("mia", "src/chart.ts", "feat: elevation chart"),
        ("mia", "src/chart.ts", "feat: highlight steep parts"), ("mia", "src/chart.ts", "fix: empty chart for short tracks"),
        ("mia", "src/chart.css", "style: gradient under the chart")])
    ahead(r, "outdoor/trail-buddy", 0, "main")
    r.pushed("feature/elevation-chart", "feature/elevation-chart~4")


def pixel_quest(p, end):
    r = Repo(p, "Pixel Quest", end, 16)
    play(r, "Pixel Quest", "A tiny platformer about a lost robot.", [
        ("mia", "Game/Player.cs", "feat: run and jump"), ("theo", "Game/Camera.cs", "feat: smooth camera"),
        ("+", "feature/boss-fight"), ("zoe", "Game/Boss.cs", "feat: first boss"), ("zoe", "Game/Boss.cs", "feat: second boss phase"),
        (">", "main"), ("hana", "Game/Particles.cs", "feat: dust under the feet"), ("m", "feature/boss-fight"),
        ("owen", "Game/Saves.cs", "fix: lost progress after restart"), ("+", "feature/double-jump"),
        ("mia", "Game/DoubleJump.cs", "feat: double jump")])
    r.tag("alpha-3")
    r.remote("robot/pixel-quest"), r.pushed("main"), r.pushed("feature/double-jump"), r.default()
    r.add("Game/Player.cs", "public static class CoyoteTime\n{\n    public const float Seconds = 0.12f;\n}")
    r.sub("Game/DoubleJump.cs", "IsEnabled => true", "IsEnabled => Player.HasBoots")


def star_courier(p, end):
    r = Repo(p, "Star Courier", end, 12)
    play(r, "Star Courier", "Deliver parcels between planets.", [
        ("theo", "Game/Ship.cs", "feat: ship controls"), ("theo", "Game/Gravity.cs", "feat: gravity of planets"),
        ("hana", "Game/Stars.cs", "feat: parallax stars"), ("lucas", "Game/Orders.cs", "feat: delivery orders"),
        ("zoe", "Game/Fuel.cs", "feat: fuel stations"), ("owen", "Game/Input.cs", "fix: inverted controls on gamepad"),
        ("lucas", "Game/Orders.cs", "feat: express delivery")])
    behind(r, "robot/star-courier", 3)


def blossom_shop(p, end):
    r = Repo(p, "Blossom Shop", end, 14)
    play(r, "Blossom Shop", "An online store for fresh flowers.", [
        ("hana", "src/catalog.ts", "feat: bouquet catalog"), ("priya", "src/cart.ts", "feat: shopping cart"),
        ("+", "feature/checkout"), ("priya", "src/checkout.ts", "feat: checkout form"), ("owen", "src/checkout.ts", "feat: delivery date"),
        (">", "main"), ("hana", "src/catalog.css", "style: larger photos"), ("m", "feature/checkout"),
        ("mia", "src/reviews.ts", "feat: customer reviews")])
    ahead(r, "blossom/shop", 0)
    r.write("src/giftCard.ts", 'export function giftCard(amount: number) {\n  return { amount, currency: "EUR" };\n}')
    r.add("src/cart.ts", "export function total(prices: number[]) {\n  return prices.reduce((sum, price) => sum + price, 0);\n}")
    r.git("add", "-A")


def blossom_api(p, end):
    r = Repo(p, "Blossom API", end, 11)
    play(r, "Blossom API", "Backend of the flower store.", [
        ("owen", "app/orders.py", "feat: create orders"), ("lucas", "app/stock.py", "feat: stock levels")])
    r.write("app/config.py", "TIMEOUT = 10\nRETRIES = 3")
    r.commit("owen", "chore: request settings")
    r.branch("feature/slow-suppliers")
    r.write("app/config.py", "TIMEOUT = 60\nRETRIES = 3")
    r.commit("lucas", "feat: wait longer for suppliers")
    r.go("main")
    r.write("app/config.py", "TIMEOUT = 15\nRETRIES = 5")
    r.commit("mia", "fix: more retries")
    ahead(r, "blossom/api", 1)
    r.tick()
    r.git("merge", "--no-ff", "feature/slow-suppliers", ok=False)  # оставляем конфликт


def landing(p, end):
    r = Repo(p, "Landing Page", end, 8)
    play(r, "Landing Page", "Promo page with a waiting list.", [
        ("hana", "src/hero.css", "style: hero section"), ("zoe", "src/form.ts", "feat: waiting list form"), ("hana", "src/footer.css", "style: footer")])
    ahead(r, "blossom/landing", 0)
    r.write("src/faq.ts", 'export const questions = ["When do you open?", "Do you ship abroad?"];')
    r.write("src/faq.css", ".faq {\n  max-width: 640px;\n}")


def palette(p, end):
    r = Repo(p, "Palette CLI", end, 10)
    play(r, "Palette CLI", "Pick color palettes in the terminal.", [
        ("mia", "palette/generate.py", "feat: generate a palette"), ("theo", "palette/export.py", "feat: export to CSS"),
        ("mia", "palette/contrast.py", "feat: check contrast")])
    r.tag("v0.4.0")
    r.add("palette/contrast.py", "MIN_RATIO = 4.5")
    r.commit("mia", "feat: minimal contrast ratio")
    ahead(r, "tools/palette-cli", 0)
    r.go("v0.4.0")


def tiny_charts(p, end):
    r = Repo(p, "Tiny Charts", end, 14)
    play(r, "Tiny Charts", "Small charts without dependencies.", [
        ("zoe", "src/line.ts", "feat: line chart"), ("zoe", "src/bar.ts", "feat: bar chart"), ("owen", "src/scale.ts", "fix: scale for negative values"),
        ("theo", "src/tooltip.ts", "feat: tooltips")])
    r.tag("v1.0.0", "Stable API")
    base = r.git("rev-parse", "HEAD")
    r.add("src/pie.ts", snippet("src/pie.ts", "feat: pie chart")), r.commit("zoe", "feat: pie chart")
    r.add("src/legend.ts", snippet("src/legend.ts", "feat: legend")), r.commit("theo", "feat: legend")
    r.remote("tools/tiny-charts"), r.pushed("main"), r.default()
    r.git("reset", "-q", "--hard", base)
    r.add("src/sparkline.ts", snippet("src/sparkline.ts", "feat: sparkline")), r.commit("mia", "feat: sparkline")


def dotfiles(p, end):
    r = Repo(p, "Dotfiles", end, 6)
    play(r, "Dotfiles", "Settings of my computers.", [("mia", "zsh/aliases.sh", "feat: short aliases"), ("mia", "git/hooks.sh", "feat: check messages")])


def field_notes(p, end):
    r = Repo(p, "Field Notes", end, 1)  # ещё ни одного коммита
    r.write("README.md", "# Field Notes\n\nIdeas that come during a walk.")
    r.write("2026-12.md", "# December\n\n- Try a radar map in Aurora")
