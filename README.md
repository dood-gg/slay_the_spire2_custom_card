# slay_the_spire2_original_card_maker

Source of **slay_the_spire2_original_card_maker**, an unofficial mod for **Slay the Spire 2** that adds cards made by
players with the [dood.gg Original Card Maker](https://dood.gg/en/slay-the-spire-2/original-card-maker/) to the game's
card reward pools.

Not affiliated with, endorsed by, or associated with Mega Crit Games.
Download page (built zip + checksums): <https://dood.gg/en/slay-the-spire-2/mod/>

![A Slay the Spire 2 card reward screen: a card made in the dood.gg Original Card Maker is offered in the
middle, between the official Armaments and Body Slam.](docs/card-reward.webp)

*A card reward during an actual run. The middle card was made in the Original Card Maker; the ones on either
side, Armaments and Body Slam, are official. Rewards are random, so one will not show up every time. Japanese UI.*

![The Slay the Spire 2 card compendium with the mod installed: cards made in the dood.gg Original Card
Maker sit alongside the official ones, under the character they were made for.](docs/card-library.webp)

*The in-game card compendium with the mod installed. Player-made cards (the ones with flat, generated
art) are listed next to the official cards, under the character they were made for. Japanese UI.*

## What it does

- **Brings community cards into a run.** At startup the mod downloads a pack of player-made cards
  (`GET /custom-cards/pack` on dood.gg) and turns each one into a real card: it appears in card
  rewards, shops, transforms and in-combat generation for the character whose colour it was made for.
  At the time of writing the pack is seeded with 35 sample cards made by dood.gg — seven per character,
  weighted toward commons so they actually turn up in a run.
- **Only cards whose author agreed.** The API returns a card only if its author ticked *"allow this
  card and its art to be handed out in the dood mod"*. Card art and free text belong to their authors.
  Authors can delete their own card on the site, and anything reported is taken down — it then
  disappears from the pack at the next launch.
- **Keeps the pack small and chosen.** Up to 12 cards per colour (character) and 100 in total,
  most-liked first. `pinned_ids` in the config forces specific cards in regardless of popularity.
- **Off by default, per run.** Switch it from the main menu (*Original Cards: Off / On*); the first time
  you switch it on you are asked to confirm. The switch applies to runs you **start** afterwards, and
  each run remembers what it was started with — loading an older save does not change that run.
- **Does not spoil your statistics.** A run started with original cards **on** is marked as modded:
  [slay_the_spire2_pick_assist](https://dood.gg/en/slay-the-spire-2/mod/) reads `current_run.json`
  written by this mod and does not upload it. It matches this mod by id, so pair **0.3.0 with
  pick_assist 0.14.1 or later** (0.13.1–0.14.0 only knew the old id `slay_the_spire2_custom_card`, and
  an id they do not know means they upload none of your runs). A run started with original cards
  **off** is an unmodified run and is uploaded as before.
- **Shows them in the compendium.** Loaded cards are always listed under their character in the
  card library, whether the switch is on or off.
- **Speaks the game's languages.** Card text is composed from the effect templates in the game's own
  wording for Japanese, English, Korean, Simplified and Traditional Chinese (other languages get
  English), with the numbers as the game's own `DynamicVar`s — so upgrade previews and
  Strength/Vulnerable calculations are the game's, not ours. Power names come from the game's own
  localization table.
- **Uploads nothing.** The only traffic is fetching the card pack and the card art.
  `{"fetch": false}` in `config.json` stops all network access and the mod runs from its cache.

## Cards in the pack

The pack is live data, so this is a snapshot — taken 2026-12-21 from
`GET https://api.dood.gg/custom-cards/pack?game=slay-the-spire-2`. Call that URL for the current list.
Right now it holds **35 cards** (Ironclad 7 / Silent 7 / Defect 7 / Necrobinder 7 / Regent 7), 35 of them with art. Values in brackets are the upgraded ones; effects are shown in the Original Card Maker's template notation, because the in-game wording is composed by the mod from the game's own effect templates in the player's language.

### Ironclad

| Card | Type | Rarity | Cost | Effects | Keywords |
|---|---|---|---|---|---|
| 傷を抉る | Skill | Common | 0 | loseHp 3 / energy 1 / draw 1(2) | Exhaust |
| 業火薙ぎ | Attack | Common | 2 | damage 10(14) all / apply Vulnerable 1 all | — |
| 血煙の一撃 | Attack | Common | 1 | loseHp 2 / damage 11(15) | — |
| 鉄拳二打 | Attack | Common | 1 | damage 5(7)x2 | — |
| 焼灼 | Skill | Uncommon | 2 | block 11(14) / heal 4(6) | — |
| 鋼の肌 | Power | Uncommon | 1 | gain Plating 3(4) / gain Strength 1 | — |
| 乱打の嵐 | Attack | Rare | 2 | damage 6(7)x3 / block 10 | Exhaust |

### Silent

| Card | Type | Rarity | Cost | Effects | Keywords |
|---|---|---|---|---|---|
| 仕込み毒 | Skill | Common | 1 | apply Poison 3(5) / draw 1 | — |
| 毒粉撒き | Skill | Common | 1 | apply Poison 3(4) all | — |
| 蛇鱗の構え | Skill | Common | 1 | block 5(8) / apply Poison 3(4) | — |
| 霞斬り | Attack | Common | 1 | damage 5(7) / apply Weak 1 / draw 1 | — |
| 抜き足 | Power | Uncommon | 1 | gain Dexterity 1(2) / draw 1 | — |
| 虚を突く | Skill | Uncommon | 0 | energy 1(2) / apply Weak 1(2) / draw 1 | Exhaust |
| 毒牙一閃 | Attack | Rare | 1 | damage 10(15) / apply Poison 4 | Exhaust |

### Defect

| Card | Type | Rarity | Cost | Effects | Keywords |
|---|---|---|---|---|---|
| 蓄電装甲 | Skill | Common | 1 | block 6(9) / energy 1 | Exhaust |
| 連装パルス | Attack | Common | 1 | damage 4(5)x2 / apply Vulnerable 1 | — |
| 予備電源 | Skill | Uncommon | 0 | energy 1 / draw 1(2) | Exhaust |
| 反動推進 | Attack | Uncommon | 2 | block 9(12) / damage 9(12) | — |
| 集束障壁 | Skill | Uncommon | 1 | block 8(11) / gain Focus 1 | — |
| 自己診断 | Skill | Rare | 2 | gain Focus 1 / draw 2(3) | Exhaust |
| 過励起回路 | Power | Rare | 2 | gain Focus 2 / draw 2(3) | — |

### Necrobinder

| Card | Type | Rarity | Cost | Effects | Keywords |
|---|---|---|---|---|---|
| 亡者の盾 | Skill | Common | 1 | block 8(11) | Ethereal |
| 骨片の牙 | Attack | Common | 1 | damage 4(6)x2 / apply Vulnerable 1 | — |
| 怨念の骸鎧 | Power | Uncommon | 1 | gain Plating 3(4) | — |
| 死霊の渦 | Attack | Uncommon | 2 | damage 6(9) all / loseHp 3 | Exhaust |
| 腐臭の霧 | Skill | Uncommon | 1 | apply Weak 1(2) all / apply Vulnerable 1 all | Exhaust |
| 霊視 | Skill | Uncommon | 0 | draw 1(2) | Ethereal |
| 鬼哭 | Attack | Rare | 3 | damage 21(27) all / apply Weak 2 all | Retain |

### Regent

| Card | Type | Rarity | Cost | Effects | Keywords |
|---|---|---|---|---|---|
| 星冠の裁き | Attack | Common | 1 | damage 7(10) / apply Weak 1 / apply Vulnerable 1 | — |
| 星鉄の板金 | Skill | Common | 1 | block 5(8) / gain Plating 3 | — |
| 王笏の一突き | Attack | Common | 0 | damage 4 / gain Vigor 2(4) | — |
| 君臨の構え | Skill | Uncommon | 1 | block 7(10) / apply Weak 1 all | — |
| 恒星の刺突 | Attack | Uncommon | 2 | damage 13(16) / energy 1 / draw 1 | — |
| 王の号令 | Power | Uncommon | 1 | gain Strength 2(3) | — |
| 煌星の斉射 | Attack | Rare | 2 | damage 6(7)x3 all / apply Vulnerable 1 all | Exhaust |

Posted by **dood** (35), all with the mod-distribution box ticked, in Japanese; the mod shows each one in the player's own language. Up to 12 per colour and 100 in total make it into the pack, most-liked first, so anything the community publishes and likes ranks above cards with no votes.

## Install

**Coming from 0.2.x? Delete `mods\slay_the_spire2_custom_card\` first.** 0.3.0 renamed the mod
(`slay_the_spire2_custom_card` → `slay_the_spire2_original_card_maker`), and the game reads every
folder under `mods\`: leaving the old one there loads the same mod twice under two ids and registers
every card twice. **Your settings, loaded cards and art carry over** — they live in
`%APPDATA%\SlayTheSpire2\dood_custom_cards\`, which this release does not touch. (From 0.1.0, the
folder to delete is `mods\DoodCustomCards\`.)

Extract the zip over the game folder so you get `mods\slay_the_spire2_original_card_maker\slay_the_spire2_original_card_maker.dll` and
`slay_the_spire2_original_card_maker.json`, start the game, enable **slay_the_spire2_original_card_maker** under *Mods*, and restart when asked.
Requires game version 0.115.0 or later.

The first launch has no cached pack yet, so cards appear from the **second** launch
(types can only be created while the game is initialising). Upgrading from 0.2.x keeps the cached
pack, so the cards are there from the first launch.

## Files it writes

`%APPDATA%\SlayTheSpire2\dood_custom_cards\`

| file | what |
|---|---|
| `config.json` | `enabled`, `consent_accepted`, `fetch`, `api_base`, `per_color`, `max_cards`, `refresh_hours`, `pinned_ids` |
| `cards.json` | the cached card pack — the cards used at the *next* launch. Rewritten when the mod refreshes |
| `art/<uid>.img` | downloaded card art |
| `runs.json` | run start time → whether original cards were on for that run |
| `current_run.json` | the current run's start time and switch state (read by slay_the_spire2_pick_assist) |

## How it works

- Each card becomes a C# type at startup (`System.Reflection.Emit`, a subclass of
  `DoodCardBase : CardModel`). The generated assembly is handed to
  `ModManager.AssociateAssemblyWithMod`, so the game itself registers the types in `ModelDb.Init` and
  attributes them to this mod; each type is then added to its character's pool with
  `ModHelper.AddModelToPool`. The ModelId is `CARD.DOOD_CC<uuid hex>`, so a save containing a card the
  mod no longer has opens it as the game's own `DeprecatedCard`.
- Effects map 1:1 to the game's commands — damage / block / draw / energy / apply / gain / heal /
  loseHp — through `DynamicVar`s. Keywords are the game's own `CardKeyword`s.
- Card text is merged into the `cards` localization table (`ENTRY.title` / `ENTRY.description`).
- When the switch is off, `CardPoolModel.AllCards` is filtered so these cards never appear in
  rewards, shops, transforms or combat generation.
- Card art is downloaded to `art/` and shown through a Harmony patch on `CardModel.Portrait` /
  `BigPortrait` (those getters are not virtual).
- **Card data is range-checked on the way in** (`CardDef.FromJson`). Every numeric field is clamped to
  the same range the Original Card Maker's form allows — damage 1-99 over 1-9 hits, block / heal / HP loss
  1-99, draw and energy 1-9, debuff and buff stacks 1-20 — for both the base and the upgraded value,
  and fields that are not part of that effect are dropped. `cards.json` is a plain file you can edit,
  so the mod does not trust it: a hand-written `"n": 2000000000` becomes the field's maximum, not two
  billion. The site's API applies the same table before storing a card.

Limitations: cost X means "spend all energy, effect happens once" (not "repeat X times"); upgraded
free text is not shown; curses and status cards never appear in rewards (the game's rule);
colourless cards come from shops and colourless generation. In multiplayer every player needs the
same mod, pack and settings.

## Build

```powershell
.\build.ps1 -Dotnet C:\path\to\dotnet\dotnet.exe [-Install]
```

Needs .NET 9 and a copy of the game: the project references the game's own `sts2.dll`,
`0Harmony.dll` and `GodotSharp.dll` from
`...\Slay the Spire 2\data_sts2_windows_x86_64` (pass `-GameDir` if yours is elsewhere).
Those are not redistributed here, and neither is the built DLL — grab the zip from the download page
above.

The range checks run without the game:

```powershell
cd tests\CardDefCheck
dotnet run -c Release
```

## Reporting a card

Art you own the rights to only: no one else's art, no rips of the game's own assets, no generated
images, nothing inappropriate — the same line Mega Crit's Content Policy draws for mods.
If something slipped through, the card page on dood.gg has a report link; the card is pulled from the
pack and disappears from everyone's game at their next launch.

MIT licensed (see `LICENSE`). Slay the Spire 2 is a trademark of Mega Crit Games.

---

## 日本語

**slay_the_spire2_original_card_maker** は、Slay the Spire 2 の非公式 mod のソースです。
[dood.gg のオリジナルカードメーカー](https://dood.gg/ja/%E3%82%B9%E3%83%AC%E3%82%A4%E3%82%B6%E3%82%B9%E3%83%91%E3%82%A4%E3%82%A22/%E3%82%AA%E3%83%AA%E3%82%B8%E3%83%8A%E3%83%AB%E3%82%AB%E3%83%BC%E3%83%89%E3%83%A1%E3%83%BC%E3%82%AB%E3%83%BC/)
で作られ、作者が配布に同意したカードを、ゲームのカード報酬プールに混ぜます。
Mega Crit Games とは無関係です。配布物（zip とチェックサム）は
[mod のページ](https://dood.gg/ja/%E3%82%B9%E3%83%AC%E3%82%A4%E3%82%B6%E3%82%B9%E3%83%91%E3%82%A4%E3%82%A22/mod/)にあります。

![スレイザスパイア2 のカード報酬画面。公式の「武装」と「ボディスラム」の間に、
オリジナルカードメーカーで作られた「血煙の一撃」が並んでいる](docs/card-reward.webp)

*実際のランのカード報酬画面。中央の「血煙の一撃」がオリジナルカードメーカーで作られたカードで、左右の「武装」「ボディスラム」は
公式のカードです。報酬は抽選なので、毎回出るわけではありません。*

![mod を入れたスレイザスパイア2 の図鑑。公式のカードに混ざって、dood.gg のオリジナルカードメーカーで作られた札が、
作ったときに選んだキャラクターの並びに出ている画面](docs/card-library.webp)

*mod を入れたゲームの図鑑（カード一覧）。公式のカードに混ざって、オリジナルカードメーカーで作られた札（平らな生成画のもの）が
同じキャラクターの並びに出ます。*

- **何をするか**: 起動時にカードの束を取り、1 枚ずつ本物のカードにします。報酬・店・変化・戦闘中の生成に、
  その色（キャラクター）のカードとして出ます。初期の束には dood.gg のサンプル 35 枚（5 キャラに 7 枚ずつ）が入っています。
- **同意したカードだけ**: 作者が「この札と絵を mod で配ってよい」にチェックしたものだけを API が返します。絵と自由入力の文は作者のものです。
- **束の大きさ**: 色ごと 12 枚・全体 100 枚まで、いいねの多い順。`pinned_ids` で特定のカードを必ず入れられます。
- **既定はオフ・ラン単位**: メインメニューの「オリジナルカード: オフ / オン」で切り替え（初回は確認が出ます）。
  切り替えは**次に始めるラン**から効き、各ランは始めたときの状態を覚えています。
- **統計を汚さない**: オリジナルカードを**オン**で始めたランは改変扱いになり、slay_the_spire2_pick_assist が
  `current_run.json` を読んで送信しません。向こうは mod の id で見分けるので、**0.3.0 には pick_assist 0.14.1 以降**を組みます
  （0.13.1〜0.14.0 は旧 id `slay_the_spire2_custom_card` しか知らず、知らない id が入っているとランを 1 件も送りません）。
  **オフ**で始めたランは通常のランとして今までどおり送られます。
- **図鑑に出る**: 読み込んだカードは、オン・オフにかかわらず図鑑のそのキャラクターの並びに出ます。
- **5 言語**: 本文は効果テンプレからゲームと同じ言い回しで組みます（jpn / eng / kor / zhs / zht。他は英語）。
  数はゲームの `DynamicVar` なので、強化の差分色も筋力・脆弱を含めた予告値もゲームが計算します。
- **送信はしません**: 通信はカードの束と絵の取得だけ。`config.json` の `{"fetch": false}` で通信を止められます。

### いま配られているカード

束は生きたデータなので、これは 2026-12-21 時点の写しです（取得元は
`GET https://api.dood.gg/custom-cards/pack?game=slay-the-spire-2`。最新はこの URL で引けます）。
いまは **35 枚**（アイアンクラッド 7 / サイレント 7 / ディフェクト 7 / ネクロバインダー 7 / リージェント 7）で、うち 35 枚に絵があります。括弧は強化後の値です。
効果は**オリジナルカードメーカーのテンプレの記法**で書いています。ゲーム内の文面は mod がゲーム本体の効果テンプレから遊ぶ人の言語で組むので、ここに日本語の文を書くと食い違います。

#### アイアンクラッド

| カード | 種類 | レアリティ | コスト | 効果 | キーワード |
|---|---|---|---|---|---|
| 傷を抉る | スキル | コモン | 0 | loseHp 3 / energy 1 / draw 1(2) | Exhaust |
| 業火薙ぎ | アタック | コモン | 2 | damage 10(14) all / apply Vulnerable 1 all | — |
| 血煙の一撃 | アタック | コモン | 1 | loseHp 2 / damage 11(15) | — |
| 鉄拳二打 | アタック | コモン | 1 | damage 5(7)x2 | — |
| 焼灼 | スキル | アンコモン | 2 | block 11(14) / heal 4(6) | — |
| 鋼の肌 | パワー | アンコモン | 1 | gain Plating 3(4) / gain Strength 1 | — |
| 乱打の嵐 | アタック | レア | 2 | damage 6(7)x3 / block 10 | Exhaust |

#### サイレント

| カード | 種類 | レアリティ | コスト | 効果 | キーワード |
|---|---|---|---|---|---|
| 仕込み毒 | スキル | コモン | 1 | apply Poison 3(5) / draw 1 | — |
| 毒粉撒き | スキル | コモン | 1 | apply Poison 3(4) all | — |
| 蛇鱗の構え | スキル | コモン | 1 | block 5(8) / apply Poison 3(4) | — |
| 霞斬り | アタック | コモン | 1 | damage 5(7) / apply Weak 1 / draw 1 | — |
| 抜き足 | パワー | アンコモン | 1 | gain Dexterity 1(2) / draw 1 | — |
| 虚を突く | スキル | アンコモン | 0 | energy 1(2) / apply Weak 1(2) / draw 1 | Exhaust |
| 毒牙一閃 | アタック | レア | 1 | damage 10(15) / apply Poison 4 | Exhaust |

#### ディフェクト

| カード | 種類 | レアリティ | コスト | 効果 | キーワード |
|---|---|---|---|---|---|
| 蓄電装甲 | スキル | コモン | 1 | block 6(9) / energy 1 | Exhaust |
| 連装パルス | アタック | コモン | 1 | damage 4(5)x2 / apply Vulnerable 1 | — |
| 予備電源 | スキル | アンコモン | 0 | energy 1 / draw 1(2) | Exhaust |
| 反動推進 | アタック | アンコモン | 2 | block 9(12) / damage 9(12) | — |
| 集束障壁 | スキル | アンコモン | 1 | block 8(11) / gain Focus 1 | — |
| 自己診断 | スキル | レア | 2 | gain Focus 1 / draw 2(3) | Exhaust |
| 過励起回路 | パワー | レア | 2 | gain Focus 2 / draw 2(3) | — |

#### ネクロバインダー

| カード | 種類 | レアリティ | コスト | 効果 | キーワード |
|---|---|---|---|---|---|
| 亡者の盾 | スキル | コモン | 1 | block 8(11) | Ethereal |
| 骨片の牙 | アタック | コモン | 1 | damage 4(6)x2 / apply Vulnerable 1 | — |
| 怨念の骸鎧 | パワー | アンコモン | 1 | gain Plating 3(4) | — |
| 死霊の渦 | アタック | アンコモン | 2 | damage 6(9) all / loseHp 3 | Exhaust |
| 腐臭の霧 | スキル | アンコモン | 1 | apply Weak 1(2) all / apply Vulnerable 1 all | Exhaust |
| 霊視 | スキル | アンコモン | 0 | draw 1(2) | Ethereal |
| 鬼哭 | アタック | レア | 3 | damage 21(27) all / apply Weak 2 all | Retain |

#### リージェント

| カード | 種類 | レアリティ | コスト | 効果 | キーワード |
|---|---|---|---|---|---|
| 星冠の裁き | アタック | コモン | 1 | damage 7(10) / apply Weak 1 / apply Vulnerable 1 | — |
| 星鉄の板金 | スキル | コモン | 1 | block 5(8) / gain Plating 3 | — |
| 王笏の一突き | アタック | コモン | 0 | damage 4 / gain Vigor 2(4) | — |
| 君臨の構え | スキル | アンコモン | 1 | block 7(10) / apply Weak 1 all | — |
| 恒星の刺突 | アタック | アンコモン | 2 | damage 13(16) / energy 1 / draw 1 | — |
| 王の号令 | パワー | アンコモン | 1 | gain Strength 2(3) | — |
| 煌星の斉射 | アタック | レア | 2 | damage 6(7)x3 all / apply Vulnerable 1 all | Exhaust |

投稿者は **dood**（35 枚）。いずれも mod での配布に同意済みで、言語は日本語です（表示は遊ぶ人の言語になります）。束に入るのは色ごと 12 枚・全体 100 枚までで、いいねの多い順です。

### 入れ方（0.2.x から上げる人へ）

**先に古い `mods\slay_the_spire2_custom_card\` を消してください。** 0.3.0 で mod の名前が
`slay_the_spire2_custom_card` から `slay_the_spire2_original_card_maker` に変わりました。ゲームは
`mods\` の下のフォルダを全部読むので、古いほうを残すと**同じ mod が id 違いで二重に読み込まれ、同じ札が 2 組登録されます**。
**設定・取り込んだカード・絵はそのまま引き継がれます**（置き場は `%APPDATA%\SlayTheSpire2\dood_custom_cards\` のままで、この版では触りません）。
0.1.0 から上げる人が消すのは `mods\DoodCustomCards\` です。

そのうえで zip をゲームのフォルダに展開（`mods\slay_the_spire2_original_card_maker\`）→ *Mods* で有効化 → 再起動。
**初回の起動には束のキャッシュが無いので、カードは 2 回目の起動から出ます**（型はゲームの初期化中にしか作れないため。
0.2.x から上げた場合はキャッシュが残っているので 1 回目から出ます）。
**値は取り込みのときに範囲で丸めます**（`CardDef.FromJson`）。数の欄はオリジナルカードメーカーの入力欄と同じ範囲
（ダメージ 1〜99 を 1〜9 回、ブロック・回復・HP 喪失 1〜99、ドローとエナジー 1〜9、デバフ・バフ 1〜20）に、
強化後の値も含めて収めます。その効果に無い欄は落とします。`cards.json` は手で書き替えられるファイルなので
mod はその中身を信用せず、手書きの `"n": 2000000000` は上限に丸まります（同じ表をサイトの API も保存前に当てています）。

手元のファイル・仕組み・制限・ビルド方法は上の英語の節と同じです。
