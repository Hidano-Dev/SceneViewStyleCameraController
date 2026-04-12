# Scene View Style Camera Controller

Unity の Game ビュー上で、任意の `Camera` を Scene ビューと同じ操作感で制御できるコンポーネントです。

## Requirements

- Unity 6000.0 (Unity 6) 以降
- Input System パッケージ (`com.unity.inputsystem`) 1.4.0 以降

## Installation

### Unity Package Manager (Git URL)

1. Window > Package Manager を開く
2. 左上の **+** > **Add package from git URL...**
3. 以下を入力:
   ```
   https://github.com/Hidano/SceneViewStyleCameraController.git?path=Assets/SceneViewStyleCameraController
   ```

### npm レジストリ経由

`Packages/manifest.json` に以下を追加:

```json
{
  "scopedRegistries": [
    {
      "name": "your-registry",
      "url": "https://your-registry-url",
      "scopes": ["com.hidano"]
    }
  ],
  "dependencies": {
    "com.hidano.scene-view-style-camera-controller": "1.0.0"
  }
}
```

## Quick Start

1. 任意の GameObject に `SceneViewStyleCameraController` コンポーネントを追加
2. Inspector の **Target Camera** に操作したい `Camera` を割り当て
3. Play モードで実行

## Controls

| 操作 | 入力 |
|------|------|
| オービット（注視点中心の回転） | `Alt` + 左ドラッグ |
| パン（平行移動） | 中ボタンドラッグ |
| ドリー（前後移動） | `Alt` + 右ドラッグ / ホイール |
| ルックアラウンド（FPS 風見回し） | 右ドラッグ |
| フライスルー（自由移動） | 右ドラッグ + `W` `A` `S` `D` `Q` `E` |
| フライスルー加速 | 上記 + `Shift` |
| FoV 変更（構図維持） | `Shift` + ホイール |
| リセット（初期状態に復帰） | `Ctrl` + `R` |

## Inspector Parameters

### Target

| パラメータ | 説明 |
|-----------|------|
| Target Camera | 操作対象の `Camera`。未設定時は警告ログを出力し入力を無視する |

### Pivot

| パラメータ | デフォルト | 説明 |
|-----------|-----------|------|
| Initial Pivot Distance | 10 | 有効化時のピボット点（注視点）までの初期距離 |
| Min Pivot Distance | 0.1 | ドリー/FoV 操作でピボットに近づける最小距離 |

### Sensitivity

感度は 2 つの方法で設定できます:

- **Sensitivity Preset**: `Create > SceneViewCamera > SensitivitySettings` で ScriptableObject を作成し割り当て
- **Inline Sensitivity**: プリセット未設定時に使用されるインラインの感度値

| パラメータ | デフォルト | 説明 |
|-----------|-----------|------|
| Orbit Sensitivity | 0.3 | オービット回転速度 |
| Pan Sensitivity | 0.001 | パン移動速度 |
| Dolly Drag Sensitivity | 0.05 | 右ドラッグでのドリー速度 |
| Dolly Scroll Sensitivity | 1.0 | ホイールでのドリー速度 |
| Look Around Sensitivity | 0.3 | ルックアラウンド回転速度 |
| Fly Move Sensitivity | 5.0 | フライスルー移動速度 |
| Fly Boost Multiplier | 5.0 | Shift 押下時の加速倍率 |
| FoV Sensitivity | 2.0 | FoV 変更速度 |

感度を 0 に設定するとその操作系を無効化できます。

## Notes

- `Time.timeScale` が 0 でも `Time.unscaledDeltaTime` を使用するため正常に動作します
- 対象カメラの `transform` と `fieldOfView` を直接書き換えるため、他のカメラ制御スクリプトとの併用時は競合にご注意ください
- 直交投影カメラ (`orthographic = true`) では FoV 操作は無効化されます

## License

MIT License - 詳細は [LICENSE](LICENSE) を参照してください。
