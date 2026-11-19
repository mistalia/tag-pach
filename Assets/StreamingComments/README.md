# 配信コメント欄

ゲーム画面の右側に、試合を見ている視聴者のコメントを表示するUI。通常コメントと赤スパは同じ欄を流れる。新しいコメントを下に追加し、設定した件数を超えたら古い行から取り除く。

## Sceneへの導入

1. `Prefabs` 内の `CommentPanel` を、使いたいSceneの `Canvas` の子に配置する。
2. Gameビューで位置と大きさを確認する。画面外に出ている場合は、`Rect Transform` のアンカーを右上にして、`Pos X` を `-32`、`Pos Y` を `-32`、`Width` を `340`、`Height` を `420` に戻してから調整する。
3. `CommentPanel` の `Streaming Comment List` で、`Comment Content`、`Comment Row Prefab`、`Super Chat Row Prefab` が設定されていることを確認する。通常はPrefabに設定済み。

`CommentRow` は通常コメント1件分、`SuperChatRow` は赤スパ1件分のPrefab。どちらも投稿時に自動で生成される。

## 仮コメントで確認する

Sceneに置いた `CommentPanel` の `Streaming Comment Preview` をオンにして再生する。初期設定では約2秒ごとに仮コメントが追加され、最大3件が残る。

- `Interval` で投稿間隔、`Messages` で仮コメントの本文を変更できる。
- `Preview Mixed Rows` をオンにすると、通常コメントと赤スパを交互に表示できる。
- `Streaming Comment Preview` はPrefabでは初期状態でオフ。試合で `Streaming Comment Feed` を使うときもオフにする。

## 見た目を調整する

| 調整するもの | Inspectorで変更する場所 |
| --- | --- |
| コメント欄の位置・大きさ | `CommentPanel` の `Rect Transform` |
| コメント欄の背景色・不透明度 | `CommentPanel` の `Image` → `Color`。`A` が `0` なら透明 |
| 通常コメントと赤スパを合わせた表示件数の上限 | `Streaming Comment List` の `Max Visible Comments` |
| 通常コメントのフォント・文字サイズ・文字色 | `CommentRow` → `MessageText` の `TextMeshPro` |
| 赤スパ本文のフォント・文字サイズ・文字色 | `SuperChatRow` → `SuperChatBody` → `MessageText` の `TextMeshPro` |
| アイコン | 各行のPrefab内にある `UserIcon` の `Image` |

`Max Visible Comments` は保持する行数の上限。長文が続くと、表示領域からはみ出した部分は隠れる。フォントを差し替えたら、日本語や記号の表示と、長文の折り返しをGameビューで確認する。

## ゲーム側からコメントを1件追加する

呼び出し元の `MonoBehaviour` に次のフィールドを追加し、InspectorでSceneの `CommentPanel` を割り当てる。

```csharp
[SerializeField] private StreamingCommentList commentList;
```

表示したいタイミングで、メソッド内から呼び出す。

```csharp
commentList.AddComment("ナイス連携！");
```

`AddComment` は `Streaming Comment Preview` がオフでも呼び出せる。

## 試合状況に合わせて赤スパを流す

### Inspectorの設定

1. 試合シーンの `CommentPanel` に `Streaming Comment Feed` と `Streaming Reach Monitor` を追加し、両方をオンにする。
2. Feed の `Comment List` に、同じパネルの `Streaming Comment List` を割り当てる。
3. Monitor の `Comment Feed` に、同じパネルの `Streaming Comment Feed` を割り当てる。
4. `Streaming Comment Preview` をオフにする。

Feed の `Normal Messages` と `Rush Messages` で投稿する文章を変更できる。投稿間隔の初期値は、通常コメントが2秒、赤スパが0.5秒。

### 赤スパが始まる条件

石を置いたチームにとって、**次の一手で5個以上を一列にそろえられる空きマス**を「勝ちマス」とする。縦・横・斜めの両方向を調べ、配置前にはなかった勝ちマスが1つでもできると、赤スパ連投を開始する。

- 横のリーチが残っていても、斜めに別の勝ちマスができれば再び連投する。
- 同じ空きマスを挟んで味方の石が「2個・空き・2個」から「3個・空き・2個」に伸びても、ほかに新しい勝ちマスができなければ再発動しない。
- 一手で勝ちマスが複数できても、連投は1回分。複数の石の配置や、配置と削除が同じフレームに重なった場合は、新しい連投の開始を見送る。

### 赤スパと通常投稿が止まる条件

- 相手のターンに切り替わった後も、相手が実際に石を置くまでは連投が続く。連投の時間上限は設けていない。
- 相手が石を置くと直前の連投が止まる。その一手で相手にも新しい勝ちマスができれば、相手のリーチに応じて連投を開始する。それ以外は通常コメントに戻る。
- 石の削除などで連投中のチームの勝ちマスがすべて消えた場合も、通常コメントに戻る。
- 五目が完成するか試合が終了すると、Feedによる通常コメントと赤スパの新規投稿を両方止める。表示済みの行は、その場に残る。

### 確認状況

実機で、リーチ成立時の赤スパ開始、相手の配置後の通常コメントへの復帰、決着時の新規投稿停止を確認した。盤面データでは、横にリーチがある状態で斜めに別の勝ちマスを作るケースと、同じ勝ちマスだけが残るケースを確認した。