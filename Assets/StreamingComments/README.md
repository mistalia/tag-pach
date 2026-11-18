配信コメント欄

ゲーム画面の右側に、配信を見ている視聴者のコメントを表示するUI。新しいコメントを下に追加し、設定した件数を超えたら古い行から取り除く。

Sceneへの導入

Prefabs 内の CommentPanel を、使いたいSceneのCanvasの子に配置する。

Gameビューで位置と大きさを確認する。画面外に置かれた場合は、Rect Transformの右上アンカーを確認し、基準値の Pos X: -32、Pos Y: -32、Width: 340、Height: 420 に戻してから調整する。

Inspectorの Streaming Comment List で、Comment Content と Comment Row Prefab が設定されていることを確認する。通常はPrefabに設定済み。

CommentPanel はコメント欄全体、CommentRow はアイコンと本文を含む1件分の部品。CommentRow はコードが必要なときに作るので、Sceneに手置きする必要はない。

仮コメントで確認する

Sceneに置いた CommentPanel の Streaming Comment Preview をオンにして再生する。初期設定では、仮コメントが約2秒ごとに追加され、最大3件が残る。Interval で間隔、Messages で仮コメントを変更できる。

PreviewはPrefabでは初期状態でオフ。確認するときだけ、Sceneに置いたパネル側でオンにする。

見た目を調整する

調整するもの

Inspectorで変更する場所

位置・大きさ

CommentPanel の Rect Transform

背景色・不透明度

CommentPanel の Image → Color。Aが0なら透明

表示件数の上限

Streaming Comment List の Max Visible Comments

本文のフォント・文字サイズ・文字色

CommentRow 内の MessageText の TextMeshPro

アイコン

CommentRow 内の UserIcon の Image

Max Visible Commentsは保持する行数の上限。長文が続く場合、表示領域からはみ出した部分は隠れる。フォントを差し替えたら、日本語や記号の表示と、長文の折り返しを確認することが必要。

ゲーム側からコメントを追加する

呼び出し元のMonoBehaviourに以下のフィールドを追加し、InspectorでSceneの CommentPanel を割り当てる。

[SerializeField] private StreamingCommentList commentList;

表示したいタイミングで、メソッドの中から呼び出す。

commentList.AddComment("ナイス連携！");

この呼び出しにPreviewは不要。現時点では、戦況との連動やスパチャ風演出は未実装。

## リーチ時の赤スパ連投

試合シーンの `CommentPanel` に `Streaming Comment Feed` と
`Streaming Reach Monitor` を追加する。
Feed の `Comment List` と Monitor の `Comment Feed` には、
同じ `CommentPanel` の対応するコンポーネントを設定する。
`Streaming Comment Preview` はオフにする。

- 石を置いて、そのチームに新しくリーチができると連投を開始する。
- 相手が石を置く、連投中のチームのリーチが消える、
  五目が完成する、または試合が終了すると連投を停止する。
- すでにあるリーチが続いていても再発動しない。現時点では連投の時間上限は設けていない。

テスト盤面で、連投の開始、相手の配置による停止、再発動しないこと、
石の削除と五目完成による停止を確認済み。実際の試合との連動は未確認。