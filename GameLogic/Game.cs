namespace GameLogic;

public class Game{
    public bool IsGameOver { 
        get{
            return _isGameOver;
        } 
    };

    private bool _isGameOver = false;

    public ushort Winner { 
        get{
            return _winner;
        } 
    };

    private ushort _winner = 0;

    private ushort[,] _grid = new ushort[9,9];
    private ushort[,] _control = new ushort[3,3];

    private ushort _turn = 1;

    private ushort _lastMoveX = 9;
    private ushort _lastMoveY = 9;

    // player = 1 (first player), player = 2 (second player)
    public bool Move(ushort x, ushort y, ushort player){
        if (_isGameOver) return false;

        if (_turn != player) return false;

        if (x >= 9 || y >= 9) return false;

        if (player != 1 && player != 2) return false;

        if (_grid[x][y] != 0) return false;

        ushort scopeX = x / 3;
        ushort scopeY = y / 3;

        if (_control[scopeX][scopeY] != 0) return false;

        if (
            _lastMoveX == 9 ||
            _control[_lastMoveX / 3][_lastMoveY / 3] != 0 ||
            scopeX == _lastMoveX / 3 && scopeY == _lastMoveY / 3
        ){
            _grid[x][y] = player;
        }else{
            return false;
        }

        CheckIfOccupied(x, y, player);

        _lastMoveX = x;
        _lastMoveY = y;

        _turn = _turn == 1 ? 2 : 1;

        return true;
    }

    // updates control table if needed, player = 1 (first player), player = 2 (second player)
    private void CheckIfOccupied(ushort x, ushort y, ushort player){ 
        ushort scopeX = x / 3;
        ushort scopeY = y / 3;

        ushort localX = x - scopeX * 3;
        ushort localY = y - scopeY * 3;

        if (
            _grid[scopeX*3][scopeY*3] == player && _grid[scopeX*3+1][scopeY*3+1] == player && _grid[scopeX*3+2][scopeY*3+2] == player ||
            _grid[scopeX*3+2][scopeY*3] == player && _grid[scopeX*3+1][scopeY*3+1] == player && _grid[scopeX*3][scopeY*3+2] == player ||

            localX == 0 && _grid[scopeX*3][scopeY*3] == player && _grid[scopeX*3][scopeY*3+1] == player && _grid[scopeX*3][scopeY*3+2] == player ||
            localX == 1 && _grid[scopeX*3+1][scopeY*3] == player && _grid[scopeX*3+1][scopeY*3+1] == player && _grid[scopeX*3+1][scopeY*3+2] == player ||
            localX == 2 && _grid[scopeX*3+2][scopeY*3] == player && _grid[scopeX*3+2][scopeY*3+1] == player && _grid[scopeX*3+2][scopeY*3+2] == player ||

            localY == 0 && _grid[scopeX*3][scopeY*3] == player && _grid[scopeX*3+1][scopeY*3] == player && _grid[scopeX*3+2][scopeY*3] == player ||
            localY == 1 && _grid[scopeX*3][scopeY*3+1] == player && _grid[scopeX*3+1][scopeY*3+1] == player && _grid[scopeX*3+2][scopeY*3+1] == player ||
            localY == 2 && _grid[scopeX*3][scopeY*3+2] == player && _grid[scopeX*3+1][scopeY*3+2] == player && _grid[scopeX*3+2][scopeY*3+2] == player ||
        ){
            _control[scopeX][scopeY] = player;
        }

        CheckIfGameIsOver();
    }

    private void CheckIfGameIsOver(){
        bool player1Won = (
            _control[0][0] == 1 && _control[1][1] == 1 && _control[2][2] == 1 ||
            _control[2][0] == 1 && _control[1][1] == 1 && _control[0][2] == 1 ||

            _control[0][0] == 1 && _control[0][1] == 1 && _control[0][2] == 1 ||
            _control[1][0] == 1 && _control[1][1] == 1 && _control[1][2] == 1 ||
            _control[2][0] == 1 && _control[2][1] == 1 && _control[2][2] == 1 ||

            _control[0][0] == 1 && _control[1][0] == 1 && _control[2][0] == 1 ||
            _control[0][1] == 1 && _control[1][1] == 1 && _control[2][1] == 1 ||
            _control[0][2] == 1 && _control[1][2] == 1 && _control[2][2] == 1 ||
        );

        bool player2Won = (
            _control[0][0] == 2 && _control[1][1] == 2 && _control[2][2] == 2 ||
            _control[2][0] == 2 && _control[1][1] == 2 && _control[0][2] == 2 ||

            _control[0][0] == 2 && _control[0][1] == 2 && _control[0][2] == 2 ||
            _control[1][0] == 2 && _control[1][1] == 2 && _control[1][2] == 2 ||
            _control[2][0] == 2 && _control[2][1] == 2 && _control[2][2] == 2 ||

            _control[0][0] == 2 && _control[1][0] == 2 && _control[2][0] == 2 ||
            _control[0][1] == 2 && _control[1][1] == 2 && _control[2][1] == 2 ||
            _control[0][2] == 2 && _control[1][2] == 2 && _control[2][2] == 2 ||
        );

        _isGameOver = player1Won || player2Won;

        _winner = _isGameOver ? (player1Won ? 1 : 2) : 0;
    }
}
