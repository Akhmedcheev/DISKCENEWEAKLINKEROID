# One-off: scan XAML for Button / ToggleButton opening tags. Run from repo root:
# python docs/_inventory_buttons.py

import csv
import re
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def line_at(text: str, pos: int) -> int:
    return text.count("\n", 0, pos) + 1


def iter_button_opens(text: str):
    """Yield (tag_name, attrs_dict, line_number) for each opening Button/ToggleButton tag."""
    for m in re.finditer(r"<(Button|ToggleButton)\b", text):
        tag = m.group(1)
        start = m.start()
        k = m.end()
        in_q = None
        n = len(text)
        while k < n:
            c = text[k]
            if in_q:
                if c == in_q:
                    in_q = None
                k += 1
                continue
            if c in "\"'":
                in_q = c
                k += 1
                continue
            if c == ">":
                segment = text[m.end() : k]
                attrs = dict(re.findall(r"([\w:.]+)\s*=\s*\"([^\"]*)\"", segment))
                yield tag, attrs, line_at(text, start)
                break
            k += 1


def normalize_style(style_val: str) -> str:
    if not style_val.strip():
        return "(не указан — implicit/default)"
    m = re.search(r"\{\s*StaticResource\s+([^}]+)\}", style_val)
    if m:
        return m.group(1).strip()
    m = re.search(r"\{\s*DynamicResource\s+([^}]+)\}", style_val)
    if m:
        return f"(Dynamic) {m.group(1).strip()}"
    return style_val.strip()


def suggest_tier(style: str, tag: str, name: str, relpath: str) -> str:
    s = style.lower()
    n = (name or "").lower()
    p = relpath.lower()

    if tag == "ToggleButton":
        if "segmented" in s or "togg" in s or "flat" in s or "nav" in s:
            return "Tier2 (toggle/segmented)"
        return "Tier2 (toggle) — уточнить"

    if "fire" in s or "gamecompact" in s or "gamebutton" in s:
        return "Tier0 (gameplay)"
    if "warningbutton" in s.replace(" ", "").lower() or s == "WarningButton":
        return "Tier1 (главный CTA сессии/шоу)"
    if "ghostbuttonbroadcastready" in s.replace(" ", "").lower() or s == "GhostButtonBroadcastReady":
        return "Tier1 (пульт Ready)"
    if s in ("AccentButton", "PurpleButton", "RedButton", "SuccessButton"):
        return "Tier1 (сильный акцент) / опасность по смыслу для Red"
    if s in ("GhostButton", "ObsidianCoreSecondaryButton", "PillButtonCompact", "PillButton"):
        return "Tier2 (workflow / secondary)"
    if "danger" in s.lower():
        return "Tier2 (опасное вторичное)"
    if s in ("FlatButton", "WindowControlButton", "WindowCloseButton"):
        return "Tier3 (chrome / утилиты)"
    if "toolspanelselftest" in s.replace(" ", "").lower():
        return "Tier2 (настройки / диагностика)"
    if "chromacolor" in s.lower() or "sidebar" in s.lower():
        return "Tier2–3 (спец. контрол)"
    if "emergency" in p or "menurow" in s.lower():
        return "Tier2 (меню / сервис)"
    if "(не указан" in style:
        if "operatorpanel" in p:
            return "Tier2–3 (implicit OperatorPanel — задать явный стиль)"
        if "sidepanel" in p:
            return "Tier3 (implicit + часто FlatButton в коде — проверить)"
        return "Tier2–3 (implicit — задать явный стиль)"
    return "— уточнить по экрану"


def main():
    rows = []
    for path in sorted(ROOT.rglob("*.xaml")):
        rel = path.relative_to(ROOT)
        parts = set(rel.parts)
        if "obj" in parts or "bin" in parts:
            continue
        try:
            text = path.read_text(encoding="utf-8")
        except OSError:
            continue
        for tag, attrs, line in iter_button_opens(text):
            name = attrs.get("x:Name") or attrs.get("Name") or ""
            style = normalize_style(attrs.get("Style", ""))
            click = attrs.get("Click", "")
            rel_s = str(rel).replace("\\", "/")
            tier = suggest_tier(style, tag, name, rel_s)
            rows.append(
                {
                    "file": rel_s,
                    "line": line,
                    "type": tag,
                    "x:Name": name,
                    "Style": style,
                    "Click": click,
                    "proposed_tier": tier,
                }
            )

    out_md = ROOT / "docs" / "BUTTON_INVENTORY_XAML.md"
    out_csv = ROOT / "docs" / "BUTTON_INVENTORY_XAML.csv"

    with out_csv.open("w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(
            f,
            fieldnames=["file", "line", "type", "x:Name", "Style", "Click", "proposed_tier"],
        )
        w.writeheader()
        w.writerows(rows)

    by_style = Counter(r["Style"] for r in rows)
    by_file = Counter(r["file"] for r in rows)
    n_btn = sum(1 for r in rows if r["type"] == "Button")
    n_tgl = sum(1 for r in rows if r["type"] == "ToggleButton")
    implicit = by_style.get("(не указан — implicit/default)", 0)

    def top_lines(title: str, items: list[tuple[str, int]], limit: int = 18) -> list[str]:
        out = [f"### {title}", ""]
        out.append("| Значение | Кол-во |")
        out.append("|----------|--------|")
        for k, v in items[:limit]:
            esc = str(k).replace("|", "\\|")
            out.append(f"| {esc} | {v} |")
        if len(items) > limit:
            out.append(f"| … | *(ещё {len(items) - limit})* |")
        out.append("")
        return out

    lines = [
        "# Инвентаризация Button / ToggleButton в XAML",
        "",
        f"Автоматически собрано: **{len(rows)}** открывающих тегов (`Button` / `ToggleButton`) в `*.xaml` (без `bin/` и `obj/`).",
        f"Из них: **{n_btn}** `Button`, **{n_tgl}** `ToggleButton`. Без явного `Style`: **{implicit}** строк.",
        "",
        "**Важно:** в число входят теги внутри `ControlTemplate` и вложенных `ResourceDictionary` (кнопки шаблонов стилей), не только «живые» кнопки на экране.",
        "",
        "Колонка **proposed_tier** — черновая привязка к модели из [BUTTON_REDESIGN_RESEARCH.md](BUTTON_REDESIGN_RESEARCH.md); строки с «уточнить» нужно разобрать вручную по контексту экрана.",
        "",
        "Также доступен машиночитаемый файл: [BUTTON_INVENTORY_XAML.csv](BUTTON_INVENTORY_XAML.csv).",
        "",
        "Повторная генерация: `python docs/_inventory_buttons.py` из корня репозитория.",
        "",
        "## Сводка по стилям (топ)",
        "",
    ]
    lines.extend(top_lines("Style", by_style.most_common()))
    lines.extend(top_lines("Файл", by_file.most_common()))
    lines.extend(
        [
            "## Полная таблица",
            "",
            "| Файл | Строка | Тип | x:Name | Style | proposed_tier |",
            "|------|--------|-----|--------|-------|---------------|",
        ]
    )
    for r in rows:
        def esc(x):
            return str(x).replace("|", "\\|").replace("\n", " ")

        lines.append(
            f"| `{esc(r['file'])}` | {r['line']} | {r['type']} | `{esc(r['x:Name'])}` | {esc(r['Style'])} | {esc(r['proposed_tier'])} |"
        )

    out_md.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"Wrote {out_md} and {out_csv}, rows={len(rows)}")


if __name__ == "__main__":
    main()
