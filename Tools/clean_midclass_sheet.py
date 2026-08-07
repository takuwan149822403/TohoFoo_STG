#!/usr/bin/env python3
"""Remove disconnected neighboring fragments from the six runtime sprite cells."""

from __future__ import annotations

from collections import deque
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
SHEET = ROOT / "Assets/Materials/Emenys_Mid_Class_Clean.png"


def keep_largest_component(image: Image.Image, box: tuple[int, int, int, int]) -> None:
    left, top, right, bottom = box
    pixels = image.load()
    visited: set[tuple[int, int]] = set()
    components: list[list[tuple[int, int]]] = []

    for start_y in range(top, bottom):
        for start_x in range(left, right):
            start = (start_x, start_y)
            if start in visited or pixels[start_x, start_y][3] <= 16:
                continue
            queue = deque([start])
            visited.add(start)
            component: list[tuple[int, int]] = []
            while queue:
                x, y = queue.popleft()
                component.append((x, y))
                for offset_y in (-1, 0, 1):
                    for offset_x in (-1, 0, 1):
                        next_x = x + offset_x
                        next_y = y + offset_y
                        next_point = (next_x, next_y)
                        if (
                            left <= next_x < right
                            and top <= next_y < bottom
                            and next_point not in visited
                            and pixels[next_x, next_y][3] > 16
                        ):
                            visited.add(next_point)
                            queue.append(next_point)
            components.append(component)

    if not components:
        raise ValueError(f"No sprite component found in {box}")

    largest = max(components, key=len)
    keep = set(largest)
    for component in components:
        if component is largest:
            continue
        for x, y in component:
            red, green, blue, _ = pixels[x, y]
            pixels[x, y] = (red, green, blue, 0)


def main() -> None:
    image = Image.open(SHEET).convert("RGBA")
    row_edges = [round(index * image.height / 3) for index in range(4)]
    frame_edges = [(0, 300), (300, 540)]
    for row in range(3):
        for left, right in frame_edges:
            keep_largest_component(image, (left, row_edges[row], right, row_edges[row + 1]))
    image.save(SHEET)


if __name__ == "__main__":
    main()
