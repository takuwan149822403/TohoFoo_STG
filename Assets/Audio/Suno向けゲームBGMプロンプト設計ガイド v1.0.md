# Suno向けゲームBGMプロンプト設計ガイド v1.0

作成日: 2026年7月
用途: SunoによるオリジナルゲームBGM制作
対象: STG・RPG・ADV等のゲームBGM全般

---

# はじめに

本ガイドは、東方Projectのゲーム音楽から得られた「抽象的な設計思想」を研究し、
SunoでオリジナルゲームBGMを制作するためのプロンプト設計ガイドである。

目的は東方楽曲のコピーではなく、

- 情景を描く音楽
- 演奏主体のゲーム音楽
- プレイヤーがゲーム中に没入できるBGM

を制作することである。

---

# 基本思想

## × 戦闘曲を作る

ではなく

## ○ 情景を描く

ゲーム音楽は

「戦う曲」

ではなく

「その場所を表現する曲」

として考える。

例

地下洞窟
↓
暗い・湿った・未知

↓

音楽

ではなく

地下へ潜っていく体験

↓

音楽

---

# キャラクターを書く

ボス曲の場合

見た目ではなく

人格を書く。

悪い例

・コウモリ少女

良い例

・真面目な門番
・責任感が強い
・主人公を嫌っているわけではない
・使命のため戦う

Sunoは人格を書いた方が曲の方向性が安定する。

---

# プロンプト構成

## ① Scene

最も重要。

例

- 森
- 地底
- 雪山
- 湖
- 天空

さらに

プレイヤーが何を見ているかを書く。

---

## ② Goal

主人公の目的を書く。

例

- 森を抜ける
- 山へ向かう
- 手掛かりを探す
- 神社へ向かう

---

## ③ Character（ボスのみ）

相手の性格を書く。

例

- 厳格
- 優しい
- 狂気
- 無邪気
- 神々しい

---

## ④ Musical Direction

ここで初めて音楽を書く。

例

- memorable melody
- expressive harmony
- dramatic modulation
- melodic bass
- counter melodies

---

## ⑤ Orchestration

### 最重要

音を増やす

ではない。

演奏者を増やす。

厚みは

シンセ

ではなく

演奏で作る。

---

# 演奏密度

重要概念

Performance Density

音数ではない。

演奏人数を増やす感覚。

良い例

ピアノ

↓

ストリングス

↓

木管

↓

ベース

↓

ブラス

↓

ドラム

全員違うことを演奏する。

---

# 音響密度との違い

悪い例

PAD

PAD

PAD

ARP

シンセ

これは

音響密度

である。

求めるものではない。

---

# オーケストレーション

重要。

以下を積極的に書く。

- Every instrument should have its own role.
- Counter melodies.
- Instrumental interaction.
- Complementary musical roles.
- Full frequency spectrum.
- Different tone colours.
- Instruments entering and leaving naturally.

---

# 帯域

低域

中域

高域

全てを使う。

同じ音域に楽器が固まらないようにする。

---

# 音色

重要。

同じ音色が長時間居座らない。

例

ピアノ

↓

フルート

↓

ストリングス

↓

ブラス

↓

ピアノ

担当を変える。

---

# 東方らしいと感じた特徴

研究結果

## メロディ

印象的

歌える

長く続く

---

## コード

明暗が共存する。

荘厳

切ない

神秘

これらが同居する。

---

## 転調

サビ前で

景色が一気に変わるような変調。

J-POP的なサビではない。

---

## ベース

ルートだけ追わない。

独立した旋律を持つ。

---

## ピアノ

主役。

伴奏だけではない。

全音域を使う。

---

## ドラム

推進力。

EDMではない。

ダンスではない。

ゲームを前へ進ませる。

---

# Negative Prompt

重要。

以下は積極的に禁止する。

Avoid:

- EDM layering
- DJ production
- Sidechain pumping
- Supersaw synths
- Trance arpeggiators
- Cinematic trailer music
- Ambient synth beds
- Electronic textures used only for density
- Long synth pads

---

# 特に重要な一文

Increase musical density through independent instrumental performance rather than synthetic layering.

---

Every layer should sound like another musician joining the performance.

---

Musical richness must come from orchestration rather than electronic production.

---

# プロンプトは長ければ良いわけではない

研究結果

3000文字程度でも十分。

重要なのは

説明量

ではなく

設計思想。

---

# Core Prompt運用

推奨

Core Prompt

↓

Stage Prompt

Core Promptは固定。

ステージごとに

Scene

Character

だけ変更する。

---

# 今後研究したい内容

・展開構成

・転調の種類

・楽器受け渡し

・EXボス専用プロンプト

・ラスボス専用プロンプト

・スタッフロール曲

・タイトル曲

---

# Stage3研究成果

## 道中

魔樹海の調べ

採用

方向性

・情景
・探索
・演奏密度
・魔力の樹海

---

## ボス

黒翼の山門

採用

方向性

・真面目な門番
・責任感
・対峙
・使命

---

# v1.0で得られた結論

最も重要なのは

「東方っぽく」

ではない。

ゲーム内で

・何を見ているか

・誰と向き合っているか

・プレイヤーに何を感じさせたいか

これを先に設計し、

その後

メロディ

コード

編曲

Negative Prompt

を書くことで、

Sunoは高い再現性でゲームBGMを生成できる。
