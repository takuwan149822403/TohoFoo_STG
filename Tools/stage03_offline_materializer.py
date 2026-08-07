#!/usr/bin/env python3
"""Materialize Unity-independent Stage03 assets from Stage03ContentBuilder.cs.

Text output is emitted as an apply_patch patch. Stage03.bytes is written only when
--write-binary is supplied, then decoded again and checked against the parsed source.
Prefabs and Stage03.unity are derived from the current Boss_B/Stage02 YAML templates;
their object/fileID topology and all newly introduced GUID references are verified.
"""

from __future__ import annotations

import argparse
import ast
import json
import re
import struct
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
BUILDER = ROOT / "Assets/Scripts/Editor/Stage03ContentBuilder.cs"

GUIDS = {
    "stage_definition": "c3080000000000000000000000000001",
    "stage_binary": "c3080000000000000000000000000002",
    "dialogue_mid": "c3070000000000000000000000000001",
    "dialogue_before": "c3070000000000000000000000000002",
    "dialogue_after": "c3070000000000000000000000000003",
    "background": "b3030000000000000000000000000001",
    "video_road": "d3010000000000000000000000000001",
    "video_boss": "d3010000000000000000000000000002",
    "video_spell": "d3010000000000000000000000000003",
    "familiar_prefab": "c3060000000000000000000000000001",
    "boss_c_prefab": "c3060000000000000000000000000002",
    "boss_e_prefab": "c3060000000000000000000000000003",
    "stage_scene": "c3090000000000000000000000000001",
}

EXPRESSIONS = ["neutral", "angry", "surprised", "smug", "smile", "defeated"]
DIRECTIONS = {
    "Parallel": 1,
    "UpRight": 2,
    "UpLeft": 3,
    "DownRight": 4,
    "DownLeft": 5,
    "Down": 6,
    "Up": 7,
    "DownMiddleRight": 8,
    "DownMiddleLeft": 9,
}


def sprite_guid(character: str, kind: str, index: int) -> str:
    prefix = {
        ("C", "front"): "c301",
        ("C", "side_left"): "c302",
        ("C", "back"): "c303",
        ("C", "dialog"): "c304",
        ("C", "familiar"): "c305",
        ("E", "front"): "e301",
        ("E", "side_left"): "e302",
        ("E", "dialog"): "e304",
    }[(character, kind)]
    return prefix + f"{index:028x}"


def balanced(source: str, start: int, opening: str = "(", closing: str = ")") -> tuple[str, int]:
    if source[start] != opening:
        raise ValueError(f"Expected {opening!r} at offset {start}")
    depth = 0
    in_string = False
    escaped = False
    for index in range(start, len(source)):
        char = source[index]
        if in_string:
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == '"':
                in_string = False
            continue
        if char == '"':
            in_string = True
        elif char == opening:
            depth += 1
        elif char == closing:
            depth -= 1
            if depth == 0:
                return source[start + 1:index], index + 1
    raise ValueError(f"Unterminated {opening}{closing} block")


def split_arguments(value: str) -> list[str]:
    result: list[str] = []
    begin = 0
    depths = {"(": 0, "{": 0, "[": 0}
    pairs = {")": "(", "}": "{", "]": "["}
    in_string = False
    escaped = False
    for index, char in enumerate(value):
        if in_string:
            if escaped:
                escaped = False
            elif char == "\\":
                escaped = True
            elif char == '"':
                in_string = False
            continue
        if char == '"':
            in_string = True
        elif char in depths:
            depths[char] += 1
        elif char in pairs:
            depths[pairs[char]] -= 1
        elif char == "," and all(depth == 0 for depth in depths.values()):
            result.append(value[begin:index].strip())
            begin = index + 1
    result.append(value[begin:].strip())
    return result


def cs_string(token: str) -> str:
    return ast.literal_eval(token.strip())


def number(token: str) -> float | int:
    token = token.strip().rstrip("f")
    return float(token) if "." in token else int(token)


def initializer_block(source: str, anchor: str) -> str:
    anchor_pos = source.index(anchor)
    brace_pos = source.index("{", anchor_pos)
    return balanced(source, brace_pos, "{", "}")[0]


def parse_pattern_call(call_name: str, body: str) -> dict:
    args = split_arguments(body)
    pattern = {
        "bulletPatternId": int(args[0]),
        "hpGaugeNumber": int(args[1]),
        "hpPercentThreshold": int(args[2]),
        "movePatternId": int(args[3]),
        "isSpellCard": call_name == "Spell",
        "spellCardName": "",
        "spellTimeLimitSeconds": 99.0,
        "spellBonusScore": 0,
        "spellTimeoutHpPercent": 0,
        "overrideBulletLifetime": False,
        "bulletLifetimeSeconds": 8.0,
        "spellCutInFrames": 45,
        "spellCutInAlpha": 0.72,
        "spellCutInSortingOrder": 1700,
    }
    if call_name == "Spell":
        pattern["spellCardName"] = cs_string(args[4])
        pattern["spellTimeLimitSeconds"] = float(number(args[5]))
        pattern["spellBonusScore"] = int(args[6])
        pattern["cutInCharacter"] = "E" if args[7] == "bossECutIn" else "C"
        if len(args) >= 9:
            pattern["overrideBulletLifetime"] = args[8].strip() == "true"
        if len(args) >= 10:
            pattern["bulletLifetimeSeconds"] = max(0.1, float(number(args[9])))
    return pattern


def parse_patterns(block: str) -> list[dict]:
    marker = "bulletPatterns = new List<MidBossBulletPatternDefinition>"
    patterns_block = initializer_block(block, marker)
    matches: list[tuple[int, dict]] = []
    for found in re.finditer(r"\b(Pattern|Spell)\s*\(", patterns_block):
        body, _ = balanced(patterns_block, found.end() - 1)
        matches.append((found.start(), parse_pattern_call(found.group(1), body)))
    return [entry for _, entry in sorted(matches)]


def required_int(block: str, name: str) -> int:
    match = re.search(rf"\b{re.escape(name)}\s*=\s*(\d+)", block)
    if not match:
        raise ValueError(f"Missing integer initializer: {name}")
    return int(match.group(1))


