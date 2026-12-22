"""Главный репозиторий для скриншотов: погодное приложение с ветвистой историей и незакоммиченными изменениями."""
from repo import Repo

CARD = '''
import { formatTemperature } from "../utils/units";
import type { DayForecast } from "../api/types";

interface Props {
  day: DayForecast;
  selected?: boolean;
}

export function ForecastCard({ day, selected }: Props) {
  return (
    <article className={selected ? "card card--selected" : "card"}>
      <h3>{day.weekday}</h3>
      <img src={`/icons/${day.icon}.svg`} alt={day.summary} />
      <p className="card__high">{formatTemperature(day.high)}</p>
      <p className="card__low">{formatTemperature(day.low)}</p>
    </article>
  );
}
'''
WEATHER = '''
import type { DayForecast, Place } from "./types";

const BASE_URL = "https://api.example.com/v1";

export async function fetchForecast(place: Place, days = 7): Promise<DayForecast[]> {
  const query = `lat=${place.lat}&lon=${place.lon}&days=${days}`;
  const response = await fetch(`${BASE_URL}/forecast?${query}`);

  if (!response.ok) {
    throw new Error("Failed to load forecast");
  }

  return response.json();
}
'''
TYPES = '''
export interface Place {
  name: string;
  lat: number;
  lon: number;
}

export interface DayForecast {
  weekday: string;
  icon: string;
  summary: string;
  high: number;
  low: number;
}
'''
UNITS = '''
export type Unit = "celsius" | "fahrenheit";

export function toFahrenheit(celsius: number): number {
  return celsius * 1.8 + 32;
}

export function formatTemperature(value: number, unit: Unit = "celsius"): string {
  const degrees = unit === "celsius" ? value : toFahrenheit(value);
  return `${Math.round(degrees)}°`;
}
'''
THEME = '''
:root {
  --sky-top: #4f8cff;
  --sky-bottom: #a7d8ff;
  --card-radius: 16px;
  --text: #10223d;
}

.card {
  border-radius: var(--card-radius);
  padding: 16px;
  background: rgba(255, 255, 255, 0.72);
}

.card--selected {
  background: #ffffff;
}
'''


def component(name, body):
    return f"export function {name}() {{\n  return (\n    {body}\n  );\n}}"


def fn(name, args, *lines):
    return f"export function {name}({args}) {{\n" + "\n".join("  " + x for x in lines) + "\n}"


