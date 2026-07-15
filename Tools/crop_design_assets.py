#!/usr/bin/env python3
from __future__ import annotations

import shutil
from pathlib import Path

from PIL import Image


PROJECT_ROOT = Path(__file__).resolve().parents[1]
RESOURCE_ROOT = PROJECT_ROOT / "Assets" / "Resources"
ROUGH_ROOT = RESOURCE_ROOT / "DesignCuts"
SCREEN_ROOT = RESOURCE_ROOT / "DesignCuts2"
ART_ROOT = RESOURCE_ROOT / "ArtCuts"


def ensure_parent(path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)


def crop(source: Path, box: tuple[int, int, int, int], target: Path) -> None:
    ensure_parent(target)
    with Image.open(source) as image:
        image.crop(box).save(target)


def copy_image(source: Path, target: Path) -> None:
    ensure_parent(target)
    shutil.copy2(source, target)


def trim_screen(source: Path, target: Path) -> None:
    with Image.open(source) as image:
        width, height = image.size

    if (width, height) == (456, 956):
        box = (20, 35, 436, 955)
    elif width in (390, 408) and height in (410, 430):
        x_margin = 10 if width == 390 else 12
        y_top = 18 if height == 410 else 20
        box = (x_margin, y_top, width - x_margin, height)
    elif (width, height) == (308, 410):
        box = (0, 0, width, height)
    elif (width, height) == (490, 382):
        box = (8, 20, width - 8, height)
    elif (width, height) == (490, 410):
        box = (8, 20, width - 8, height)
    else:
        copy_image(source, target)
        return

    crop(source, box, target)


def build_screen_cuts() -> int:
    count = 0
    for source in ROUGH_ROOT.rglob("*.png"):
        relative = source.relative_to(ROUGH_ROOT)
        target = SCREEN_ROOT / relative
        trim_screen(source, target)
        count += 1
    return count


def build_art_cuts() -> int:
    specs: list[tuple[str, Path, tuple[int, int, int, int]]] = []

    home = ROUGH_ROOT / "Portrait" / "home_ref.png"
    mode = ROUGH_ROOT / "Portrait" / "mode_ref.png"
    cue = ROUGH_ROOT / "Portrait" / "cue_ref.png"
    game = ROUGH_ROOT / "Landscape" / "game_ref.png"
    pause = ROUGH_ROOT / "Landscape" / "pause_ref.png"
    settings = ROUGH_ROOT / "Landscape" / "settings_ref.png"
    rules = ROUGH_ROOT / "Landscape" / "rules_ref.png"

    specs.extend(
        [
            ("Home/top_header.png", home, (20, 35, 436, 136)),
            ("Home/start_button.png", home, (82, 697, 374, 771)),
            ("Home/bottom_nav.png", home, (20, 807, 436, 930)),
            ("Home/shortcut_daily.png", home, (28, 336, 116, 426)),
            ("Home/shortcut_achievement.png", home, (28, 455, 116, 540)),
            ("Home/shortcut_signin.png", home, (28, 570, 116, 660)),
            ("Home/settings_gear.png", home, (410, 124, 456, 178)),
            ("Mode/card_practice.png", mode, (45, 167, 412, 292)),
            ("Mode/card_classic8.png", mode, (45, 311, 412, 435)),
            ("Mode/card_nineball.png", mode, (45, 454, 412, 579)),
            ("Mode/card_challenge.png", mode, (45, 598, 412, 723)),
            ("Mode/card_local.png", mode, (45, 742, 412, 867)),
            ("Cues/top_tabs.png", cue, (20, 112, 436, 169)),
            ("Cues/card_wood.png", cue, (20, 181, 436, 302)),
            ("Cues/card_obsidian.png", cue, (20, 313, 436, 425)),
            ("Cues/card_star.png", cue, (20, 437, 436, 549)),
            ("Cues/card_flame.png", cue, (20, 562, 436, 674)),
            ("Cues/card_jade.png", cue, (20, 686, 436, 798)),
            ("Cues/bottom_tabs.png", cue, (20, 807, 436, 930)),
            ("Game/top_hud.png", game, (0, 0, 1672, 138)),
            ("Game/table_area.png", game, (48, 136, 1539, 846)),
            ("Game/spin_panel.png", game, (0, 676, 548, 941)),
            ("Game/power_meter.png", game, (1561, 216, 1663, 660)),
            ("Game/shot_button.png", game, (1435, 688, 1672, 941)),
            ("Game/pause_button.png", game, (18, 20, 114, 118)),
            ("Game/rules_button.png", game, (1563, 20, 1650, 122)),
            ("Modal/pause_panel.png", pause, (146, 12, 320, 296)),
            ("Modal/settings_panel.png", settings, (84, 8, 365, 309)),
            ("Modal/rules_panel.png", rules, (47, 7, 427, 343)),
        ]
    )

    for relative_target, source, box in specs:
        crop(source, box, ART_ROOT / relative_target)

    return len(specs)


def main() -> None:
    screen_count = build_screen_cuts()
    art_count = build_art_cuts()
    print(f"Generated {screen_count} screen cuts into {SCREEN_ROOT}")
    print(f"Generated {art_count} art cuts into {ART_ROOT}")


if __name__ == "__main__":
    main()