def parse_waves(source: str) -> list[dict]:
    method = initializer_block(source, "private static List<StageWaveDefinition> BuildRoadWaves()")
    list_block = initializer_block(method, "return new List<StageWaveDefinition>")
    waves: list[dict] = []
    cursor = 0
    while True:
        found = re.search(r"\bWave\s*\(", list_block[cursor:])
        if not found:
            break
        call_start = cursor + found.end() - 1
        body, call_end = balanced(list_block, call_start)
        args = split_arguments(body)
        wave = {"waveNumber": int(args[0]), "enemies": []}
        for token in args[1:]:
            enemy_match = re.fullmatch(r"Enemy\s*\((.*)\)", token, re.DOTALL)
            if not enemy_match:
                raise ValueError(f"Unexpected Wave argument: {token}")
            enemy_args = split_arguments(enemy_match.group(1))
            direction = enemy_args[4].split(".")[-1]
            wave["enemies"].append({
                "enemyId": int(enemy_args[0]),
                "spawnIntervalFrames": int(enemy_args[1]),
                "spawnX": float(number(enemy_args[2])),
                "spawnY": float(number(enemy_args[3])),
                "moveDirection": DIRECTIONS[direction],
                "bulletPrefabId": int(enemy_args[5]),
                "normalBulletMethodId": int(enemy_args[6]),
            })
        waves.append(wave)
        cursor = call_end
    return waves


def parse_stage(source: str) -> dict:
    method = initializer_block(source, "private static StageDefinitionAsset BuildStageDefinition(")
    stage_block = initializer_block(method, "StageDefinition stage = new StageDefinition")
    mid_block = initializer_block(stage_block, "midBoss = new MidBossDefinition")
    boss_block = initializer_block(stage_block, "boss = new BossDefinition")
    stage = {
        "stageNumber": required_int(stage_block, "stageNumber"),
        "totalWaveCount": required_int(stage_block, "totalWaveCount"),
        "midBoss": {
            "enabled": "enabled = true" in mid_block,
            "appearWave": required_int(mid_block, "appearWave"),
            "bossId": required_int(mid_block, "bossId"),
            "hp": required_int(mid_block, "hp"),
            "bulletPatterns": parse_patterns(mid_block),
        },
        "boss": {
            "enabled": "enabled = true" in boss_block,
            "appearWave": required_int(boss_block, "appearWave"),
            "bossId": required_int(boss_block, "bossId"),
            "hp": required_int(boss_block, "hp"),
            "hpGaugeCount": required_int(boss_block, "hpGaugeCount"),
            "bulletPatterns": parse_patterns(boss_block),
        },
        "waves": parse_waves(source),
    }
    if stage["totalWaveCount"] != len(stage["waves"]):
        raise ValueError("totalWaveCount does not match BuildRoadWaves")
    return stage


def parse_dialogues(source: str) -> list[dict]:
    results: list[dict] = []
    for found in re.finditer(r"\bBuildDialogueAsset\s*\(", source):
        body, _ = balanced(source, found.end() - 1)
        args = split_arguments(body)
        if not args or not args[0].startswith('"Assets/Dialogues/Stage03_'):
            continue
        entries: list[dict] = []
        for entry in re.finditer(r"new DialogueEntry\s*\(", args[2]):
            entry_body, _ = balanced(args[2], entry.end() - 1)
            entry_args = split_arguments(entry_body)
            entries.append({
                "speakerSide": 0 if entry_args[0].endswith(".Left") else 1,
                "speakerName": cs_string(entry_args[1]),
                "text": cs_string(entry_args[2]),
                "expression": cs_string(entry_args[3]) if len(entry_args) > 3 else None,
            })
        results.append({
            "path": cs_string(args[0]),
            "character": "E" if args[1] == "bossEPortraits" else "C",
            "entries": entries,
        })
    if len(results) != 3:
        raise ValueError(f"Expected three Stage03 dialogues, found {len(results)}")
    return results


def yaml_string(value: str) -> str:
    return json.dumps(value, ensure_ascii=True)


def yaml_number(value: float | int) -> str:
    if isinstance(value, float) and value.is_integer():
        return str(int(value))
    return str(value)


def object_ref(guid: str | None, file_id: int = 21300000) -> str:
    return "{fileID: 0}" if guid is None else f"{{fileID: {file_id}, guid: {guid}, type: 3}}"


def pattern_yaml(pattern: dict, indent: str) -> list[str]:
    cut_in = None
    if pattern["isSpellCard"]:
        cut_in = sprite_guid(pattern["cutInCharacter"], "dialog", 0)
    return [
        f"{indent}- bulletPatternId: {pattern['bulletPatternId']}",
        f"{indent}  hpGaugeNumber: {pattern['hpGaugeNumber']}",
        f"{indent}  hpPercentThreshold: {pattern['hpPercentThreshold']}",
        f"{indent}  movePatternId: {pattern['movePatternId']}",
        f"{indent}  isSpellCard: {1 if pattern['isSpellCard'] else 0}",
        f"{indent}  spellCardName: {yaml_string(pattern['spellCardName'])}",
        f"{indent}  spellTimeLimitSeconds: {yaml_number(pattern['spellTimeLimitSeconds'])}",
        f"{indent}  spellBonusScore: {pattern['spellBonusScore']}",
        f"{indent}  spellTimeoutHpPercent: {pattern['spellTimeoutHpPercent']}",
        f"{indent}  overrideBulletLifetime: {1 if pattern['overrideBulletLifetime'] else 0}",
        f"{indent}  bulletLifetimeSeconds: {yaml_number(pattern['bulletLifetimeSeconds'])}",
        f"{indent}  spellCutInSprite: {object_ref(cut_in)}",
        f"{indent}  spellCutInFrames: {pattern['spellCutInFrames']}",
        f"{indent}  spellCutInAlpha: {pattern['spellCutInAlpha']}",
        f"{indent}  spellCutInSortingOrder: {pattern['spellCutInSortingOrder']}",
    ]


