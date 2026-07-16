using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public static class StageBinaryCodec
{
    private const int MaxMidBossPatterns = 5;
    private const int MaxBossPatterns = 8;
    private const float PositionScale = 10f;
    private const uint SpellExtensionMagic = 0x53504331;
    private const uint BossExtensionMagic = 0x424F5331;

    public static StageDefinition Read(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0)
        {
            throw new InvalidDataException("Stage binary is empty.");
        }

        BinaryReader reader = new BinaryReader(new MemoryStream(bytes));
        StageDefinition stage = new StageDefinition
        {
            stageNumber = ReadUInt16(reader),
            totalWaveCount = ReadUInt16(reader),
            midBoss = new MidBossDefinition(),
            boss = new BossDefinition()
        };

        stage.midBoss.enabled = reader.ReadByte() != 0;
        stage.midBoss.appearWave = ReadUInt16(reader);
        stage.midBoss.bossId = ClampUIntToInt(ReadUInt32(reader));
        stage.midBoss.hp = ClampUIntToInt(ReadUInt32(reader));

        int midBossPatternCount = Math.Min((int)ReadUInt16(reader), MaxMidBossPatterns);
        stage.midBoss.bulletPatterns = new List<MidBossBulletPatternDefinition>(midBossPatternCount);

        for (int i = 0; i < MaxMidBossPatterns; i++)
        {
            MidBossBulletPatternDefinition pattern = new MidBossBulletPatternDefinition
            {
                bulletPatternId = ClampUIntToInt(ReadUInt32(reader)),
                hpGaugeNumber = 1,
                hpPercentThreshold = ClampUIntToInt(ReadUInt32(reader)),
                movePatternId = ReadUInt16(reader)
            };

            if (stage.midBoss.enabled && i < midBossPatternCount)
            {
                stage.midBoss.bulletPatterns.Add(pattern);
            }
        }

        stage.waves = new List<StageWaveDefinition>(stage.totalWaveCount);
        for (int waveIndex = 0; waveIndex < stage.totalWaveCount; waveIndex++)
        {
            StageWaveDefinition wave = new StageWaveDefinition
            {
                waveNumber = ReadUInt16(reader),
                enemies = new List<StageEnemyDefinition>()
            };

            uint enemyCount = ReadUInt32(reader);
            if (stage.midBoss.enabled && wave.waveNumber == stage.midBoss.appearWave)
            {
                stage.waves.Add(wave);
                continue;
            }

            wave.enemies.Capacity = enemyCount > int.MaxValue ? int.MaxValue : (int)enemyCount;
            for (uint enemyIndex = 0; enemyIndex < enemyCount; enemyIndex++)
            {
                wave.enemies.Add(new StageEnemyDefinition
                {
                    enemyId = ReadUInt16(reader),
                    spawnIntervalFrames = ClampULongToLong(ReadUInt64(reader)),
                    spawnX = ReadFixedPosition(reader),
                    spawnY = ReadFixedPosition(reader),
                    moveDirection = (StageEnemyMoveDirection)ReadUInt16(reader),
                    bulletPrefabId = ReadUInt16(reader),
                    normalBulletMethodId = ReadUInt16(reader)
                });
            }

            stage.waves.Add(wave);
        }

        ReadSpellCardExtension(reader, stage.midBoss);
        ReadBossExtension(reader, stage);
        return stage;
    }

    public static byte[] Write(StageDefinition stage)
    {
        if (stage == null)
        {
            throw new ArgumentNullException(nameof(stage));
        }

        MemoryStream stream = new MemoryStream();
        BinaryWriter writer = new BinaryWriter(stream);

        stage.totalWaveCount = (ushort)(stage.waves != null ? stage.waves.Count : 0);
        WriteUInt16(writer, stage.stageNumber);
        WriteUInt16(writer, stage.totalWaveCount);
        writer.Write(stage.midBoss != null && stage.midBoss.enabled ? (byte)1 : (byte)0);

        MidBossDefinition midBoss = stage.midBoss ?? new MidBossDefinition();
        WriteUInt16(writer, midBoss.enabled ? midBoss.appearWave : (ushort)0);
        WriteUInt32(writer, midBoss.enabled ? ClampIntToUInt(midBoss.bossId) : 0);
        WriteUInt32(writer, midBoss.enabled ? ClampIntToUInt(midBoss.hp) : 0);

        int patternCount = midBoss.enabled && midBoss.bulletPatterns != null
            ? Math.Min(midBoss.bulletPatterns.Count, MaxMidBossPatterns)
            : 0;
        WriteUInt16(writer, (ushort)patternCount);

        for (int i = 0; i < MaxMidBossPatterns; i++)
        {
            MidBossBulletPatternDefinition pattern = i < patternCount ? midBoss.bulletPatterns[i] : null;
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.bulletPatternId) : 0);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.hpPercentThreshold) : 0);
            WriteUInt16(writer, pattern != null ? pattern.movePatternId : (ushort)0);
        }

        if (stage.waves != null)
        {
            foreach (StageWaveDefinition wave in stage.waves)
            {
                WriteUInt16(writer, wave != null ? wave.waveNumber : (ushort)0);

                bool isMidBossWave = midBoss.enabled && wave != null && wave.waveNumber == midBoss.appearWave;
                if (isMidBossWave || wave == null || wave.enemies == null)
                {
                    WriteUInt32(writer, 0);
                    continue;
                }

                WriteUInt32(writer, (uint)wave.enemies.Count);
                foreach (StageEnemyDefinition enemy in wave.enemies)
                {
                    WriteUInt16(writer, enemy.enemyId);
                    WriteUInt64(writer, ClampLongToULong(enemy.spawnIntervalFrames));
                    WriteFixedPosition(writer, enemy.spawnX);
                    WriteFixedPosition(writer, enemy.spawnY);
                    WriteUInt16(writer, (ushort)enemy.moveDirection);
                    WriteUInt16(writer, enemy.bulletPrefabId);
                    WriteUInt16(writer, enemy.normalBulletMethodId);
                }
            }
        }

        WriteSpellCardExtension(writer, midBoss, patternCount);
        WriteBossExtension(writer, stage.boss);
        writer.Flush();
        return stream.ToArray();
    }

    private static void ReadSpellCardExtension(BinaryReader reader, MidBossDefinition midBoss)
    {
        if (reader.BaseStream.Length - reader.BaseStream.Position < sizeof(uint) + sizeof(ushort))
        {
            return;
        }

        uint magic = ReadUInt32(reader);
        if (magic != SpellExtensionMagic)
        {
            return;
        }

        int patternCount = Math.Min((int)ReadUInt16(reader), MaxMidBossPatterns);
        for (int i = 0; i < patternCount; i++)
        {
            bool isSpellCard = reader.ReadByte() != 0;
            string spellCardName = ReadString(reader);
            float spellTimeLimitSeconds = ReadInt32(reader) / 1000f;
            int spellBonusScore = ClampUIntToInt(ReadUInt32(reader));
            int spellTimeoutHpPercent = ClampUIntToInt(ReadUInt32(reader));
            int spellCutInFrames = ClampUIntToInt(ReadUInt32(reader));
            float spellCutInAlpha = ReadInt32(reader) / 1000f;
            int spellCutInSortingOrder = ReadInt32(reader);

            if (midBoss == null || midBoss.bulletPatterns == null || i >= midBoss.bulletPatterns.Count)
            {
                continue;
            }

            MidBossBulletPatternDefinition pattern = midBoss.bulletPatterns[i];
            pattern.isSpellCard = isSpellCard;
            pattern.spellCardName = spellCardName;
            pattern.spellTimeLimitSeconds = spellTimeLimitSeconds;
            pattern.spellBonusScore = spellBonusScore;
            pattern.spellTimeoutHpPercent = spellTimeoutHpPercent;
            pattern.spellCutInFrames = spellCutInFrames;
            pattern.spellCutInAlpha = spellCutInAlpha;
            pattern.spellCutInSortingOrder = spellCutInSortingOrder;
        }
    }

    private static void WriteSpellCardExtension(BinaryWriter writer, MidBossDefinition midBoss, int patternCount)
    {
        WriteUInt32(writer, SpellExtensionMagic);
        WriteUInt16(writer, (ushort)patternCount);

        for (int i = 0; i < patternCount; i++)
        {
            MidBossBulletPatternDefinition pattern = midBoss.bulletPatterns[i];
            writer.Write(pattern != null && pattern.isSpellCard ? (byte)1 : (byte)0);
            WriteString(writer, pattern != null ? pattern.spellCardName : "");
            WriteInt32(writer, pattern != null ? (int)Math.Round(Math.Max(1f, pattern.spellTimeLimitSeconds) * 1000f) : 99000);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.spellBonusScore) : 0);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.spellTimeoutHpPercent) : 0);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.spellCutInFrames) : 0);
            WriteInt32(writer, pattern != null ? (int)Math.Round(Math.Max(0f, Math.Min(1f, pattern.spellCutInAlpha)) * 1000f) : 0);
            WriteInt32(writer, pattern != null ? pattern.spellCutInSortingOrder : 1700);
        }
    }

    private static void ReadBossExtension(BinaryReader reader, StageDefinition stage)
    {
        if (reader.BaseStream.Length - reader.BaseStream.Position < sizeof(uint) + sizeof(byte))
        {
            return;
        }

        uint magic = ReadUInt32(reader);
        if (magic != BossExtensionMagic)
        {
            return;
        }

        BossDefinition boss = new BossDefinition
        {
            enabled = reader.ReadByte() != 0,
            appearWave = 0,
            bossId = ClampUIntToInt(ReadUInt32(reader)),
            hp = ClampUIntToInt(ReadUInt32(reader)),
            hpGaugeCount = ReadUInt16(reader)
        };

        int patternCount = Math.Min((int)ReadUInt16(reader), MaxBossPatterns);
        boss.bulletPatterns = new List<MidBossBulletPatternDefinition>(patternCount);
        for (int i = 0; i < patternCount; i++)
        {
            boss.bulletPatterns.Add(new MidBossBulletPatternDefinition
            {
                bulletPatternId = ClampUIntToInt(ReadUInt32(reader)),
                hpGaugeNumber = ReadUInt16(reader),
                hpPercentThreshold = ClampUIntToInt(ReadUInt32(reader)),
                movePatternId = ReadUInt16(reader),
                isSpellCard = reader.ReadByte() != 0,
                spellCardName = ReadString(reader),
                spellTimeLimitSeconds = ReadInt32(reader) / 1000f,
                spellBonusScore = ClampUIntToInt(ReadUInt32(reader)),
                spellTimeoutHpPercent = ClampUIntToInt(ReadUInt32(reader)),
                spellCutInFrames = ClampUIntToInt(ReadUInt32(reader)),
                spellCutInAlpha = ReadInt32(reader) / 1000f,
                spellCutInSortingOrder = ReadInt32(reader)
            });
        }

        stage.boss = boss;
    }

    private static void WriteBossExtension(BinaryWriter writer, BossDefinition boss)
    {
        WriteUInt32(writer, BossExtensionMagic);
        writer.Write(boss != null && boss.enabled ? (byte)1 : (byte)0);

        BossDefinition safeBoss = boss ?? new BossDefinition();
        WriteUInt32(writer, safeBoss.enabled ? ClampIntToUInt(safeBoss.bossId) : 0);
        WriteUInt32(writer, safeBoss.enabled ? ClampIntToUInt(safeBoss.hp) : 0);
        WriteUInt16(writer, safeBoss.enabled ? safeBoss.hpGaugeCount : (ushort)1);

        int patternCount = safeBoss.enabled && safeBoss.bulletPatterns != null
            ? Math.Min(safeBoss.bulletPatterns.Count, MaxBossPatterns)
            : 0;
        WriteUInt16(writer, (ushort)patternCount);

        for (int i = 0; i < patternCount; i++)
        {
            MidBossBulletPatternDefinition pattern = safeBoss.bulletPatterns[i];
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.bulletPatternId) : 0);
            WriteUInt16(writer, pattern != null ? pattern.hpGaugeNumber : (ushort)1);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.hpPercentThreshold) : 0);
            WriteUInt16(writer, pattern != null ? pattern.movePatternId : (ushort)0);
            writer.Write(pattern != null && pattern.isSpellCard ? (byte)1 : (byte)0);
            WriteString(writer, pattern != null ? pattern.spellCardName : "");
            WriteInt32(writer, pattern != null ? (int)Math.Round(Math.Max(1f, pattern.spellTimeLimitSeconds) * 1000f) : 99000);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.spellBonusScore) : 0);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.spellTimeoutHpPercent) : 0);
            WriteUInt32(writer, pattern != null ? ClampIntToUInt(pattern.spellCutInFrames) : 0);
            WriteInt32(writer, pattern != null ? (int)Math.Round(Math.Max(0f, Math.Min(1f, pattern.spellCutInAlpha)) * 1000f) : 0);
            WriteInt32(writer, pattern != null ? pattern.spellCutInSortingOrder : 1700);
        }
    }

    private static string ReadString(BinaryReader reader)
    {
        ushort length = ReadUInt16(reader);
        if (length == 0)
        {
            return "";
        }

        byte[] bytes = reader.ReadBytes(length);
        EnsureRead(bytes, length);
        return Encoding.UTF8.GetString(bytes);
    }

    private static void WriteString(BinaryWriter writer, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value ?? "");
        ushort length = bytes.Length > ushort.MaxValue ? ushort.MaxValue : (ushort)bytes.Length;
        WriteUInt16(writer, length);
        writer.Write(bytes, 0, length);
    }

    private static float ReadFixedPosition(BinaryReader reader)
    {
        return ReadInt32(reader) / PositionScale;
    }

    private static void WriteFixedPosition(BinaryWriter writer, float value)
    {
        WriteInt32(writer, (int)Math.Round(value * PositionScale));
    }

    private static ushort ReadUInt16(BinaryReader reader)
    {
        byte[] bytes = reader.ReadBytes(sizeof(ushort));
        EnsureRead(bytes, sizeof(ushort));
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        return BitConverter.ToUInt16(bytes, 0);
    }

    private static uint ReadUInt32(BinaryReader reader)
    {
        byte[] bytes = reader.ReadBytes(sizeof(uint));
        EnsureRead(bytes, sizeof(uint));
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        return BitConverter.ToUInt32(bytes, 0);
    }

    private static int ReadInt32(BinaryReader reader)
    {
        byte[] bytes = reader.ReadBytes(sizeof(int));
        EnsureRead(bytes, sizeof(int));
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        return BitConverter.ToInt32(bytes, 0);
    }

    private static ulong ReadUInt64(BinaryReader reader)
    {
        byte[] bytes = reader.ReadBytes(sizeof(ulong));
        EnsureRead(bytes, sizeof(ulong));
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        return BitConverter.ToUInt64(bytes, 0);
    }

    private static void WriteUInt16(BinaryWriter writer, ushort value)
    {
        WriteEndian(writer, BitConverter.GetBytes(value));
    }

    private static void WriteUInt32(BinaryWriter writer, uint value)
    {
        WriteEndian(writer, BitConverter.GetBytes(value));
    }

    private static void WriteInt32(BinaryWriter writer, int value)
    {
        WriteEndian(writer, BitConverter.GetBytes(value));
    }

    private static void WriteUInt64(BinaryWriter writer, ulong value)
    {
        WriteEndian(writer, BitConverter.GetBytes(value));
    }

    private static void WriteEndian(BinaryWriter writer, byte[] bytes)
    {
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        writer.Write(bytes);
    }

    private static void EnsureRead(byte[] bytes, int expectedLength)
    {
        if (bytes.Length != expectedLength)
        {
            throw new EndOfStreamException("Stage binary ended before all fields could be read.");
        }
    }

    private static int ClampUIntToInt(uint value)
    {
        return value > int.MaxValue ? int.MaxValue : (int)value;
    }

    private static long ClampULongToLong(ulong value)
    {
        return value > long.MaxValue ? long.MaxValue : (long)value;
    }

    private static uint ClampIntToUInt(int value)
    {
        return value < 0 ? 0u : (uint)value;
    }

    private static ulong ClampLongToULong(long value)
    {
        return value < 0 ? 0ul : (ulong)value;
    }
}
