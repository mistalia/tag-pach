using UnityEngine;

public class StreamingReachMonitor : MonoBehaviour
{
    [SerializeField] private StreamingCommentFeed commentFeed;

    private int[,] previousBoard;
    private int[,] currentBoard;
    private int rushingTeam;
    private bool waitingForBattle;

    private void LateUpdate()
    {
        FieldManager field = FieldManager.Instance;
        TurnManager turns = TurnManager.Instance;

        if (commentFeed == null || turns == null)
        {
            ResetMonitoring();
            return;
        }

        TurnStateType state = turns.GetCurrentStateType();
        if (!turns.IsBattleStarted() || state == TurnStateType.BattleStart
            || state == TurnStateType.Result)
        {
            commentFeed.StopAllPosts();
            waitingForBattle = true;
            ResetMonitoring();
            return;
        }

        if (field == null || field.GetFieldTileCount() == 0)
        {
            ResetMonitoring();
            return;
        }

        Player player1 = turns.GetPlayer1();
        Player player2 = turns.GetPlayer2();
        if (player1 == null || player2 == null)
        {
            ResetMonitoring();
            return;
        }

        if (waitingForBattle)
        {
            waitingForBattle = false;
            commentFeed.ResumeNormalPosts();
        }

        Vector2Int size = field.GetFieldSize();
        bool firstSample = currentBoard == null
            || currentBoard.GetLength(0) != size.x
            || currentBoard.GetLength(1) != size.y;

        if (firstSample)
        {
            ResetMonitoring();
            previousBoard = new int[size.x, size.y];
            currentBoard = new int[size.x, size.y];
        }

        // ゲームが管理している盤面を、比較用の配列に読み取る。
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                FieldTile tile = field.GetFieldTile(new Vector2Int(x, y));
                currentBoard[x, y] = ReadCell(tile, player1, player2);
            }
        }

        // 最初の読み取りは、次に比較するための基準にする。
        if (!firstSample)
        {
            CompareBoards(previousBoard, currentBoard);
        }

        (previousBoard, currentBoard) = (currentBoard, previousBoard);
    }

    public void CompareBoards(int[,] before, int[,] after)
    {
        int addedCount = 0;
        int placedTeam = 0;
        bool otherChange = false;
        Vector2Int placedAt = default;

        for (int x = 0; x < after.GetLength(0); x++)
        {
            for (int y = 0; y < after.GetLength(1); y++)
            {
                int oldCell = before[x, y];
                int newCell = after[x, y];

                if (oldCell == newCell)
                {
                    continue;
                }

                if (oldCell == 0 && newCell > 0)
                {
                    addedCount++;
                    placedTeam = newCell;
                    placedAt = new Vector2Int(x, y);
                }
                else
                {
                    otherChange = true;
                }
            }
        }

        if (addedCount > 0 || otherChange)
        {
            ReactToBoardChange(before, after, addedCount, placedTeam, placedAt, otherChange);
        }
    }

    private static int ReadCell(FieldTile tile, Player player1, Player player2)
    {
        if (tile == null)
        {
            return -1;
        }

        Stone stone = tile.PutedStone;
        if (stone == null)
        {
            return 0;
        }

        if (stone.Owner == player1)
        {
            return 1;
        }

        return stone.Owner == player2 ? 2 : -1;
    }

    private void ReactToBoardChange(
        int[,] before, int[,] after, int addedCount, int placedTeam,
        Vector2Int placedAt, bool otherChange)
    {
        if (addedCount == 1 && StreamingReachDetector.HasFiveAt(after, placedAt, placedTeam))
        {
            rushingTeam = 0;
            commentFeed.StopAllPosts();
            return;
        }

        if (addedCount > 1)
        {
            StopRush();
            return;
        }

        // 相手が置いたか、石の削除などでリーチが消えたら止める。
        if (rushingTeam != 0
            && ((addedCount == 1 && placedTeam != rushingTeam)
                || !StreamingReachDetector.HasReach(after, rushingTeam)))
        {
            StopRush();
        }

        // この一手で新しく勝てるマスができたら始める。
        if (addedCount == 1 && !otherChange
            && StreamingReachDetector.HasNewWinningCell(before, after, placedTeam))
        {
            rushingTeam = placedTeam;
            commentFeed.StartSuperChatRush();
        }
    }

    private void StopRush()
    {
        if (rushingTeam == 0)
        {
            return;
        }

        rushingTeam = 0;
        if (commentFeed != null)
        {
            commentFeed.StopSuperChatRush();
        }
    }

    private void ResetMonitoring()
    {
        StopRush();
        previousBoard = null;
        currentBoard = null;
    }

    private void OnDisable()
    {
        ResetMonitoring();
    }
}