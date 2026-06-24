# VisualSpyViewer
![i1](image/visualspylogo.jpg)
通常のビューアーでは表現できないジャイロの情報や、その他様々な便利な情報を表示できるビューアーです。
現在はβリリースで、Switchプロコンおよび Nintendo Switch 2 Pro コントローラー（BLE 63バイト入力レポート）の表示に対応しています。

## 使い方
[Releases](https://github.com/ATForefront/VisualSpyViewer/releases) ページよりWindows版zipファイルがダウンロードできます。
お好みの場所に解凍し、フォルダ内のVisualSpyViewer.exeを実行してください。

![i2](image/vsvconfig.png)

実行すると、画面右上に設定項目があります。
以下の設定以外は現状弄らなくてOKです。

### COMポート指定
VisualSpyが認識されているシリアルポートを入力します。

### FireBird Compatibility Mode
ぼんじりさん作のプロコン型基板、[FireBird](https://bzl.booth.pm/items/4934916)で使用する際にチェックボックスを有効化してください。

上記の設定を行った後、ConnectSerialPortボタンを押すと
ボタンなどの押下表示やジャイロのプレビューを使用できます。

## ビルド方法
Unityでのビルドをサポートしています。
公開しているビルド済バイナリはWindowsのみですが、ご自身でビルドすればLinuxでも動作する可能性があります。

## ライセンス
MITライセンスで公開しています。
このプロジェクトの改善協力は大歓迎です！
