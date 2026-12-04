<div align="center">

<img src="secrandom-icon-paper.png" width="128" height="128" alt="VeriRandom" />

# VeriRandom

**授業やチームで使える、設定可能な抽選フロー、履歴管理、検証可能な抽選記録を備えたランダム抽選ツール。**

[![GitHub Issues](https://img.shields.io/github/issues-search/WinFunan/VeriRandom?query=is%3Aopen&style=for-the-badge&color=00b4ab&logo=github&label=Issues)](https://github.com/WinFunan/VeriRandom/issues)
[![Latest Release](https://img.shields.io/github/v/release/WinFunan/VeriRandom?style=for-the-badge&color=00b4ab&label=Latest%20Release)](https://github.com/WinFunan/VeriRandom/releases/latest)
[![Pre-release](https://img.shields.io/github/v/release/WinFunan/VeriRandom?include_prereleases&style=for-the-badge&label=Pre-release)](https://github.com/WinFunan/VeriRandom/releases)
[![Last Update](https://img.shields.io/github/last-commit/WinFunan/VeriRandom?style=for-the-badge&color=00b4ab&label=Last%20Update)](https://github.com/WinFunan/VeriRandom/commits/master)
[![Downloads](https://img.shields.io/github/downloads/WinFunan/VeriRandom/total?style=for-the-badge&color=00b4ab&label=Downloads)](https://github.com/WinFunan/VeriRandom/releases)

[![QQ Group](https://img.shields.io/badge/-QQ%20Group%20%7C%20768421833-blue?style=for-the-badge&logo=QQ)](https://qm.qq.com/q/EvhyCJWqCA)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg?style=for-the-badge)](../LICENSE)

**言語** [ [简体中文](../README.md) | [English](README_EN.md) | **日本語** ]

</div>

> [!IMPORTANT]
> 本製品は SecRandom のオープンソースフォークであり、SecRandom 本体とは見なされません

> [!NOTE]
> VeriRandom は GNU GPLv3 で公開されています。ソースコードの変更と再配布は可能ですが、派生物も GNU GPLv3 で公開する必要があります。
>
> 本ブランチは上流のアカウントクラウドバックアップを提供しません。通常抽選の証明は本ブランチ独自の立会いサービスが検証・保存し、送信するかどうかは利用者が選べます。

## VeriRandom

VeriRandom は、授業、チーム、イベント、意思決定などの場面で公平な抽選を行うためのアプリケーションです。

## 本ブランチ独自の機能

以下は、上流の SecRandom に対して本ブランチが追加した機能です。これ以降の節は両プロジェクト共通の動作を説明します。

1. **NIST Beacon の外部エントロピー源と Up/Own 二重チェーン証明** — 権威ある外部ビーコンを抽選の種にでき、進行役が独自のエントロピーを注入できません。Up チェーンのノードは上流へ移行した後も読み取り可能です。
2. **証明の信頼度評価** — チェーンの整合性、タイムスタンプ、サーバー受領証、人的な時刻の裏付けのうち、利用者が信頼する情報源を選ぶと、説明可能なレポートを生成します。
3. **TSA タイムスタンプを個別に無効化できる** — 無効にするとビーコン周期のアンカーへの影響を説明するダイアログが出ます。プライバシーページでは、タイムスタンプ要求が匿名化された情報を WoTrus に送ることを明示しています。
4. **越境データ移転のゲート、既定では何も送信しない** — SECTL へ送信し得る経路はすべて一つのゲートを通ります。通常抽選の証明は利用者が選んだ場合だけ送信され、送信先は本ブランチ独自の立会いサービスです。
5. **より保守的なプライバシー既定値** — 新規インストールではテレメトリとオンラインステータスの両方が無効です。
6. **分離署名による設定の改ざん防止** — 秘密鍵は進行役の信頼できる端末に残り、抽選機は公開鍵だけを持ちます。改ざんされたポリシーは起動時に拒否され、公開鍵の指紋を照合できます。
7. **TOTP を単独で使用できるが、実質は画面側の制限のみ** — TOTP 単独の検証が再び利用できます。代償として TOTP シークレットは本機のデータディレクトリに可読状態で保存されるため、そのファイルを読める人は有効なコードを生成できます。つまり UI 上の誤操作は防げますが、すでにファイルへアクセスできる攻撃者は防げません。この組み合わせが初めて可能になったときにダイアログで警告し、検証ウィンドウでも毎回同じ注意を表示します。実際に人を止める保護が必要なら「選択したすべての方式を要求」を維持するか、TOTP に USB キーを併用してください。モードを戻すかパスワードを削除すると、可読シードは削除されます。
8. **独立した製品アイデンティティ** — 独自のプログラム名、インストール先、`verirandom://` スキーム、単一インスタンス名、インストーラー ID を持ち、同一端末で SecRandom と共存できます。旧 `secrandom://` スキームは任意で有効化します。
9. **クイック抽選の 2 つの改善** — クイック抽選を閉じた後に直前のウィンドウへフォーカスを戻し、ビーコンのパルスを事前取得して待ち時間をなくせます。
10. **証明の再現** — 証明を手元の名簿と突き合わせてローカルで再現し、再計算した氏名を表示結果と比較します。上流の検証では行われない確認です。
11. **乱数ページ** — 指定した範囲で生の乱数を生成し、その場で独自の証明記録を書き出します。後から検証できない情報源（random.org、ローカル CSPRNG）が混ざった場合はその場で警告します。
12. **教材マーカー** — 本アプリが生成した QR コードをスライドに貼っておくと、そのスライドを表示したときに QR に書かれた設定で自動的に抽選が始まります。プレゼンターはページを送るだけです。
13. **証明の詳細** — 検証画面と同じ公開パラメーターを表示します。これはファイル自身の主張であり、ローカルで確認した結論ではないことを明記しています。
14. **サイズ変更できる結果カード** — 浮動する結果カードは四辺・四隅からドラッグしてサイズを変更でき、サイズを記憶し、タッチにも対応します。
15. **独自の立会いサービスと参考記録** — 通常抽選の証明は、本ブランチ独自の立会いサービスへ送って再検証と署名を受けられます（既定では送信せず、いつでも無効化できます）。外部乱数源を有効にすると、公開パルスと突き合わせられる参考記録も併せて保存します。正式モードは同じサービスのオンライン抽選を使用するようになり、サービスが匿名リクエストを固定し、乱数材料を生成して結果を計算し、証明を署名します。UI では「オンライン抽選」と表示されます。

## 機能

### 抽選ワークフロー

- **点呼**: 通常のランダム抽選、履歴バランス抽選、重複制御に対応します。
- **クイック抽選**: 独立したフローティングウィンドウから、生徒をすばやく抽選します。
- **抽選会**: 賞品ルーレットと在庫抽選に対応し、生徒と賞品を個別に管理します。
- **豊かな演出**: アニメーション、結果、音声、音楽、通知を統一設定で管理し、通知失敗時のフォールバックに対応します。
- **教材マーカー**: 本アプリが生成した QR コードをスライドに貼っておくと、そのスライドを表示したときに QR に書かれた設定で自動的に抽選が始まります。プレゼンターはページを送るだけで、ボタンを押す必要はありません。リスト、人数、タイミング（遅延、または次のボタン操作待ち）、アニメーションと読み上げの設定がすべてコードに入っているため、同じ教材を別のパソコンでも使えます。授業ごとに「新しい授業を開始」を一度押せば再び有効になり、同じスライドは 1 授業につき 1 回だけ動作します。画面の読み取りはキー操作の後に一度だけで、静止中は読み取らず、フレームは保存も送信もされません。
- **サイズ変更できる結果カード**: 結果カードは四辺・四隅からドラッグしてサイズを変更でき、変更したサイズは記憶されます。ドラッグとサイズ変更はマウスとタッチの両方に対応します。

### 公平性とリスト管理

- 履歴回数、抽選間隔、グループ、性別などに基づいて重みを動的に調整し、重複と分布の偏りを抑えます。
- 安定した内部識別子で履歴を管理します。学籍番号、ID、名前は表示情報のみです。
- 複数の生徒リストと賞品プール、および `.xlsx`、`.xls`、`.csv` のインポート、マッピング、プレビューに対応します。
- すべての抽選ラウンドの履歴を保存し、確認しやすくします。

### 抽選結果の再確認

- 抽選ごとに証明記録ファイルを自動保存します。
- 乱数ページでは指定した範囲で生の乱数を生成し、その場で独自の証明記録を書き出します。記録された原データから後で同じ値を再計算できます。
- 再現ウィンドウで証明を選ぶと、検証画面と同じ公開パラメーターを表示できます。入力コミットメント、監査コミットメント、乱数材料、候補プールの規則、抽出方式、平均間隔の保護、share-debt のパラメーターなどです。ダイアログの冒頭に、これらは証明ファイル自身の主張であり、信頼性は評価と再現結果と併せて判断すべきであることを明記しています。
- サーバーを抽選に参加させ、立ち会わせるかどうかを選択できます。
- 結果はローカルで再現できるほか、送信後は立会いサービス側でも検証できます。

### データ、プライバシー、セキュリティ

- 設定、リスト、履歴はすべてインポート、エクスポート、バックアップ、復元に対応します。
- バックアップにはリスト、履歴、抽選証明、画像、音声を含められますが、パスワードなどのセキュリティ情報は含まれません。
- パスワード、TOTP、USB メモリによる保護で重要な操作を守り、検証が必要な操作を設定できます。

### 検証の境界

| モード | できること | 証明できないこと |
|---|---|---|
| オフライン証明 | 完了した抽選プロセスを再確認する。事後の改変・削除・チェーンの作り直しは検出できる | 抽選**前**にローカルプログラム、乱数種、名簿が変更されていないことは証明できず、事前に何度も試して結果を選ぶことも排除できない |
| オンライン立会い | サーバーがロックした後の抽選フローを保護する | 名簿が真正かつ完全で、送信前に絞り込まれていないことを証明できない |

補足：

- 抽選ごとにローカルで再現可能な証明を即座に保存します。送信を有効にすると、同じ証明を本ブランチの立会いサービスへ送って再検証と署名を受けます（送るのは匿名化されたダイジェストのみで、名簿や抽選内容は送りません）。第三者タイムスタンプが有効な間（既定）は、証明のダイジェストがタイムスタンプ局にも送られます
- ローカルの証明は追記型ハッシュチェーンとして保存されるため、削除や改変は欠落として残ります。立会いサービスは端末ごとに確認したチェーン先頭を記憶するので、ローカル証明を全て消して作り直すとチェーン位置の後退として報告されます
- 証明は使用した名簿の「レコード ID → 氏名・学籍番号・グループ」の対応ダイジェストを約束するため、抽選**後**に名簿を書き換えて当選レコードを別人に向ける行為は検出できます
- **抽選前**の名簿の絞り込み（先に生徒を削除・無効化してから抽選する）は証明できません。ダイジェストは抽選時点の名簿しか対象にしないためです。これに対応するには「抽選前に第三者へ名簿を確認させる」流れが必要で、現在は実装していません

## 技術の変遷

| バージョン | 技術スタック | 段階 |
| --- | --- | --- |
| v1 | Python + PyQt5 + qfluentwidgets | 初代デスクトップ実装 |
| v2 | Python + PySide6 + qfluentwidgets | Qt スタックの進化 |
| **v3** | **C# + Avalonia + FluentAvalonia** | 抽選、検証、デスクトップ連携を継続的に発展させる .NET デスクトップ再構築 |

## 本リポジトリのダウンロードと更新

- [GitHub Releases](https://github.com/WinFunan/VeriRandom/releases) で本フォークのリリースパッケージと変更履歴を提供しています。

## 上流のダウンロードと更新

- [GitHub Releases](https://github.com/SECTL/SecRandom/releases) で上流のリリースパッケージと変更履歴を提供しています。
- [上流の公式ダウンロードページ](https://stk.sectl.cn/SecRandom) から上流の最新版ダウンロード入口を利用できます。
- 自動更新では、配置前に署名付きリリースマニフェストと成果物の長さ・ハッシュを検証します。インストールの詳細は各リリースに含まれるパッケージと説明を参照してください。

## ライセンスと第三者通知

- VeriRandom は [GNU GPLv3](../LICENSE) で公開されています。
- コントリビューションには[コントリビューターライセンス契約](../CLA.md)（v1.0、2026 年 11 月 1 日発効）が適用され、Pull Request 内で署名します。本 CLA は著作権の譲渡ではなく利用許諾であり、あなたの著作権および第三者に対する GPLv3 上の権利は保持され、公開済みバージョンのライセンスは変わりません。
- 第三者コンポーネント、著作権情報、配布審査に関する注記は [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md) を参照してください。
- 履歴に基づく重み付けと候補者フィルターは、同じ人の連続選出を減らし、長期的な分布を改善するためのものです。現実の名簿、ルール、運用手順を管理する代わりにはならず、それらをソフトウェアで検証できるとは主張しません。

## 貢献者と特別な謝辞

<a href="https://github.com/WinFunan/VeriRandom/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=WinFunan/VeriRandom" alt="VeriRandom contributors" />
</a>

<a href="https://github.com/SECTL/SecRandom/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=SECTL/SecRandom" alt="SecRandom contributors" />
</a>

VeriRandom と SecRandom にコードの提供、問題報告、ドキュメント改善、フィードバックを寄せてくださるすべての貢献者に感謝します。アバターは GitHub の貢献者データから動的に生成され、クリックすると完全な統計を[本リポジトリの GitHub 貢献者ページ](https://github.com/WinFunan/VeriRandom/graphs/contributors)または[上流の GitHub 貢献者ページ](https://github.com/SECTL/SecRandom/graphs/contributors)で確認できます。

## 本リポジトリのサポートとコミュニティ

- [QQ グループ 768421833](https://qm.qq.com/q/EvhyCJWqCA)
- [メール](mailto:love-code-yeyixiao@outlook.com)
- [Bilibili](https://space.bilibili.com/510993086)
- [問題を報告する](https://github.com/WinFunan/VeriRandom/issues)
- [日本語の貢献ガイド](CONTRIBUTING_JA.md)

## 上流リポジトリのサポートとコミュニティ

- [Afdian で上流を支援する](https://afdian.com/a/lzy0983)
- [メール](mailto:lzy.12@foxmail.com)
- [QQ グループ 833875216](https://qm.qq.com/q/iWcfaPHn7W)
- [QQ チャンネル](https://pd.qq.com/s/4x5dafd34?b=9)
- [Bilibili](https://space.bilibili.com/520571577)
- [問題を報告する](https://github.com/SECTL/SecRandom/issues)
- [SecRandom 公式ドキュメント](https://secrandom.sectl.cn/doc/overview.html)
- [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/SECTL/SecRandom)
- [簡体字中国語の貢献ガイド](https://github.com/SECTL/SecRandom/CONTRIBUTING.md)


**Copyright © 2025-2026 WinFunan**

**Copyright © 2025-2026 SECTL**
