# タブレットの本の仮素材　2026-12-18

以下の16枚は画像生成ツールで作成し、透過PNGを各ページと栞に分割したものです。元絵は変更していません。パスは Assets/YasudaHaruto からの相対指定です。

## ページ

画像は Data/PageView/AI20261218 にあります。ジュモンは既存の説明と飾りを残し、右ページの空欄に重ねました。大全は絵とヒントの文字を含む仮画像です。ゴーストと壁の既存ページはそのままです。生成した3種の未解放版は専用の左ページを参照します。

| 生成画像 | 使用先 | 復旧時の先頭画像の旧GUIDまたは操作 |
|---|---|---|
| AI_Dark.png | Data/PageView/Jumon/PV_Jumon_Dark_R.asset | 末尾の画像を外す |
| AI_Take.png | Data/PageView/Jumon/PV_Jumon_Take_R.asset | 末尾の画像を外す |
| AI_Tooth.png | Data/PageView/Jumon/PV_Jumon_Tooth_R.asset | 末尾の画像を外す |
| AI_Water.png | Data/PageView/Jumon/PV_Jumon_Water_R.asset | 末尾の画像を外す |
| AI_Maestro_L.png | Data/PageView/Obake/PV_Obake_Maestro_L.asset | d5c665ab17830414ca24cdd7d81ffac5 |
| AI_Maestro_R.png | Data/PageView/Obake/PV_Obake_Maestro_R.asset | 0f1c90129097b11409edf1d60172310b |
| AI_Spider_L.png | Data/PageView/Obake/PV_Obake_Spider_L.asset | 8dd384767cf77424a8c1edd591e5197b |
| AI_Spider_R.png | Data/PageView/Obake/PV_Obake_Spider_R.asset | 598f46a1210eb65489da6739b52cd05e |
| AI_Poltergeist_L.png | Data/PageView/GuideResults/PoltergeistPortrait.asset | 7750eeeb05e54e1c9bfa102c7ab9848e |
| AI_Poltergeist_R.png | Data/PageView/GuideResults/PoltergeistNotes.asset | c2772c6b64334c8eabe798436bf184c0 |

左の3ページは見出しが外枠の「オバケ大全」に隠れないよう、先頭画像の配置も調整しました。元に戻す際はマエストロとクモは位置 (0,0)・サイズ (310,360)、ポルターガイストは位置 (12,9)・サイズ (286,336) に戻します。右ページもマエストロとクモは位置 (0,0)・サイズ (310,360) に戻し、ポルターガイストは画像の参照のみを戻します。

## 栞

Resources/BookTabs に置き、Scripts/Book/Validation/UI/BookPageTabs.cs でページIDに対応させました。

| ID | 生成画像 |
|---|---|
| 7 | Icon_AI_Light.png |
| 8 | Icon_AI_Open.png |
| 10 | Icon_AI_Water.png |
| 11 | Icon_AI_Dark.png |
| 12 | Icon_AI_Take.png |
| 13 | Icon_AI_Tooth.png |

元に戻すには上記IDの分岐のみを外すとルーン描画に戻ります。ID 9 の Coron-22 は残してください。全参照を外した後で不要な生成PNGをUnity上で取り除けます。正式版に差し替える場合は各PNGを同名で置き換えて .meta を保持します。

## 並び順

Data/Pages/PD_Jumon_*.asset の m_displayOrder で、におい、水、ボール、開ける、落とす、閉める、火を先頭にしました。以降はバリア、枕、点灯、消灯、Take、Toothです。通信のページIDは変えていません。画像とは独立しており、各 m_displayOrder を 0 にすると従来のID順に戻せます。

## 12月18日追記　見出しと未解放時の表示

- 新たな画像生成はなし。ジュモンの Tooth、Take、Dark、Light、Water、Open は左の2枚目の画像に Heading～.mat を指定し、栞と同じ Icon_AI_～ を表示。元の絵に戻す場合はこのマテリアルを UI/Default に戻す。
- マエストロ、クモ、ポルターガイストの左右に GuidePaper を先頭レイヤーとして追加。上表の「先頭画像」は現在2枚目。栞は背景を拾わないよう PD_Hidden と PD_Obake の m_tabIllustration に各 AI_～_L を指定。
- GuideResults の MaestroHidden、SpiderHidden、PoltergeistHidden にも同じ絵を配置。GuideHidden.mat で壁の未解放画像の「？」部分を再利用し、名前と下の説明を隠す。右のヒントは常に読める。解放後は通常ページを表示。
- 生成画像を外す際は未解放ページと栞の参照も一緒に戻す。PageDecoration.shader は現在の見出しと説明の位置に合わせたため、別のレイアウトでは外すか範囲を再調整する。
