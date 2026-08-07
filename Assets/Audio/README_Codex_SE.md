# Codex生成SE

2026-08-04に、FFmpegの数式波形合成で本プロジェクト向けに生成した効果音です。
外部の音源、録音素材、サンプルパックは使用していません。

## Player / Item

- `se_player_hit.wav`: 被弾
- `se_player_respawn.wav`: 復帰
- `se_invincibility_end.wav`: 復帰無敵終了
- `se_player_bullet_hit.wav`: 自機弾ヒット（ゲーム内で連打制限あり）
- `se_item_power.wav`: Power取得
- `se_item_score.wav`: Score取得
- `se_item_bomb.wav`: Bomb取得
- `se_graze.wav`: Graze（ゲーム内で連打制限あり）

## Boss / Stage

- `se_midboss_defeat.wav`: 中ボス撃破
- `se_boss_appear.wav`: ボス登場
- `se_boss_phase.wav`: ボスフェーズ移行・ゲージ破壊
- `se_boss_c_spark_charge.wav`: BossC正面レーザーの上昇チャージ音
- `se_boss_c_spark_fire.wav`: BossC正面レーザーの機械式照射音
- `se_spell_start.wav`: スペルカード開始
- `se_spell_timer_warning.wav`: 残り5秒カウント
- `se_spell_capture.wav`: スペルカード取得
- `se_spell_fail.wav`: スペルカード失敗・時間切れ
- `se_stage_start.wav`: ステージ開始
- `se_stage_clear.wav`: ステージクリア
- `se_game_over.wav`: ゲームオーバー

## UI / Event

- `se_pause_open.wav`: ポーズ開始
- `se_pause_close.wav`: ポーズ解除
- `se_dialogue_advance.wav`: 会話送り
- `se_mother_arrival.wav`: カーチャン登場
- `se_mother_depart.wav`: カーチャン退場
- `se_mother_reward.wav`: カーチャン報酬
- `se_ending_result.wav`: 体験版エンディング結果表示

## Import settings

- WAV / PCM 16-bit
- 44.1 kHz
- Mono
- Unityでは短いSEとしてDecompress On Load、Preload Audio Dataを使用