def build(path, end):
    r = Repo(path, "Aurora Weather", end, 72, 8)
    c = r.commit

    r.write("README.md", "# Aurora Weather\n\nA calm weather app with a seven day forecast.")
    r.write("package.json", '{\n  "name": "aurora-weather",\n  "version": "0.1.0",\n  "scripts": {\n    "dev": "vite",\n    "test": "vitest"\n  }\n}')
    c("mia", "Initial commit")
    r.write("src/api/types.ts", TYPES)
    r.write("src/api/weather.ts", WEATHER)
    c("mia", "feat: load forecast from the weather API")
    r.write("src/utils/units.ts", UNITS)
    c("theo", "feat: temperature units")

    r.go("main")
    r.branch("feature/forecast-cards")
    r.write("src/components/ForecastCard.tsx", CARD)
    c("theo", "feat: forecast card")
    r.write("src/styles/theme.css", THEME)
    c("hana", "style: sky gradient and rounded cards")
    r.write("src/components/WeekStrip.tsx", component("WeekStrip", '<section className="week" />'))
    c("theo", "feat: scrollable week strip")

    r.go("main")
    r.write(".github/workflows/ci.yml", "name: CI\non: [push]\njobs:\n  test:\n    runs-on: ubuntu-latest\n    steps:\n      - uses: actions/checkout@v4\n      - run: npm ci && npm test")
    c("owen", "ci: run tests on every push")
    r.merge("mia", "feature/forecast-cards", delete=True)
    r.tag("v1.0.0", "First public release")

    r.branch("feature/city-search")
    r.write("src/api/places.ts", fn("searchPlaces", "query: string", "return fetch(`/places?q=${encodeURIComponent(query)}`);"))
    c("priya", "feat: search places by name")
    r.write("src/components/SearchBox.tsx", component("SearchBox", '<input type="search" placeholder="Find a city" />'))
    c("priya", "feat: search box with suggestions")
    r.add("src/api/places.ts", fn("rememberPlace", "name: string", 'localStorage.setItem("last-place", name);'))
    c("priya", "feat: remember the last selected city")

    r.go("main")
    r.write("src/legacy/oldMap.ts", fn("renderOldMap", "container: HTMLElement", 'container.textContent = "Map is not available";'))
    c("lucas", "feat: static map placeholder")
    r.write("tests/units.test.ts", 'import { expect, test } from "vitest";\nimport { toFahrenheit } from "../src/utils/units";\n\ntest("water boils at 212F", () => {\n  expect(toFahrenheit(100)).toBe(212);\n});')
    c("owen", "test: cover unit conversion")

    r.branch("experiment/wear-os")
    r.write("wear/tile.ts", fn("renderTile", "temperature: number", "return `${temperature}°`;"))
    c("lucas", "feat: tile for watches")
    r.write("wear/complication.ts", fn("shortText", "value: number", "return `${Math.round(value)}°`;"))
    c("lucas", "feat: watch face complication")
    r.add("wear/tile.ts", fn("refreshInterval", "", "return 30 * 60 * 1000;"))
    c("lucas", "perf: refresh the tile twice an hour")

    r.go("main")
    r.merge("theo", "feature/city-search", delete=True)
    r.write("docs/CHANGELOG.md", "# Changelog\n\n## 1.1.0\n\n- Search for any city\n- Remember the last selected city\n\n## 1.0.0\n\n- First public release")
    c("mia", "docs: start the changelog")
    r.tag("v1.1.0", "City search")

    r.branch("feature/offline-mode")
    r.write("src/cache/store.ts", fn("saveForecast", "key: string, data: unknown", "localStorage.setItem(key, JSON.stringify(data));"))
    c("priya", "feat: cache the last forecast")
    r.add("src/cache/store.ts", fn("loadForecast", "key: string", 'return JSON.parse(localStorage.getItem(key) ?? "null");'))
    c("priya", "feat: read the forecast without network")

    r.go("main")
    r.branch("fix/night-icons")
    r.write("src/utils/icons.ts", fn("iconFor", "code: number, isNight: boolean", 'const time = isNight ? "night" : "day";', "return `${code}-${time}`;"))
    c("hana", "fix: show the moon instead of the sun at night")
    r.go("main")
    r.write("src/components/HourlyChart.tsx", component("HourlyChart", '<svg className="hourly" viewBox="0 0 240 80" />'))
    c("theo", "feat: hourly chart")
    r.merge("mia", "fix/night-icons", delete=True)

    r.go("feature/offline-mode")
    r.write("src/components/OfflineBanner.tsx", component("OfflineBanner", '<p className="banner">You are offline</p>'))
    c("priya", "feat: offline banner")
    r.write("tests/store.test.ts", 'import { test } from "vitest";\n\ntest.todo("keeps the last forecast");')
    c("owen", "test: cache store")

    r.go("main")
    r.branch("feature/alerts")
    r.write("src/api/alerts.ts", fn("fetchAlerts", "region: string", "return fetch(`/alerts/${region}`);"))
    c("lucas", "feat: severe weather alerts")
    r.write("src/components/AlertBadge.tsx", component("AlertBadge", '<span className="badge">!</span>'))
    c("hana", "feat: alert badge in the header")
    r.branch("feature/push-alerts")
    r.write("src/push/register.ts", fn("registerPush", "", "return navigator.serviceWorker.ready;"))
    c("lucas", "feat: register push notifications")
    r.write("src/push/quietHours.ts", fn("isQuiet", "hour: number", "return hour >= 22 || hour < 7;"))
    c("lucas", "feat: quiet hours")
    r.go("main")
    r.write("src/utils/time.ts", fn("toLocalHour", "utc: Date, offset: number", "return (utc.getUTCHours() + offset + 24) % 24;"))
    c("theo", "refactor: move time helpers to utils")
    r.merge("mia", "feature/alerts", delete=True)
    r.tag("v2.0.0", "Alerts and hourly chart")

    r.branch("release/2.0")
    r.sub("package.json", "0.1.0", "2.0.1")
    c("mia", "chore: release 2.0.1")
    r.tag("v2.0.1", "Hotfix")

    r.go("main")
    r.merge("priya", "feature/offline-mode", delete=True)
    r.branch("feature/widgets")
    r.write("widgets/small.ts", fn("SmallWidget", "temperature: number", "return `Now ${temperature}°`;"))
    c("zoe", "feat: small home screen widget")
    r.write("widgets/wide.ts", fn("WideWidget", "days: string[]", 'return days.join(" · ");'))
    c("zoe", "feat: wide widget with five days")

    r.go("main")
    r.branch("fix/timezone-offset")
    r.sub("src/utils/time.ts", "(utc.getUTCHours() + offset + 24) % 24", "(utc.getUTCHours() + Math.floor(offset) + 24) % 24")
    c("theo", "fix: wrong hour in half-hour time zones")
    r.go("main")
    r.write("src/components/SunArc.tsx", component("SunArc", '<svg className="sun-arc" viewBox="0 0 200 100" />'))
    c("hana", "feat: sunrise and sunset arc")
    r.merge("mia", "fix/timezone-offset")
    r.go("feature/widgets")
    r.write("widgets/theme.ts", fn("widgetColors", "isDark: boolean", 'return isDark ? ["#0f172a", "#e2e8f0"] : ["#ffffff", "#10223d"];'))
    c("zoe", "feat: dark theme for widgets")

    r.go("main")
    r.branch("feature/air-quality")
    r.write("src/api/airQuality.ts", fn("fetchAirQuality", "lat: number, lon: number", "return fetch(`/air?lat=${lat}&lon=${lon}`);"))
    c("owen", "feat: load the air quality index")
    r.write("src/components/AirQualityRing.tsx", component("AirQualityRing", '<svg className="ring" viewBox="0 0 64 64" />'))
    c("hana", "feat: air quality ring")
    r.go("main")
    r.write("src/i18n/en.json", '{\n  "today": "Today",\n  "tomorrow": "Tomorrow",\n  "humidity": "Humidity"\n}')
    c("priya", "feat: move strings to translation files")
    r.merge("theo", "feature/air-quality", delete=True)
    r.branch("feature/translations")
    for lang, name, words in (("de", "German", ("Heute", "Morgen", "Luftfeuchte")), ("fr", "French", ("Aujourd'hui", "Demain", "Humidité")), ("ja", "Japanese", ("今日", "明日", "湿度"))):
        r.write(f"src/i18n/{lang}.json", '{\n  "today": "%s",\n  "tomorrow": "%s",\n  "humidity": "%s"\n}' % words)
        c("hana" if lang == "ja" else "priya", f"i18n: add {name}")
    r.go("main")
    r.write("src/components/Settings.tsx", component("Settings", '<form className="settings" />'))
    c("theo", "feat: settings screen")
    r.tag("v2.1.0", "Air quality")

    # --- текущая ветка ---
    r.branch("feature/radar-map")
    r.write("src/map/tiles.ts", fn("tileUrl", "x: number, y: number, zoom: number", "return `/radar/${zoom}/${x}/${y}.png`;"))
    c("mia", "feat: load radar tiles")
    r.write("src/map/RadarMap.tsx", component("RadarMap", '<div className="radar" />'))
    c("mia", "feat: radar map screen")
    r.go("main")
    r.write("src/utils/retry.ts", fn("backoff", "attempt: number", "return Math.min(1000 * 2 ** attempt, 30000);"))
    c("owen", "fix: retry failed requests with backoff")
    r.go("feature/radar-map")
    r.write("src/map/timeline.ts", fn("frames", "hours: number", "return Array.from({ length: hours * 6 }, (_, i) => i * 10);"))
    c("lucas", "feat: timeline with ten minute frames")
    r.merge("mia", "main", "Merge branch 'main' into feature/radar-map")
    r.write("src/map/legend.ts", 'export const legend = [\n  { color: "#9be7ff", label: "Light rain" },\n  { color: "#2f7bff", label: "Rain" },\n  { color: "#7a3cff", label: "Storm" },\n];')
    c("hana", "feat: legend for rain intensity")
    radar_remote = r.git("rev-parse", "HEAD")

    r.go("main")
    r.write("src/components/ShareButton.tsx", component("ShareButton", '<button type="button">Share</button>'))
    c("zoe", "feat: share the forecast as an image")
    main_local = r.git("rev-parse", "HEAD")
    r.write("src/i18n/es.json", '{\n  "today": "Hoy",\n  "tomorrow": "Mañana",\n  "humidity": "Humedad"\n}')
    c("priya", "i18n: add Spanish")
    r.remote("aurora/aurora-weather")
    r.pushed("main")
    r.git("reset", "-q", "--hard", main_local)

    r.go("feature/radar-map")
    r.sub("src/map/timeline.ts", "hours * 6", "hours * FRAMES_PER_HOUR")
    r.write("src/map/timeline.ts", "const FRAMES_PER_HOUR = 6;\n\n" + (r.path / "src/map/timeline.ts").read_text(encoding="utf-8"))
    r.add("src/map/timeline.ts", fn("nextFrame", "current: number, total: number", "return (current + 1) % total;"))
    r.sub("src/map/RadarMap.tsx", '<div className="radar" />', '<div className="radar">\n      <button type="button" className="radar__play">Play</button>\n    </div>')
    r.add("src/styles/theme.css", ".radar__play {\n  border-radius: 999px;\n  padding: 8px 20px;\n}")
    r.write("tests/timeline.test.ts", 'import { expect, test } from "vitest";\nimport { nextFrame } from "../src/map/timeline";\n\ntest("starts again after the last frame", () => {\n  expect(nextFrame(5, 6)).toBe(0);\n});')
    c("mia", "feat: play radar animation\n\nThe timeline moves by one frame and starts again after the last one.\nThe play button is placed under the map, so it does not cover the rain.\n\nCo-authored-by: Hana Sato <hana.sato@example.com>")
    r.write("src/map/cache.ts", fn("trimTiles", "tiles: Map<string, Blob>, limit: number", "for (const key of tiles.keys()) {", "  if (tiles.size <= limit) break;", "  tiles.delete(key);", "}"))
    c("mia", "perf: smaller radar cache")

    for b in ("feature/widgets", "release/2.0", "feature/translations", "experiment/wear-os", "feature/push-alerts", "fix/timezone-offset"):
        r.pushed(b)
    r.pushed("feature/radar-map", radar_remote)
    r.default()
    for b in ("experiment/wear-os", "feature/push-alerts", "feature/translations"):
        r.git("branch", "-q", "-D", b)

    # --- два stash ---
    r.sub("src/styles/theme.css", "--card-radius: 16px;", "--card-radius: 24px;")
    r.stash("Try larger card corners")
    r.write("src/map/lightning.ts", fn("strikeColor", "age: number", 'return age < 5 ? "#fff7b0" : "#ffb347";'))
    r.stash("Lightning strikes, not finished", untracked=True)

    # --- незакоммиченное: часть в staged, ForecastCard.tsx сразу в обоих списках ---
    r.sub("src/components/ForecastCard.tsx", "  selected?: boolean;\n", "  selected?: boolean;\n  onSelect?: (day: DayForecast) => void;\n")
    r.sub("src/components/ForecastCard.tsx", "{ day, selected }: Props", "{ day, selected, onSelect }: Props")
    r.sub("src/styles/theme.css", "  --text: #10223d;", "  --text: #10223d;\n  --rain: #2f7bff;\n  --storm: #7a3cff;")
    r.write("src/assets/icons/storm.svg", '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24">\n  <path d="M13 2 5 14h6l-1 8 9-13h-6z" fill="#7a3cff" />\n</svg>')
    r.git("add", "-A")
    r.sub("src/components/ForecastCard.tsx", '<article className={selected ? "card card--selected" : "card"}>',
          '<article\n      className={selected ? "card card--selected" : "card"}\n      onClick={() => onSelect?.(day)}\n    >')
    r.sub("src/components/ForecastCard.tsx", '      <p className="card__low">{formatTemperature(day.low)}</p>\n',
          '      <p className="card__low">{formatTemperature(day.low)}</p>\n      <WindCompass speed={day.wind.speed} direction={day.wind.direction} />\n')
    r.sub("src/components/ForecastCard.tsx", 'import type { DayForecast } from "../api/types";', 'import type { DayForecast } from "../api/types";\nimport { WindCompass } from "./WindCompass";')
    r.sub("src/api/types.ts", "  low: number;\n", "  low: number;\n  wind: Wind;\n")
    r.add("src/api/types.ts", "export interface Wind {\n  speed: number;\n  direction: number;\n}")
    r.sub("src/api/weather.ts", 'throw new Error("Failed to load forecast");', "throw new Error(`Failed to load forecast: ${response.status}`);")
    r.sub("src/api/weather.ts", "&days=${days}`", "&days=${days}&wind=true`")
    r.sub("docs/CHANGELOG.md", "## 1.1.0", "## Unreleased\n\n- Radar map with animation\n- Wind direction on forecast cards\n\n## 1.1.0")
    (r.path / "src/legacy/oldMap.ts").unlink()
    r.write("src/components/WindCompass.tsx", '''
interface Props {
  speed: number;
  direction: number;
}

export function WindCompass({ speed, direction }: Props) {
  return (
    <div className="wind">
      <span style={{ transform: `rotate(${direction}deg)` }}>↑</span>
      {Math.round(speed)} m/s
    </div>
  );
}
''')
    return r
