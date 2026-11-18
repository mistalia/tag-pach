using UnityEngine;

public static class StreamingReachDetector
{
    private static readonly Vector2Int[] directions =
    {
        new Vector2Int(1, 0),
        new Vector2Int(0, 1),
        new Vector2Int(1, 1),
        new Vector2Int(1, -1)
    };

    // 0は空きマス、正の値はチーム番号、-1は使用できないマス。
    public static bool HasReach(int[,] board, int team)
    {
        if (board == null || team <= 0)
        {
            return false;
        }

        for (int x = 0; x < board.GetLength(0); x++)
        {
            for (int y = 0; y < board.GetLength(1); y++)
            {
                if (board[x, y] != 0)
                {
                    continue;
                }

                var position = new Vector2Int(x, y);
                foreach (Vector2Int direction in directions)
                {
                    // この空きマスに置く石1個と、両側に続く味方の石を数える。
                    int count = 1
                        + CountStones(board, position, direction, team)
                        + CountStones(board, position, -direction, team);

                    if (count >= 5)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

// 今置かれた石を起点に、同じチームの石が5個以上つながったか調べる。
public static bool HasFiveAt(int[,] board, Vector2Int position, int team)
{
    if (board == null || team <= 0
        || position.x < 0 || position.x >= board.GetLength(0)
        || position.y < 0 || position.y >= board.GetLength(1)
        || board[position.x, position.y] != team)
    {
        return false;
    }

    foreach (Vector2Int direction in directions)
    {
        int count = 1
            + CountStones(board, position, direction, team)
            + CountStones(board, position, -direction, team);

        if (count >= 5)
        {
            return true;
        }
    }

    return false;
}

    private static int CountStones(
        int[,] board, Vector2Int position, Vector2Int direction, int team)
    {
        int count = 0;
        Vector2Int next = position + direction;

        while (next.x >= 0 && next.x < board.GetLength(0)
            && next.y >= 0 && next.y < board.GetLength(1)
            && board[next.x, next.y] == team)
        {
            count++;
            next += direction;
        }

        return count;
    }
}