def stage_yaml(stage: dict) -> str:
    lines = [
        "%YAML 1.1",
        "%TAG !u! tag:unity3d.com,2011:",
        "--- !u!114 &11400000",
        "MonoBehaviour:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: 0}",
        "  m_Enabled: 1",
        "  m_EditorHideFlags: 0",
        "  m_Script: {fileID: 11500000, guid: d1355faeb5fb7dab2a06d1bf7c4c387e, type: 3}",
        "  m_Name: StageDefinition03",
        "  m_EditorClassIdentifier: Assembly-CSharp::StageDefinitionAsset",
        "  data:",
        f"    stageNumber: {stage['stageNumber']}",
        f"    totalWaveCount: {stage['totalWaveCount']}",
        "    midBoss:",
        f"      enabled: {1 if stage['midBoss']['enabled'] else 0}",
        f"      appearWave: {stage['midBoss']['appearWave']}",
        f"      bossId: {stage['midBoss']['bossId']}",
        f"      hp: {stage['midBoss']['hp']}",
        "      bulletPatterns:",
    ]
    for pattern in stage["midBoss"]["bulletPatterns"]:
        lines.extend(pattern_yaml(pattern, "      "))
    lines.extend([
        "    boss:",
        f"      enabled: {1 if stage['boss']['enabled'] else 0}",
        f"      appearWave: {stage['boss']['appearWave']}",
        f"      bossId: {stage['boss']['bossId']}",
        f"      hp: {stage['boss']['hp']}",
        "      bulletPatterns:",
    ])
    for pattern in stage["boss"]["bulletPatterns"]:
        lines.extend(pattern_yaml(pattern, "      "))
    lines.append(f"      hpGaugeCount: {stage['boss']['hpGaugeCount']}")
    lines.append("    waves:")
    for wave in stage["waves"]:
        lines.extend([f"    - waveNumber: {wave['waveNumber']}", "      enemies:"])
        if not wave["enemies"]:
            lines[-1] += " []"
        for enemy in wave["enemies"]:
            lines.extend([
                f"      - enemyId: {enemy['enemyId']}",
                f"        spawnIntervalFrames: {enemy['spawnIntervalFrames']}",
                f"        spawnX: {yaml_number(enemy['spawnX'])}",
                f"        spawnY: {yaml_number(enemy['spawnY'])}",
                f"        moveDirection: {enemy['moveDirection']}",
                f"        bulletPrefabId: {enemy['bulletPrefabId']}",
                f"        normalBulletMethodId: {enemy['normalBulletMethodId']}",
            ])
    return "\n".join(lines) + "\n"


def dialogue_yaml(dialogue: dict) -> str:
    char = dialogue["character"]
    neutral = sprite_guid(char, "dialog", 0)
    expression_guids = {
        expression: sprite_guid(char, "dialog", index)
        for index, expression in enumerate(EXPRESSIONS)
    }
    name = Path(dialogue["path"]).stem
    lines = [
        "%YAML 1.1",
        "%TAG !u! tag:unity3d.com,2011:",
        "--- !u!114 &11400000",
        "MonoBehaviour:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: 0}",
        "  m_Enabled: 1",
        "  m_EditorHideFlags: 0",
        "  m_Script: {fileID: 11500000, guid: 93c42ea69c124e1dba4608042fa2aa01, type: 3}",
        f"  m_Name: {name}",
        "  m_EditorClassIdentifier: Assembly-CSharp::DialogueSequenceAsset",
        "  leftPortrait: {fileID: 0}",
        f"  rightPortrait: {object_ref(neutral)}",
        "  lines:",
    ]
    for entry in dialogue["entries"]:
        override = None
        if entry["speakerSide"] == 1 and entry["expression"]:
            override = expression_guids[entry["expression"]]
        lines.extend([
            f"  - speakerSide: {entry['speakerSide']}",
            f"    speakerName: {yaml_string(entry['speakerName'])}",
            f"    text: {yaml_string(entry['text'])}",
            "    leftPortraitOverride: {fileID: 0}",
            f"    rightPortraitOverride: {object_ref(override)}",
        ])
    return "\n".join(lines) + "\n"


def native_meta(guid: str) -> str:
    return ("fileFormatVersion: 2\n" f"guid: {guid}\n" "NativeFormatImporter:\n"
            "  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData:\n"
            "  assetBundleName:\n  assetBundleVariant:\n")


def default_meta(guid: str) -> str:
    return ("fileFormatVersion: 2\n" f"guid: {guid}\n" "DefaultImporter:\n"
            "  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")


def prefab_meta(guid: str) -> str:
    return ("fileFormatVersion: 2\n" f"guid: {guid}\n" "PrefabImporter:\n"
            "  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n")


def texture_meta(guid: str, ppu: int, filter_mode: int, texture_type: int = 8) -> str:
    sprite_mode = 1 if texture_type == 8 else 0
    sprite_id = "5e97eb03825dee720800000000000000" if texture_type == 8 else ""
    return f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: {filter_mode}
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: {sprite_mode}
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: {texture_type}
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {sprite_id}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def add_file_patch(path: str, content: str) -> str:
    return f"*** Add File: {path}\n" + "".join(f"+{line}\n" for line in content.splitlines())


