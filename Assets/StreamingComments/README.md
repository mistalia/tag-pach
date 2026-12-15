# 配信コメント欄

試合の盛り上がりに合わせて通常コメントが流れます。イベントからスパチャを1件予約すると、次の投稿枠に指定したカードが入り、その後も通常投稿が続きます。

## 試合シーンに置く

Project の `Assets/StreamingComments/Prefabs/MatchCommentPanel` を試合シーンの Canvas の子に1つ配置します。TurnManager、FieldManager、両プレイヤーが動く試合シーンで使います。

## イベントからスパチャを送る

1. イベント側のコンポーネントに次のフィールドを追加します。

   ```csharp
   [SerializeField] private StreamingCommentFeed commentFeed;
   [SerializeField] private StreamingSuperChatSelection superChat;
   ```

2. シーンの Inspector で **Comment Feed** に配置したパネル、**Super Chat** に `EventSuperChatCards` をドラッグします。**出すスパチャ** でカードの管理名を選びます。
3. イベント開始が確定した箇所で、次の1行を1回呼びます。

   ```csharp
   commentFeed.EnqueueSuperChat(superChat);
   ```

**動作確認**：試合中にイベントを1回発生させます。選んだ投稿者・金額・本文のカードが通常コメントの間に1枚入れば成功です。

## カードを作る・編集する

`EventSuperChatCards → Cards` の **＋** で1枚追加します。既存の3枚は動作確認用のサンプルです。

| 項目 | 入れる内容 |
| --- | --- |
| Display Name | イベント担当が選ぶ管理名（例「フィーバー開始」） |
| Sender / Icon | ゲームに表示する投稿者名と画像（Sprite）。画像が空なら行Prefabの既定アイコンを使用 |
| Amount | 円単位の整数。50000 は ¥50,000 と表示 |
| Message | カードの本文。空欄のカードは送信されません |

管理名や順番を変えても選択は維持されます。選択中のカードを削除した場合は、イベント側で選び直してください。

## 通常コメントと表示の調整

- **文面**：パネルの Streaming Comment Feed → Candidates。Center は最も出やすいスコアで、Center − Left Width と Center ＋ Right Width で重みが0になります。候補は初期状態で28件です。
- **速さ**：各バトル開始時にスコアが0に戻り、ターン終了時に加点します。初期の投稿間隔はスコア0～2で2秒、3～6で1.5秒、7以上で0.8秒です。
- **見た目**：パネルの Rect Transform と Image で位置・枠、Streaming Comment List → Max Visible Comments で表示件数（初期値8件）を調整します。通常アイコンは CommentRow → UserIcon → Streaming Viewer Icon → Icons からランダムに選ばれます。
- **レイアウトの確認**：試合を使わずに確認する場合は、Canvas に汎用の CommentPanel を置き、Streaming Comment Preview を有効にします。

## リザルトシーンに置く

1. ResultScene の Hierarchy で Canvas → Result Layout → Comments を開く。
2. Project の Assets/StreamingComments/Prefabs にある ResultCommentPanel を、Comments の子に1つドラッグする。既定のアンカーは右上、位置は X -1 / Y -3、サイズは 377 × 330。
3. 同じ Comments 配下にある Comment Board、Comment Title、Match Score のチェックを Inspector で外す。ResultSceneController が参照する Match Score はオブジェクトを残したまま無効にする。
4. ResultScene を保存する。パネルが有効になると投稿が始まる。

| Inspector | 調整内容 |
| --- | --- |
| Result Comment Feed → Messages | 初期値33件。空欄と重複を除き、直前と異なる候補から等確率で選ぶ |
| Result Comment Feed → Interval | 投稿間隔（初期値1.2秒） |
| Streaming Comment List → Max Visible Comments | 最大表示件数（初期値6件）。件数に合わせてパネルと表示領域の高さも調整する |
| Streaming Comment List → Use Unscaled Time | オンにすると、試合終了で時間が止まってもスクロールとフェードが進む |
| Rect Transform / Image | パネルの位置・大きさ・枠 |

### 動作確認

- ResultScene を直接開いて Play し、サンプルイラスト上にコメントが流れることを確認する。右上にパネルが1つ表示され、7件目以降は古い投稿が上に流れて消える。
- 試合終了からリザルトへ進み、3D表示に切り替わった後もコメントが更新されること、キャラクターと重ならないこと、Next でタイトルに戻れることを確認する。

## 素材クレジット

通常コメントに追加した7種の絵文字は Twitter, Inc. and other contributors の [Twemoji v14.0.2](https://github.com/twitter/twemoji/tree/v14.0.2)（[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)）を使用し、円形の背景を加えています。
