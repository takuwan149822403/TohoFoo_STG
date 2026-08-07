#!/usr/bin/env python3
"""Synchronize road-wave records in StageXX.bytes from StageDefinitionXX.asset.

The road section uses fixed-size records, so this tool can update it without
re-serializing spell-card strings or Unity object references.  It also writes
the trailing PBH1 behavior extension introduced by StageBinaryCodec.
"""

from __future__ import annotations

import argparse
import struct
from dataclasses import dataclass, field
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
ROAD_RECORD = struct.Struct(">HQiiHHH")
PBH_MAGIC = b"PBH1"
DIF_MAGIC = b"DIF1"


@dataclass
class Enemy:
    enemy_id: int = 0
    spawn_interval_frames: int = 0
    spawn_x: float = 0.0
    spawn_y: float = 0.0
    move_direction: int = 0
    bullet_prefab_id: int = 0
    normal_bullet_method_id: int = 0


@dataclass
class Wave:
    number: int
    enemies: list[Enemy] = field(default_factory=list)


@dataclass
class PatternBehavior:
    override_lifetime: bool = False
    lifetime_seconds: float = 8.0


@dataclass
class StageAsset:
    number: int
    total_wave_count: int
    mid_boss_enabled: bool
    mid_boss_wave: int
    mid_boss_patterns: list[PatternBehavior]
    boss_patterns: list[PatternBehavior]
    waves: list[Wave]


def value_after_colon(line: str) -> str:
    return line.split(":", 1)[1].strip()


def parse_patterns(lines: list[str]) -> tuple[list[PatternBehavior], list[PatternBehavior]]:
    section: str | None = None
    result = {"mid": [], "boss": []}
    current: PatternBehavior | None = None

    for line in lines:
        if line == "    midBoss:":
            section = "mid"
            current = None
        elif line == "    boss:":
            section = "boss"
            current = None
        elif line == "    waves:":
            break
        elif section is not None and line.startswith("      - bulletPatternId:"):
            current = PatternBehavior()
            result[section].append(current)
        elif current is not None and line.startswith("        overrideBulletLifetime:"):
            current.override_lifetime = value_after_colon(line) not in {"0", "false", "False"}
        elif current is not None and line.startswith("        bulletLifetimeSeconds:"):
            current.lifetime_seconds = max(0.1, float(value_after_colon(line)))

    return result["mid"], result["boss"]


def parse_stage_asset(path: Path) -> StageAsset:
    lines = path.read_text(encoding="utf-8").splitlines()
    stage_number = int(next(value_after_colon(line) for line in lines if line.startswith("    stageNumber:")))
    total_wave_count = int(
        next(value_after_colon(line) for line in lines if line.startswith("    totalWaveCount:"))
    )

    mid_start = lines.index("    midBoss:")
    boss_start = lines.index("    boss:")
    mid_lines = lines[mid_start + 1:boss_start]
    mid_enabled = next(value_after_colon(line) for line in mid_lines if line.startswith("      enabled:")) != "0"
    mid_wave = int(next(value_after_colon(line) for line in mid_lines if line.startswith("      appearWave:")))
    mid_patterns, boss_patterns = parse_patterns(lines)

    waves: list[Wave] = []
    current_wave: Wave | None = None
    current_enemy: Enemy | None = None
    in_waves = False
    enemy_fields = {
        "spawnIntervalFrames": ("spawn_interval_frames", int),
        "spawnX": ("spawn_x", float),
        "spawnY": ("spawn_y", float),
        "moveDirection": ("move_direction", int),
        "bulletPrefabId": ("bullet_prefab_id", int),
        "normalBulletMethodId": ("normal_bullet_method_id", int),
    }

    for line in lines:
        if line == "    waves:":
            in_waves = True
            continue
        if not in_waves:
            continue
        if line.startswith("    - waveNumber:"):
            current_wave = Wave(int(value_after_colon(line)))
            waves.append(current_wave)
            current_enemy = None
            continue
        if line.startswith("      - enemyId:"):
            if current_wave is None:
                raise ValueError(f"Enemy appears before a wave in {path}")
            current_enemy = Enemy(enemy_id=int(value_after_colon(line)))
            current_wave.enemies.append(current_enemy)
            continue
        if current_enemy is None or not line.startswith("        "):
            continue
        key = line.strip().split(":", 1)[0]
        if key in enemy_fields:
            attribute, converter = enemy_fields[key]
            setattr(current_enemy, attribute, converter(value_after_colon(line)))

    if len(waves) != total_wave_count:
        raise ValueError(f"{path}: totalWaveCount={total_wave_count}, parsed waves={len(waves)}")
    return StageAsset(
        number=stage_number,
        total_wave_count=total_wave_count,
        mid_boss_enabled=mid_enabled,
        mid_boss_wave=mid_wave,
        mid_boss_patterns=mid_patterns,
        boss_patterns=boss_patterns,
        waves=waves,
    )


def u16(data: bytearray, offset: int) -> int:
    return struct.unpack_from(">H", data, offset)[0]


def u32(data: bytearray, offset: int) -> int:
    return struct.unpack_from(">I", data, offset)[0]