def text_assets(stage: dict, dialogues: list[dict]) -> dict[str, str]:
    assets = {
        "Assets/StageDefinitions/StageDefinition03.asset": stage_yaml(stage),
        "Assets/StageDefinitions/StageDefinition03.asset.meta": native_meta(GUIDS["stage_definition"]),
        "Assets/StreamingAssets/Stage03.bytes.meta": default_meta(GUIDS["stage_binary"]),
        "Assets/Materials/Stage03_BGI.png.meta": texture_meta(GUIDS["background"], 100, 1, 0),
        "Assets/StreamingAssets/BackgroundVideos/stage03_road.webm.meta": default_meta(GUIDS["video_road"]),
        "Assets/StreamingAssets/BackgroundVideos/stage03_boss.webm.meta": default_meta(GUIDS["video_boss"]),
        "Assets/StreamingAssets/BackgroundVideos/stage03_spell.webm.meta": default_meta(GUIDS["video_spell"]),
    }
    dialogue_guids = [GUIDS["dialogue_mid"], GUIDS["dialogue_before"], GUIDS["dialogue_after"]]
    for dialogue, guid in zip(dialogues, dialogue_guids, strict=True):
        assets[dialogue["path"]] = dialogue_yaml(dialogue)
        assets[dialogue["path"] + ".meta"] = native_meta(guid)
    for character, folder, prefix in (("C", "BossC", "boss_c"), ("E", "BossE", "boss_e")):
        field_kinds = ("front", "side_left", "back") if character == "C" else ("front", "side_left")
        for kind in field_kinds:
            for index in range(4):
                path = f"Assets/Sprites/Field/{folder}/{prefix}_{kind}_{index}.png.meta"
                field_ppu = 225 if character == "E" else 300
                assets[path] = texture_meta(sprite_guid(character, kind, index), field_ppu, 0)
        for index, expression in enumerate(EXPRESSIONS):
            path = f"Assets/Sprites/Dialog/{folder}/{prefix}_dialog_{expression}.png.meta"
            assets[path] = texture_meta(sprite_guid(character, "dialog", index), 100, 1)
    assets["Assets/Sprites/Field/BossC/Familiar/BossC_Tukaima_0.png.meta"] = texture_meta(
        sprite_guid("C", "familiar", 0), 512, 1)
    return assets


def familiar_prefab_yaml() -> str:
    sprite = sprite_guid("C", "familiar", 0)
    return f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &300000000000000001
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: 300000000000000002}}
  - component: {{fileID: 300000000000000003}}
  - component: {{fileID: 300000000000000004}}
  m_Layer: 0
  m_Name: BossC_ScoutingBatTerminal
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &300000000000000002
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 300000000000000001}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!212 &300000000000000003
SpriteRenderer:
  serializedVersion: 2
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 300000000000000001}}
  m_Enabled: 1
  m_CastShadows: 0
  m_ReceiveShadows: 0
  m_DynamicOccludee: 1
  m_StaticShadowCaster: 0
  m_MotionVectors: 1
  m_LightProbeUsage: 1
  m_ReflectionProbeUsage: 1
  m_RayTracingMode: 0
  m_RayTraceProcedural: 0
  m_RayTracingAccelStructBuildFlagsOverride: 0
  m_RayTracingAccelStructBuildFlags: 1
  m_SmallMeshCulling: 1
  m_ForceMeshLod: -1
  m_MeshLodSelectionBias: 0
  m_RenderingLayerMask: 1
  m_RendererPriority: 0
  m_Materials:
  - {{fileID: 2100000, guid: a97c105638bdf8b4a8650670310a4cd3, type: 2}}
  m_StaticBatchInfo:
    firstSubMesh: 0
    subMeshCount: 0
  m_StaticBatchRoot: {{fileID: 0}}
  m_ProbeAnchor: {{fileID: 0}}
  m_LightProbeVolumeOverride: {{fileID: 0}}
  m_ScaleInLightmap: 1
  m_ReceiveGI: 1
  m_PreserveUVs: 0
  m_IgnoreNormalsForChartDetection: 0
  m_ImportantGI: 0
  m_StitchLightmapSeams: 1
  m_SelectedEditorRenderState: 0
  m_MinimumChartSize: 4
  m_AutoUVMaxDistance: 0.5
  m_AutoUVMaxAngle: 89
  m_LightmapParameters: {{fileID: 0}}
  m_GlobalIlluminationMeshLod: 0
  m_SortingLayerID: 0
  m_SortingLayer: 0
  m_SortingOrder: 8
  m_MaskInteraction: 0
  m_Sprite: {{fileID: 21300000, guid: {sprite}, type: 3}}
  m_Color: {{r: 1, g: 1, b: 1, a: 1}}
  m_FlipX: 0
  m_FlipY: 0
  m_DrawMode: 0
  m_Size: {{x: 1, y: 1}}
  m_AdaptiveModeThreshold: 0.5
  m_SpriteTileMode: 0
  m_WasSpriteAssigned: 1
  m_SpriteSortPoint: 0
--- !u!114 &300000000000000004
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 300000000000000001}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 9d3c6ce1a37a48f98bce4ec8d2a03003, type: 3}}
  m_Name:
  m_EditorClassIdentifier: '::'
  orbitCenterOffset: {{x: 0, y: 0.7}}
  orbitRadius: {{x: 0.86, y: 0.24}}
  orbitAngularSpeed: 1.8
  deployHalfWidth: 2.05
  deployYOffset: 0.05
  deployArcHeight: 0.16
  positionSharpness: 9
  shotOrigin: {{fileID: 0}}
  familiarIndex: 0
  familiarCount: 2
