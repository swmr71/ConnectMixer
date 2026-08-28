# ConnectMixer

[![CI](https://github.com/swmr71/ConnectMixer/actions/workflows/ci.yml/badge.svg)](https://github.com/swmr71/ConnectMixer/actions/workflows/ci.yml)

現場での疑似インカム運用向け、Windows 用リアルタイム音声ルーティング・ミキサー。
**12入力 × 4出力**のマトリクスルーティングと、入力chごとのコンプレッサーを備える。

VoiceMeeter Banana/Potato ではチャンネル数が足りないケースを想定して自作したもの。

## 特徴

- WASAPI（共有モード）による低遅延なキャプチャ／レンダー
- 12入力 × 4出力のルーティングマトリクス（多対多ミックス可能）
- 入力chごとのコンプレッサー（GUI でパラメータ調整可能、「激つよ / 標準 / OFF」プリセット付き）
- ch ごとの Gain / Mute / Solo / ピークメーター / ゲインリダクション表示
- バスごとのマスターフェーダー・Mute・ピークメーター
- ルーティングと全設定の JSON プリセット保存／読込（終了時の状態は自動保存され、次回起動時に復元）
- OBS との併用を想定（バスを OBS のソースとして取り込む）

## 必要環境

- Windows 10 / 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)（ビルド時のみ。リリース版 zip は自己完結型）

## ビルドと実行

```bash
dotnet build ConnectMixer.sln -c Release
```

```bash
dotnet run --project src/ConnectMixer.App
```

テスト:

```bash
dotnet test tests/ConnectMixer.Core.Tests/ConnectMixer.Core.Tests.csproj
```

## プロジェクト構成

| プロジェクト | 内容 |
|---|---|
| `src/ConnectMixer.Core` | コンプレッサー、ルーティングマトリクス、ミキシングエンジン、プリセット。UI・デバイス I/O 非依存 |
| `src/ConnectMixer.App` | WPF アプリ本体。WASAPI デバイス I/O と GUI |
| `tests/ConnectMixer.Core.Tests` | Core の単体テスト（xUnit） |

## リリース

`v*` タグを push すると GitHub Actions が win-x64 の自己完結型 zip をビルドし、Release に添付する。

```bash
git tag v0.1.0 && git push origin v0.1.0
```

## 仕様

詳細は [docs/spec.md](docs/spec.md) を参照。