def encode_pattern_behavior(stage: StageAsset) -> bytes:
    output = bytearray(PBH_MAGIC)
    output.extend(struct.pack(">H", len(stage.mid_boss_patterns)))
    for pattern in stage.mid_boss_patterns:
        output.append(1 if pattern.override_lifetime else 0)
        output.extend(struct.pack(">i", round(pattern.lifetime_seconds * 1000.0)))
    output.extend(struct.pack(">H", len(stage.boss_patterns)))
    for pattern in stage.boss_patterns:
        output.append(1 if pattern.override_lifetime else 0)
        output.extend(struct.pack(">i", round(pattern.lifetime_seconds * 1000.0)))
    return bytes(output)


def pattern_behavior_end(data: bytearray, start: int, path: Path) -> int:
    """Return the byte immediately after PBH1 without consuming later extensions."""
    cursor = start + len(PBH_MAGIC)
    if cursor + 2 > len(data):
        raise ValueError(f"{path}: truncated PBH1 mid-boss header")

    mid_count = u16(data, cursor)
    cursor += 2 + mid_count * 5
    if cursor + 2 > len(data):
        raise ValueError(f"{path}: truncated PBH1 boss header")

    boss_count = u16(data, cursor)
    cursor += 2 + boss_count * 5
    if cursor > len(data):
        raise ValueError(f"{path}: truncated PBH1 pattern records")
    return cursor


def synchronized_binary(stage: StageAsset, existing: bytes, path: Path) -> bytes:
    data = bytearray(existing)
    if len(data) < 67:
        raise ValueError(f"{path}: binary is too short")

    offset = 0
    binary_stage = u16(data, offset)
    offset += 2
    binary_wave_count = u16(data, offset)
    offset += 2
    binary_mid_enabled = data[offset] != 0
    offset += 1
    binary_mid_wave = u16(data, offset)
    offset += 2
    offset += 4 + 4
    binary_mid_pattern_count = u16(data, offset)
    offset += 2
    offset += 5 * 10

    expected_mid_count = len(stage.mid_boss_patterns) if stage.mid_boss_enabled else 0
    header_values = (
        ("stage number", binary_stage, stage.number),
        ("wave count", binary_wave_count, stage.total_wave_count),
        ("mid-boss enabled", int(binary_mid_enabled), int(stage.mid_boss_enabled)),
        ("mid-boss wave", binary_mid_wave, stage.mid_boss_wave if stage.mid_boss_enabled else 0),
        ("mid-boss pattern count", binary_mid_pattern_count, expected_mid_count),
    )
    for label, actual, expected in header_values:
        if actual != expected:
            raise ValueError(f"{path}: {label} mismatch ({actual} != {expected})")

    for wave in stage.waves:
        binary_wave_number = u16(data, offset)
        offset += 2
        binary_enemy_count = u32(data, offset)
        offset += 4
        expected_enemies = [] if stage.mid_boss_enabled and wave.number == stage.mid_boss_wave else wave.enemies
        if binary_wave_number != wave.number or binary_enemy_count != len(expected_enemies):
            raise ValueError(
                f"{path}: wave {wave.number} layout mismatch "
                f"(number={binary_wave_number}, enemies={binary_enemy_count}/{len(expected_enemies)})"
            )

        for enemy in expected_enemies:
            packed = ROAD_RECORD.pack(
                enemy.enemy_id,
                enemy.spawn_interval_frames,
                round(enemy.spawn_x * 10.0),
                round(enemy.spawn_y * 10.0),
                enemy.move_direction,
                enemy.bullet_prefab_id,
                enemy.normal_bullet_method_id,
            )
            data[offset:offset + ROAD_RECORD.size] = packed
            offset += ROAD_RECORD.size

    if data[offset:offset + 4] != b"SPC1":
        raise ValueError(f"{path}: road section does not end at the SPC1 extension")

    encoded_behavior = encode_pattern_behavior(stage)
    behavior_offset = data.rfind(PBH_MAGIC)
    if behavior_offset >= offset:
        behavior_end = pattern_behavior_end(data, behavior_offset, path)
        # DIF1などPBH1より後に追加された拡張を保持したまま、PBH1だけを置換します。
        data[behavior_offset:behavior_end] = encoded_behavior
    else:
        difficulty_offset = data.rfind(DIF_MAGIC)
        if difficulty_offset >= offset:
            data[difficulty_offset:difficulty_offset] = encoded_behavior
        else:
            data.extend(encoded_behavior)
    return bytes(data)


def paths_for_stage(number: int) -> tuple[Path, Path]:
    stem = f"Stage{number:02d}"
    return (
        ROOT / "Assets" / "StageDefinitions" / f"StageDefinition{number:02d}.asset",
        ROOT / "Assets" / "StreamingAssets" / f"{stem}.bytes",
    )


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("stages", nargs="*", type=int, default=[1, 2])
    parser.add_argument("--verify", action="store_true", help="Check without writing")
    args = parser.parse_args()

    for number in args.stages:
        asset_path, binary_path = paths_for_stage(number)
        stage = parse_stage_asset(asset_path)
        synchronized = synchronized_binary(stage, binary_path.read_bytes(), binary_path)
        if args.verify:
            if synchronized != binary_path.read_bytes():
                raise SystemExit(f"out of sync: {binary_path.relative_to(ROOT)}")
            action = "verified"
        else:
            binary_path.write_bytes(synchronized)
            action = "wrote and verified"
        print(f"{action} {binary_path.relative_to(ROOT)} ({len(synchronized)} bytes)")


if __name__ == "__main__":
    main()
