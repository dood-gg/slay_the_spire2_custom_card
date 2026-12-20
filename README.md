# slay_the_spire2_custom_card

Source of **slay_the_spire2_custom_card**, an unofficial mod for **Slay the Spire 2** that adds cards made by
players with the [dood.gg Card Maker](https://dood.gg/en/slay-the-spire-2/card-maker/) to the game's
card reward pools.

Not affiliated with, endorsed by, or associated with Mega Crit Games.
Download page (built zip + checksums): <https://dood.gg/en/slay-the-spire-2/mod/>

## What it does

- **Brings community cards into a run.** At startup the mod downloads a pack of player-made cards
  (`GET /custom-cards/pack` on dood.gg) and turns each one into a real card: it appears in card
  rewards, shops, transforms and in-combat generation for the character whose colour it was made for.
  At the time of writing the pack is seeded with five sample cards (one per character) made by dood.gg.
- **Only cards whose author agreed.** The API returns a card only if its author ticked *"allow this
  card and its art to be handed out in the dood mod"*. Card art and free text belong to their authors.
  Authors can delete their own card on the site, and anything reported is taken down — it then
  disappears from the pack at the next launch.
- **Keeps the pack small and chosen.** Up to 12 cards per colour (character) and 100 in total,
  most-liked first. `pinned_ids` in the config forces specific cards in regardless of popularity.
- **Off by default, per run.** Switch it from the main menu (*Custom Cards: Off / On*); the first time
  you switch it on you are asked to confirm. The switch applies to runs you **start** afterwards, and
  each run remembers what it was started with — loading an older save does not change that run.
- **Does not spoil your statistics.** A run started with custom cards **on** is marked as modded:
  [dood Pick Log](https://dood.gg/en/slay-the-spire-2/mod/) 0.13.1+ reads `current_run.json` written by
  this mod and does not upload it (0.13.0 only knew this mod's earlier id, so pair 0.2.0 with 0.13.1 or later). A run started with custom cards **off** is an unmodified run and is
  uploaded as before.
- **Shows them in the compendium.** Loaded custom cards are always listed under their character in the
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
Right now it holds the five seed cards dood.gg made, one per character. Values in brackets are the
upgraded ones; the in-game wording is composed by the mod from the game's own effect templates.

| Character | Card | Type | Rarity | Cost | Effect | Art |
|---|---|---|---|---|---|---|
| Ironclad | 鉄拳二打 | Attack | Common | 1 | Deal 5 (7) damage twice to one enemy | yes |
| Silent | 仕込み毒 | Skill | Common | 1 | Apply 3 (5) Poison to one enemy, draw 1 card | yes |
| Defect | 集束障壁 | Skill | Uncommon | 1 | Gain 8 (11) Block and 1 Focus | yes |
| Necrobinder | 死霊の渦 | Attack | Uncommon | 2 | Deal 6 (9) damage to all enemies, lose 3 HP. Exhaust | yes |
| Regent | 王の号令 | Power | Uncommon | 1 | Gain 2 (3) Strength | yes |

All five were posted by **dood** with the mod-distribution box ticked, in Japanese; the mod shows each
one in the player's own language. They carry no votes, so anything the community publishes and likes
ranks above them and pushes them out of the per-colour slots.

## Install

Extract the zip over the game folder so you get `mods\slay_the_spire2_custom_card\slay_the_spire2_custom_card.dll` and
`slay_the_spire2_custom_card.json`, start the game, enable **slay_the_spire2_custom_card** under *Mods*, and restart when asked.
Requires game version 0.115.0 or later.

The first launch has no cached pack yet, so cards appear from the **second** launch
(types can only be created while the game is initialising).

## Files it writes

`%APPDATA%\SlayTheSpire2\dood_custom_cards\`

| file | what |
|---|---|
| `config.json` | `enabled`, `consent_accepted`, `fetch`, `api_base`, `per_color`, `max_cards`, `refresh_hours`, `pinned_ids` |
| `cards.json` | the cached card pack — the cards used at the *next* launch. Rewritten when the mod refreshes |
| `art/<uid>.img` | downloaded card art |
| `runs.json` | run start time → whether custom cards were on for that run |
| `current_run.json` | the current run's start time and switch state (read by dood Pick Log) |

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
- When the switch is off, `CardPoolModel.AllCards` is filtered so custom cards never appear in
  rewards, shops, transforms or combat generation.
- Card art is downloaded to `art/` and shown through a Harmony patch on `CardModel.Portrait` /
  `BigPortrait` (those getters are not virtual).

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

## Reporting a card

Art you own the rights to only: no one else's art, no rips of the game's own assets, no generated
images, nothing inappropriate — the same line Mega Crit's Content Policy draws for mods.
If something slipped through, the card page on dood.gg has a report link; the card is pulled from the
pack and disappears from everyone's game at their next launch.

MIT licensed (see `LICENSE`). Slay the Spire 2 is a trademark of Mega Crit Games.

---

## 日本語

**slay_the_spire2_custom_card** は、Slay the Spire 2 の非公式 mod のソースです。
[dood.gg のカードメーカー](https://dood.gg/ja/%E3%82%B9%E3%83%AC%E3%82%A4%E3%82%B6%E3%82%B9%E3%83%91%E3%82%A4%E3%82%A22/%E3%82%AB%E3%83%BC%E3%83%89%E3%83%A1%E3%83%BC%E3%82%AB%E3%83%BC/)
で作られ、作者が配布に同意したカードを、ゲームのカード報酬プールに混ぜます。
Mega Crit Games とは無関係です。配布物（zip とチェックサム）は
[mod のページ](https://dood.gg/ja/%E3%82%B9%E3%83%AC%E3%82%A4%E3%82%B6%E3%82%B9%E3%83%91%E3%82%A4%E3%82%A22/mod/)にあります。

- **何をするか**: 起動時にカードの束を取り、1 枚ずつ本物のカードにします。報酬・店・変化・戦闘中の生成に、
  その色（キャラクター）のカードとして出ます。初期の束には dood.gg のサンプル 5 枚（5 キャラに 1 枚ずつ）が入っています。
- **同意したカードだけ**: 作者が「この札と絵を mod で配ってよい」にチェックしたものだけを API が返します。絵と自由入力の文は作者のものです。
- **束の大きさ**: 色ごと 12 枚・全体 100 枚まで、いいねの多い順。`pinned_ids` で特定のカードを必ず入れられます。
- **既定はオフ・ラン単位**: メインメニューの「カスタムカード: オフ / オン」で切り替え（初回は確認が出ます）。
  切り替えは**次に始めるラン**から効き、各ランは始めたときの状態を覚えています。
- **統計を汚さない**: カスタムカードを**オン**で始めたランは改変扱いになり、dood Pick Log 0.13.1 以降が
  `current_run.json` を読んで送信しません（0.13.0 はそれ以前の mod 名しか知らないので、0.2.0 とは 0.13.1 以降を組みます）。**オフ**で始めたランは通常のランとして今までどおり送られます。
- **図鑑に出る**: 読み込んだカードは、オン・オフにかかわらず図鑑のそのキャラクターの並びに出ます。
- **5 言語**: 本文は効果テンプレからゲームと同じ言い回しで組みます（jpn / eng / kor / zhs / zht。他は英語）。
  数はゲームの `DynamicVar` なので、強化の差分色も筋力・脆弱を含めた予告値もゲームが計算します。
- **送信はしません**: 通信はカードの束と絵の取得だけ。`config.json` の `{"fetch": false}` で通信を止められます。

### いま配られているカード

束は生きたデータなので、これは 2026-12-21 時点の写しです（取得元は
`GET https://api.dood.gg/custom-cards/pack?game=slay-the-spire-2`。最新はこの URL で引けます）。
いまは dood.gg が用意した 5 枚（5 キャラに 1 枚ずつ）だけです。括弧は強化後の値で、
ゲーム内の文面は mod がゲーム本体の効果テンプレから組みます。

| キャラクター | カード | 種類 | レアリティ | コスト | 効果 | 絵 |
|---|---|---|---|---|---|---|
| アイアンクラッド | 鉄拳二打 | アタック | コモン | 1 | 敵 1 体に 5（7）ダメージを 2 回 | あり |
| サイレント | 仕込み毒 | スキル | コモン | 1 | 敵 1 体に毒 3（5）、1 ドロー | あり |
| ディフェクト | 集束障壁 | スキル | アンコモン | 1 | ブロック 8（11）、集中力 1 | あり |
| ネクロバインダー | 死霊の渦 | アタック | アンコモン | 2 | 敵全体に 6（9）ダメージ、体力を 3 失う。消滅 | あり |
| リージェント | 王の号令 | パワー | アンコモン | 1 | 筋力 2（3） | あり |

5 枚とも投稿者は **dood**、言語は日本語で、mod での配布に同意済みです（表示は遊ぶ人の言語になります）。
いいねは 0 なので、利用者が投稿していいねの付いたカードが出てくれば、色ごとの枠から押し出されます。

導入は zip をゲームのフォルダに展開（`mods\slay_the_spire2_custom_card\`）→ *Mods* で有効化 → 再起動。
**初回の起動には束のキャッシュが無いので、カードは 2 回目の起動から出ます**（型はゲームの初期化中にしか作れないため）。
手元のファイル・仕組み・制限・ビルド方法は上の英語の節と同じです。