"""


def replace_sprite_array(prefab: str, property_name: str, guids: list[str]) -> str:
    replacement = f"  {property_name}:\n" + "".join(
        f"  - {{fileID: 21300000, guid: {guid}, type: 3}}\n" for guid in guids)
    pattern = rf"  {re.escape(property_name)}:\n(?:  - \{{fileID: .*\n)+"
    updated, count = re.subn(pattern, replacement, prefab)
    if count != 1:
        raise ValueError(f"Could not replace {property_name} in Boss_B prefab")
    return updated


def boss_prefab_yaml(character: str) -> str:
    base = (ROOT / "Assets/Prefabs/Boss_B.prefab").read_text(encoding="utf-8")
    folder_prefix = "boss_c" if character == "C" else "boss_e"
    object_name = "Boss_C" if character == "C" else "Boss_E"
    boss_name = "HIBIKI YAMASHI" if character == "C" else "REKKA KUISHI"
    front = [sprite_guid(character, "front", index) for index in range(4)]
    side = [sprite_guid(character, "side_left", index) for index in range(4)]
    back = ([sprite_guid(character, "back", index) for index in range(4)]
            if character == "C" else front)
    base = base.replace("  m_Name: Boss_B\n", f"  m_Name: {object_name}\n", 1)
    base = re.sub(
        r"(  m_Sprite: \{fileID: 21300000, guid: )[0-9a-f]+(, type: 3\})",
        rf"\g<1>{front[0]}\2",
        base,
        count=1,
    )
    base = re.sub(r"^  bossName: .*$", f"  bossName: {boss_name}", base, count=1, flags=re.MULTILINE)
    insertion_anchor = "  curvedLaserPrefab: {fileID: 410000000000000003, guid: 3bc7ad06877a45dbb11dd823ff302766, type: 3}\n"
    familiar = (f"{{fileID: 300000000000000004, guid: {GUIDS['familiar_prefab']}, type: 3}}"
                if character == "C" else "{fileID: 0}")
    stage3_fields = (
        "  stoneBulletPrefab: {fileID: 1421053435083312773, guid: 24d84b9b494d309f1ba91d1d912e059c, type: 3}\n"
        f"  scoutingFamiliarPrefab: {familiar}\n"
        "  scoutingFamiliarCount: 4\n"
    )
    if insertion_anchor not in base:
        raise ValueError("Boss_B curvedLaserPrefab anchor is missing")
    base = base.replace(insertion_anchor, insertion_anchor + stage3_fields, 1)
    base = base.replace("  flipRightFrames: 0\n", "  flipRightFrames: 1\n", 1)
    base = replace_sprite_array(base, "frontFrames", front)
    base = replace_sprite_array(base, "backFrames", back)
    base = replace_sprite_array(base, "leftFrames", side)
    base = replace_sprite_array(base, "rightFrames", side)
    base = base.replace("  m_Name: \n", "  m_Name:\n")
    if folder_prefix not in ("boss_c", "boss_e"):
        raise AssertionError("unreachable")
    return base


def prefab_assets() -> dict[str, str]:
    return {
        "Assets/Prefabs/BossC_ScoutingBatTerminal.prefab": familiar_prefab_yaml(),
        "Assets/Prefabs/BossC_ScoutingBatTerminal.prefab.meta": prefab_meta(GUIDS["familiar_prefab"]),
        "Assets/Prefabs/Boss_C.prefab": boss_prefab_yaml("C"),
        "Assets/Prefabs/Boss_C.prefab.meta": prefab_meta(GUIDS["boss_c_prefab"]),
        "Assets/Prefabs/Boss_E.prefab": boss_prefab_yaml("E"),
        "Assets/Prefabs/Boss_E.prefab.meta": prefab_meta(GUIDS["boss_e_prefab"]),
    }


def replace_once(value: str, old: str, new: str, label: str) -> str:
    count = value.count(old)
    if count != 1:
        raise ValueError(f"Expected one {label} anchor, found {count}")
    return value.replace(old, new, 1)


def stage03_scene_yaml() -> str:
    scene = (ROOT / "Assets/Scenes/Stage02.unity").read_text(encoding="utf-8")
    scene = replace_once(
        scene,
        "  bossBPrefab: {fileID: 8068394425480090011, guid: a2500000000000000000000000000001, type: 3}\n",
        "  bossBPrefab: {fileID: 8068394425480090011, guid: a2500000000000000000000000000001, type: 3}\n"
        f"  bossCPrefab: {{fileID: 8068394425480090011, guid: {GUIDS['boss_c_prefab']}, type: 3}}\n"
        f"  bossEPrefab: {{fileID: 8068394425480090011, guid: {GUIDS['boss_e_prefab']}, type: 3}}\n",
        "Boss prefab catalog",
    )
    scene = replace_once(
        scene,
        "  bossADialoguePortrait: {fileID: 21300000, guid: a2020000000000000000000000000001, type: 3}\n",
        f"  bossADialoguePortrait: {{fileID: 21300000, guid: {sprite_guid('E', 'dialog', 0)}, type: 3}}\n"
        f"  finalBossDialoguePortrait: {{fileID: 21300000, guid: {sprite_guid('C', 'dialog', 0)}, type: 3}}\n",
        "Boss dialogue portraits",
    )
    scene = replace_once(
        scene,
        "  bossAIntroDialogueAsset: {fileID: 11400000, guid: a2800000000000000000000000000001, type: 2}\n",
        f"  bossAIntroDialogueAsset: {{fileID: 11400000, guid: {GUIDS['dialogue_mid']}, type: 2}}\n",
        "mid-boss dialogue",
    )
    scene = replace_once(
        scene,
        "  bossAFinalIntroDialogueAsset: {fileID: 11400000, guid: a2800000000000000000000000000002, type: 2}\n",
        f"  bossAFinalIntroDialogueAsset: {{fileID: 11400000, guid: {GUIDS['dialogue_before']}, type: 2}}\n",
        "final-boss intro dialogue",
    )
    scene = replace_once(
        scene,
        "  bossADefeatDialogueAsset: {fileID: 11400000, guid: a2800000000000000000000000000003, type: 2}\n",
        f"  bossADefeatDialogueAsset: {{fileID: 11400000, guid: {GUIDS['dialogue_after']}, type: 2}}\n",
        "final-boss defeat dialogue",
    )
    scene = replace_once(scene, "  stageFileName: Stage02.bytes\n", "  stageFileName: Stage03.bytes\n", "stage file")
    scene = replace_once(
        scene,
        "  fallbackStageDefinition: {fileID: 11400000, guid: a2700000000000000000000000000001, type: 2}\n",
        f"  fallbackStageDefinition: {{fileID: 11400000, guid: {GUIDS['stage_definition']}, type: 2}}\n",
        "fallback StageDefinition",
    )
    scene = replace_once(
        scene,
        "  stage03BackgroundTexture: {fileID: 0}\n",
        f"  stage03BackgroundTexture: {{fileID: 2800000, guid: {GUIDS['background']}, type: 3}}\n",
        "Stage background catalog",
    )
    scene = replace_once(scene, "  nextStageSceneName: Stage03\n", "  nextStageSceneName:\n", "next stage")
    scene = replace_once(
        scene,
        "  stageBgm: {fileID: 8300000, guid: 4d35430695b1aeb338b6453111ba1a4a, type: 3}\n",
        "  stageBgm: {fileID: 8300000, guid: 8ff738962ebc7c4b89166fe6b91bcc95, type: 3}\n",
        "AudioManager stage BGM",
    )
    scene = replace_once(
        scene,
        "  bossBgm: {fileID: 8300000, guid: 8fc7d562a419f072681de1ed830434da, type: 3}\n",
        "  bossBgm: {fileID: 8300000, guid: 5e972cb24af30d1a7a473fc7b425f804, type: 3}\n",
        "AudioManager boss BGM",
    )
    scene = replace_once(
        scene,
        "  backgroundTexture: {fileID: 2800000, guid: a2600000000000000000000000000001, type: 3}\n",
        f"  backgroundTexture: {{fileID: 2800000, guid: {GUIDS['background']}, type: 3}}\n",
        "Stage background texture",
    )
    scene = replace_once(scene, "  roadBrightnessMultiplier: 0.86\n", "  roadBrightnessMultiplier: 0.82\n", "road brightness")
    scene = replace_once(scene, "  bossBrightnessMultiplier: 0.86\n", "  bossBrightnessMultiplier: 0.82\n", "boss brightness")
    scene = replace_once(scene, "  spellCardBrightnessMultiplier: 1\n", "  spellCardBrightnessMultiplier: 0.9\n", "spell brightness")
    return scene


def scene_assets() -> dict[str, str]:
    return {
        "Assets/Scenes/Stage03.unity": stage03_scene_yaml(),
        "Assets/Scenes/Stage03.unity.meta": default_meta(GUIDS["stage_scene"]),
    }


def emit_patch(assets: dict[str, str]) -> str:
    existing = [path for path in assets if (ROOT / path).exists()]
    if existing:
        raise FileExistsError("Refusing to overwrite existing materialized assets: " + ", ".join(existing))
    return "*** Begin Patch\n" + "".join(add_file_patch(path, value) for path, value in assets.items()) + "*** End Patch\n"


class BinaryWriter:
    def __init__(self) -> None:
        self.data = bytearray()

    def u8(self, value: int) -> None: self.data += struct.pack(">B", value)
    def u16(self, value: int) -> None: self.data += struct.pack(">H", value)
    def u32(self, value: int) -> None: self.data += struct.pack(">I", max(0, value))
    def i32(self, value: int) -> None: self.data += struct.pack(">i", value)
    def u64(self, value: int) -> None: self.data += struct.pack(">Q", max(0, value))
    def text(self, value: str) -> None:
        encoded = value.encode("utf-8")[:65535]
        self.u16(len(encoded))
        self.data += encoded


def write_binary(stage: dict) -> bytes:
    writer = BinaryWriter()
    mid = stage["midBoss"]
    writer.u16(stage["stageNumber"])
    writer.u16(len(stage["waves"]))
    writer.u8(1 if mid["enabled"] else 0)
    writer.u16(mid["appearWave"] if mid["enabled"] else 0)
    writer.u32(mid["bossId"] if mid["enabled"] else 0)
    writer.u32(mid["hp"] if mid["enabled"] else 0)
    mid_patterns = mid["bulletPatterns"][:5] if mid["enabled"] else []
    writer.u16(len(mid_patterns))
    for index in range(5):
        pattern = mid_patterns[index] if index < len(mid_patterns) else None
        writer.u32(pattern["bulletPatternId"] if pattern else 0)
        writer.u32(pattern["hpPercentThreshold"] if pattern else 0)
        writer.u16(pattern["movePatternId"] if pattern else 0)
    for wave in stage["waves"]:
        writer.u16(wave["waveNumber"])
        enemies = [] if wave["waveNumber"] == mid["appearWave"] else wave["enemies"]
        writer.u32(len(enemies))
        for enemy in enemies:
            writer.u16(enemy["enemyId"])
            writer.u64(enemy["spawnIntervalFrames"])
            writer.i32(round(enemy["spawnX"] * 10))
            writer.i32(round(enemy["spawnY"] * 10))
            writer.u16(enemy["moveDirection"])
            writer.u16(enemy["bulletPrefabId"])
            writer.u16(enemy["normalBulletMethodId"])
    writer.u32(0x53504331)
    writer.u16(len(mid_patterns))
    for pattern in mid_patterns:
        writer.u8(1 if pattern["isSpellCard"] else 0)
        writer.text(pattern["spellCardName"])
        writer.i32(round(max(1.0, pattern["spellTimeLimitSeconds"]) * 1000))
        writer.u32(pattern["spellBonusScore"])
        writer.u32(pattern["spellTimeoutHpPercent"])
        writer.u32(pattern["spellCutInFrames"])
        writer.i32(round(min(1.0, max(0.0, pattern["spellCutInAlpha"])) * 1000))
        writer.i32(pattern["spellCutInSortingOrder"])
    boss = stage["boss"]
    writer.u32(0x424F5331)
    writer.u8(1 if boss["enabled"] else 0)
    writer.u32(boss["bossId"] if boss["enabled"] else 0)
    writer.u32(boss["hp"] if boss["enabled"] else 0)
    writer.u16(boss["hpGaugeCount"] if boss["enabled"] else 1)
    boss_patterns = boss["bulletPatterns"][:8] if boss["enabled"] else []
    writer.u16(len(boss_patterns))
    for pattern in boss_patterns:
        writer.u32(pattern["bulletPatternId"])
        writer.u16(pattern["hpGaugeNumber"])
        writer.u32(pattern["hpPercentThreshold"])
        writer.u16(pattern["movePatternId"])
        writer.u8(1 if pattern["isSpellCard"] else 0)
        writer.text(pattern["spellCardName"])
        writer.i32(round(max(1.0, pattern["spellTimeLimitSeconds"]) * 1000))
        writer.u32(pattern["spellBonusScore"])
        writer.u32(pattern["spellTimeoutHpPercent"])
        writer.u32(pattern["spellCutInFrames"])
        writer.i32(round(min(1.0, max(0.0, pattern["spellCutInAlpha"])) * 1000))
        writer.i32(pattern["spellCutInSortingOrder"])
    writer.u32(0x50424831)
    writer.u16(len(mid_patterns))
    for pattern in mid_patterns:
        writer.u8(1 if pattern["overrideBulletLifetime"] else 0)
        writer.i32(round(max(0.1, pattern["bulletLifetimeSeconds"]) * 1000))
    writer.u16(len(boss_patterns))
    for pattern in boss_patterns:
        writer.u8(1 if pattern["overrideBulletLifetime"] else 0)
        writer.i32(round(max(0.1, pattern["bulletLifetimeSeconds"]) * 1000))
    return bytes(writer.data)


class BinaryReader:
    def __init__(self, data: bytes) -> None:
        self.data = data
        self.offset = 0

    def read(self, code: str) -> int:
        size = struct.calcsize(code)
        value = struct.unpack_from(code, self.data, self.offset)[0]
        self.offset += size
        return value

    def u8(self) -> int: return self.read(">B")
    def u16(self) -> int: return self.read(">H")
    def u32(self) -> int: return self.read(">I")
    def i32(self) -> int: return self.read(">i")
    def u64(self) -> int: return self.read(">Q")
    def text(self) -> str:
        length = self.u16()
        value = self.data[self.offset:self.offset + length].decode("utf-8")
        self.offset += length
        return value


def verify_binary(data: bytes, expected: dict) -> None:
    reader = BinaryReader(data)
    assert reader.u16() == expected["stageNumber"]
    wave_count = reader.u16()
    assert wave_count == len(expected["waves"])
    mid = expected["midBoss"]
    assert reader.u8() == int(mid["enabled"])
    assert reader.u16() == mid["appearWave"]
    assert reader.u32() == mid["bossId"]
    assert reader.u32() == mid["hp"]
    mid_count = reader.u16()
    assert mid_count == len(mid["bulletPatterns"])
    slots = []
    for _ in range(5): slots.append((reader.u32(), reader.u32(), reader.u16()))
    assert [entry[0] for entry in slots[:mid_count]] == [p["bulletPatternId"] for p in mid["bulletPatterns"]]
    decoded_wave_counts = []
    for expected_wave in expected["waves"]:
        assert reader.u16() == expected_wave["waveNumber"]
        enemy_count = reader.u32()
        decoded_wave_counts.append(enemy_count)
        for enemy_index in range(enemy_count):
            enemy = expected_wave["enemies"][enemy_index]
            assert reader.u16() == enemy["enemyId"]
            assert reader.u64() == enemy["spawnIntervalFrames"]
            assert reader.i32() == round(enemy["spawnX"] * 10)
            assert reader.i32() == round(enemy["spawnY"] * 10)
            assert reader.u16() == enemy["moveDirection"]
            assert reader.u16() == enemy["bulletPrefabId"]
            assert reader.u16() == enemy["normalBulletMethodId"]
    assert decoded_wave_counts[mid["appearWave"] - 1] == 0
    assert reader.u32() == 0x53504331
    assert reader.u16() == mid_count
    for pattern in mid["bulletPatterns"]:
        assert reader.u8() == int(pattern["isSpellCard"])
        assert reader.text() == pattern["spellCardName"]
        assert reader.i32() == round(pattern["spellTimeLimitSeconds"] * 1000)
        assert reader.u32() == pattern["spellBonusScore"]
        assert reader.u32() == pattern["spellTimeoutHpPercent"]
        assert reader.u32() == pattern["spellCutInFrames"]
        assert reader.i32() == round(pattern["spellCutInAlpha"] * 1000)
        assert reader.i32() == pattern["spellCutInSortingOrder"]
    boss = expected["boss"]
    assert reader.u32() == 0x424F5331
    assert reader.u8() == int(boss["enabled"])
    assert reader.u32() == boss["bossId"]
    assert reader.u32() == boss["hp"]
    assert reader.u16() == boss["hpGaugeCount"]
    boss_count = reader.u16()
    assert boss_count == len(boss["bulletPatterns"])
    for pattern in boss["bulletPatterns"]:
        assert reader.u32() == pattern["bulletPatternId"]
        assert reader.u16() == pattern["hpGaugeNumber"]
        assert reader.u32() == pattern["hpPercentThreshold"]
        assert reader.u16() == pattern["movePatternId"]
        assert reader.u8() == int(pattern["isSpellCard"])
        assert reader.text() == pattern["spellCardName"]
        assert reader.i32() == round(pattern["spellTimeLimitSeconds"] * 1000)
        assert reader.u32() == pattern["spellBonusScore"]
        assert reader.u32() == pattern["spellTimeoutHpPercent"]
        assert reader.u32() == pattern["spellCutInFrames"]
        assert reader.i32() == round(pattern["spellCutInAlpha"] * 1000)
        assert reader.i32() == pattern["spellCutInSortingOrder"]
    assert reader.u32() == 0x50424831
    assert reader.u16() == len(mid["bulletPatterns"])
    for pattern in mid["bulletPatterns"]:
        assert reader.u8() == int(pattern["overrideBulletLifetime"])
        assert reader.i32() == round(pattern["bulletLifetimeSeconds"] * 1000)
    assert reader.u16() == len(boss["bulletPatterns"])
    for pattern in boss["bulletPatterns"]:
        assert reader.u8() == int(pattern["overrideBulletLifetime"])
        assert reader.i32() == round(pattern["bulletLifetimeSeconds"] * 1000)
    assert reader.offset == len(data)


def verify_materialized(stage: dict, dialogues: list[dict]) -> None:
    expected_assets = text_assets(stage, dialogues) | prefab_assets() | scene_assets()
    for relative_path, expected_content in expected_assets.items():
        actual_content = (ROOT / relative_path).read_text(encoding="utf-8")
        if actual_content != expected_content:
            raise AssertionError(f"Materialized text differs from builder-derived output: {relative_path}")
    all_guids: dict[str, list[str]] = {}
    for meta_path in (ROOT / "Assets").rglob("*.meta"):
        match = re.search(r"^guid: ([0-9a-f]{32})$", meta_path.read_text(encoding="utf-8"), re.MULTILINE)
        if match:
            all_guids.setdefault(match.group(1), []).append(str(meta_path.relative_to(ROOT)))
    expected_guids = set(GUIDS.values())
    expected_guids.update(
        sprite_guid(character, kind, index)
        for character, kinds in (("C", ("front", "side_left", "back", "dialog", "familiar")),
                                 ("E", ("front", "side_left", "dialog")))
        for kind in kinds
        for index in range(6 if kind == "dialog" else (1 if kind == "familiar" else 4))
    )
    for guid in expected_guids:
        paths = all_guids.get(guid, [])
        if len(paths) != 1:
            raise AssertionError(f"Expected one owner for GUID {guid}, found: {paths}")
    stage02 = (ROOT / "Assets/Scenes/Stage02.unity").read_text(encoding="utf-8")
    if stage02.count("  nextStageSceneName: Stage03\n") != 1:
        raise AssertionError("Stage02 does not transition uniquely to Stage03")
    stage02_anchors = set(re.findall(r"^--- !u!\d+ &(\d+)$", stage02, re.MULTILINE))
    stage03 = (ROOT / "Assets/Scenes/Stage03.unity").read_text(encoding="utf-8")
    stage03_anchors = set(re.findall(r"^--- !u!\d+ &(\d+)$", stage03, re.MULTILINE))
    if stage03_anchors != stage02_anchors:
        raise AssertionError("Stage03 scene object/fileID structure differs from its Stage02 template")
    base_guids = set(re.findall(r"guid: ([0-9a-f]{32})", stage02))
    stage03_guids = set(re.findall(r"guid: ([0-9a-f]{32})", stage03))
    for guid in stage03_guids - base_guids:
        if len(all_guids.get(guid, [])) != 1:
            raise AssertionError(f"New Stage03 scene reference has no unique asset owner: {guid}")
    required_scene_lines = {
        f"  bossCPrefab: {{fileID: 8068394425480090011, guid: {GUIDS['boss_c_prefab']}, type: 3}}\n",
        f"  bossEPrefab: {{fileID: 8068394425480090011, guid: {GUIDS['boss_e_prefab']}, type: 3}}\n",
        f"  finalBossDialoguePortrait: {{fileID: 21300000, guid: {sprite_guid('C', 'dialog', 0)}, type: 3}}\n",
        "  stageFileName: Stage03.bytes\n",
        f"  fallbackStageDefinition: {{fileID: 11400000, guid: {GUIDS['stage_definition']}, type: 2}}\n",
        "  nextStageSceneName:\n",
    }
    for line in required_scene_lines:
        if stage03.count(line) != 1:
            raise AssertionError(f"Stage03 scene wiring is missing or duplicated: {line.strip()}")
    debug_scene = (ROOT / "Assets/Scenes/DebugScene.unity").read_text(encoding="utf-8")
    debug_required = {
        f"  bossCPrefab: {{fileID: 8068394425480090011, guid: {GUIDS['boss_c_prefab']}, type: 3}}\n",
        f"  bossEPrefab: {{fileID: 8068394425480090011, guid: {GUIDS['boss_e_prefab']}, type: 3}}\n",
        f"  stage03BackgroundTexture: {{fileID: 2800000, guid: {GUIDS['background']}, type: 3}}\n",
        "  stage03NormalBgm: {fileID: 8300000, guid: 8ff738962ebc7c4b89166fe6b91bcc95, type: 3}\n",
        "  stage03BossBgm: {fileID: 8300000, guid: 5e972cb24af30d1a7a473fc7b425f804, type: 3}\n",
    }
    for line in debug_required:
        if debug_scene.count(line) != 1:
            raise AssertionError(f"DebugScene Stage03 catalog is missing or duplicated: {line.strip()}")
    build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
    build_entry = ("  - enabled: 1\n    path: Assets/Scenes/Stage03.unity\n"
                   f"    guid: {GUIDS['stage_scene']}\n")
    if build_settings.count(build_entry) != 1:
        raise AssertionError("EditorBuildSettings does not contain one enabled Stage03 scene")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--print-patch", action="store_true")
    parser.add_argument("--print-prefab-patch", action="store_true")
    parser.add_argument("--print-scene-patch", action="store_true")
    parser.add_argument("--write-binary", action="store_true")
    parser.add_argument("--verify-existing-binary", action="store_true")
    parser.add_argument("--verify-materialized", action="store_true")
    args = parser.parse_args()
    source = BUILDER.read_text(encoding="utf-8")
    stage = parse_stage(source)
    dialogues = parse_dialogues(source)
    if args.print_patch:
        print(emit_patch(text_assets(stage, dialogues)), end="")
    if args.print_prefab_patch:
        print(emit_patch(prefab_assets()), end="")
    if args.print_scene_patch:
        print(emit_patch(scene_assets()), end="")
    if args.write_binary:
        data = write_binary(stage)
        verify_binary(data, stage)
        destination = ROOT / "Assets/StreamingAssets/Stage03.bytes"
        destination.write_bytes(data)
        print(f"wrote and verified {destination.relative_to(ROOT)} ({len(data)} bytes)")
    if args.verify_existing_binary:
        destination = ROOT / "Assets/StreamingAssets/Stage03.bytes"
        data = destination.read_bytes()
        verify_binary(data, stage)
        print(f"verified {destination.relative_to(ROOT)} ({len(data)} bytes)")
    if args.verify_materialized:
        verify_materialized(stage, dialogues)
        print("verified Stage03 text assets, prefab wiring, GUID ownership, and Stage02 transition")
    if not (args.print_patch or args.print_prefab_patch or args.print_scene_patch or args.write_binary
            or args.verify_existing_binary or args.verify_materialized):
        print(json.dumps({
            "stage": stage["stageNumber"],
            "waves": len(stage["waves"]),
            "midBossPatterns": len(stage["midBoss"]["bulletPatterns"]),
            "bossPatterns": len(stage["boss"]["bulletPatterns"]),
            "dialogues": [len(item["entries"]) for item in dialogues],
        }, ensure_ascii=False))


if __name__ == "__main__":
    main()
