#!/usr/bin/env python3
"""Extract alpha-matted dialogue portraits without rectangular edge bleed."""

from __future__ import annotations

from collections import deque
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[1]


def remove_green_edge_fringe(image: Image.Image) -> Image.Image:
    pixels = image.load()
    width, height = image.size
    original_alpha = image.getchannel("A")
    alpha = original_alpha.load()
    changes: list[tuple[int, int, tuple[int, int, int, int]]] = []

    for y in range(height):
        for x in range(width):
            red, green, blue, opacity = pixels[x, y]
            if opacity == 0 or green <= max(red, blue) + 10:
                continue

            touches_transparency = False
            for offset_y in (-1, 0, 1):
                for offset_x in (-1, 0, 1):
                    neighbor_x = x + offset_x
                    neighbor_y = y + offset_y
                    if (
                        0 <= neighbor_x < width
                        and 0 <= neighbor_y < height
                        and alpha[neighbor_x, neighbor_y] == 0
                    ):
                        touches_transparency = True
                        break
                if touches_transparency:
                    break

            if touches_transparency:
                dominance = green - max(red, blue)
                next_opacity = max(0, opacity - dominance * 5)
                next_green = min(green, max(red, blue))
                changes.append((x, y, (red, next_green, blue, next_opacity)))

    for x, y, value in changes:
        pixels[x, y] = value
    return image


def trim_and_save(sheet: Image.Image, box: tuple[int, int, int, int], output: Path) -> None:
    portrait = remove_green_edge_fringe(sheet.crop(box))
    alpha_bounds = portrait.getchannel("A").getbbox()
    if alpha_bounds is None:
        raise ValueError(f"No visible pixels found for {output}")

    left, top, right, bottom = alpha_bounds
    padding = 8
    left = max(0, left - padding)
    top = max(0, top - padding)
    right = min(portrait.width, right + padding)
    bottom = min(portrait.height, bottom + padding)
    portrait.crop((left, top, right, bottom)).save(output)


def extract_grid(
    sheet_path: Path,
    destination: Path,
    names: list[str],
    columns: int,
    rows: int,
    inset: int = 2,
) -> None:
    sheet = Image.open(sheet_path).convert("RGBA")
    cell_width = sheet.width / columns
    cell_height = sheet.height / rows
    for index, name in enumerate(names):
        column = index % columns
        row = index // columns
        box = (
            round(column * cell_width) + inset,
            round(row * cell_height) + inset,
            round((column + 1) * cell_width) - inset,
            round((row + 1) * cell_height) - inset,
        )
        trim_and_save(sheet, box, destination / name)


def find_large_component_boxes(sheet: Image.Image, minimum_area: int) -> list[tuple[int, int, int, int]]:
    alpha = sheet.getchannel("A")
    pixels = alpha.load()
    width, height = sheet.size
    visited: set[tuple[int, int]] = set()
    boxes: list[tuple[int, int, int, int]] = []

    for start_y in range(height):
        for start_x in range(width):
            start = (start_x, start_y)
            if start in visited or pixels[start_x, start_y] <= 16:
                continue

            queue = deque([start])
            visited.add(start)
            area = 0
            min_x = max_x = start_x
            min_y = max_y = start_y
            while queue:
                x, y = queue.popleft()
                area += 1
                min_x = min(min_x, x)
                max_x = max(max_x, x)
                min_y = min(min_y, y)
                max_y = max(max_y, y)
                for offset_y in (-1, 0, 1):
                    for offset_x in (-1, 0, 1):
                        next_x = x + offset_x
                        next_y = y + offset_y
                        next_point = (next_x, next_y)
                        if (
                            0 <= next_x < width
                            and 0 <= next_y < height
                            and next_point not in visited
                            and pixels[next_x, next_y] > 16
                        ):
                            visited.add(next_point)
                            queue.append(next_point)

            if area >= minimum_area:
                boxes.append((min_x, min_y, max_x + 1, max_y + 1))

    return sorted(boxes, key=lambda box: box[0])


def main() -> None:
    dialog_root = ROOT / "Assets/Sprites/Dialog"

    boss_a_sheet = Image.open("/tmp/BossA_Dialog_Transparent.png").convert("RGBA")
    boss_a_names = [
        "boss_a_new_neutral.png",
        "boss_a_new_smile.png",
        "boss_a_new_surprised.png",
        "boss_a_new_angry.png",
        "boss_a_new_defeated.png",
    ]
    boss_a_boxes = find_large_component_boxes(boss_a_sheet, minimum_area=20_000)
    if len(boss_a_boxes) != len(boss_a_names):
        raise ValueError(f"Expected five BossA portraits, found {len(boss_a_boxes)}")
    for box, name in zip(boss_a_boxes, boss_a_names):
        left, top, right, bottom = box
        trim_and_save(
            boss_a_sheet,
            (
                max(0, left - 12),
                max(0, top - 24),
                min(boss_a_sheet.width, right + 12),
                min(boss_a_sheet.height, bottom + 12),
            ),
            dialog_root / "BossA" / name,
        )
    extract_grid(
        Path("/tmp/BossB_Dialog_Transparent.png"),
        dialog_root / "BossB",
        [
            "boss_b_dialog_neutral.png",
            "boss_b_dialog_angry.png",
            "boss_b_dialog_surprised.png",
            "boss_b_dialog_smug.png",
            "boss_b_dialog_smile.png",
            "boss_b_dialog_defeated.png",
        ],
        3,
        2,
        inset=14,
    )
    extract_grid(
        Path("/tmp/BossC_Dialog_Transparent.png"),
        dialog_root / "BossC",
        [
            "boss_c_dialog_neutral.png",
            "boss_c_dialog_angry.png",
            "boss_c_dialog_surprised.png",
            "boss_c_dialog_smug.png",
            "boss_c_dialog_smile.png",
            "boss_c_dialog_defeated.png",
        ],
        3,
        2,
        inset=4,
    )

    boss_e_sheet = Image.open("/tmp/BossE_Dialog_Transparent.png").convert("RGBA")
    boss_e_names = [
        "boss_e_dialog_neutral.png",
        "boss_e_dialog_angry.png",
        "boss_e_dialog_surprised.png",
        "boss_e_dialog_smug.png",
        "boss_e_dialog_smile.png",
        "boss_e_dialog_defeated.png",
    ]
    boss_e_boxes = find_large_component_boxes(boss_e_sheet, minimum_area=50_000)
    if len(boss_e_boxes) != len(boss_e_names):
        raise ValueError(f"Expected six BossE portraits, found {len(boss_e_boxes)}")
    for box, name in zip(boss_e_boxes, boss_e_names):
        left, top, right, bottom = box
        trim_and_save(
            boss_e_sheet,
            (
                max(0, left - 8),
                max(0, top - 18),
                min(boss_e_sheet.width, right + 8),
                min(boss_e_sheet.height, bottom + 8),
            ),
            dialog_root / "BossE" / name,
        )


if __name__ == "__main__":
    main()
