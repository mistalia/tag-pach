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

        return FindWinningCell(board, team, null);
    }

    public static bool HasNewWinningCell(int[,] before, int[,] after, int team)
    {
        if (before == null || after == null || team <= 0
            || before.GetLength(0) != after.GetLength(0)
            || before.GetLength(1) != after.GetLength(1))
        {
            return false;
        }

        return FindWinningCell(after, team, before);
    }

    // 比較盤面があれば、その盤面ですでに勝てた位置は除く。
    private static bool FindWinningCell(int[,] board, int team, int[,] before)
    {
        for (int x = 0; x < board.GetLength(0); x++)
        {
            for (int y = 0; y < board.GetLength(1); y++)
            {
                var position = new Vector2Int(x, y);
                if (board[x, y] == 0 && MakesFive(board, position, team)
                    && (before == null || before[x, y] != 0 || !MakesFive(before, position, team)))
                {
                    return true;
                }
            }
        }
        return false;
    }

    public static bool HasFiveAt(int[,] board, Vector2Int position, int team)
    {
        return board != null && team > 0
            && position.x >= 0 && position.x < board.GetLength(0)
            && position.y >= 0 && position.y < board.GetLength(1)
            && board[position.x, position.y] == team
            && MakesFive(board, position, team);
    }

    private static bool MakesFive(int[,] board, Vector2Int position, int team)
    {
        foreach (Vector2Int direction in directions)
        {
            int count = 1 + CountStones(board, position, direction, team)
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