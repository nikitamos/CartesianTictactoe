namespace GameLogic;

public class GameState{
    public bool IsGameOver { 
        get{
            return _isGameOver;
        }
    }

    private bool _isGameOver = false;

    public uint Winner { 
        get{
            return _winner;
        }
    }

    private uint _winner = 0;

    private uint[,] _grid = new uint[gridSize,gridSize];
    private uint[,] _control = new uint[3,3];

    private uint _turn = 1;

    private uint _lastMoveX = gridSize;
    private uint _lastMoveY = gridSize;

    private const uint gridSize = 9;
    private const uint sectorsSize = 3;

    public uint WhoControlsCell(uint x, uint y){
        if (x >= gridSize || y >= gridSize) return 0;
        return _grid[x, y];
    }

    public uint WhoControlsSector(uint x, uint y){
        if (x >= 3 || y >= 3) return 0;
        return _control[x, y];
    }

    public bool SetTurn(uint player){
        if (player != 1 && player != 2) return false;
        _turn = player;
        return true;
    }

    // player = 1 (first player), player = 2 (second player)
    public bool Move(uint x, uint y){
        if (_isGameOver) return false;

        if (x >= gridSize || y >= gridSize) return false;

        if (_grid[x, y] != 0) return false;

        uint scopeX = x / sectorsSize;
        uint scopeY = y / sectorsSize;

        if (_control[scopeX, scopeY] != 0) return false;

        if (
            _lastMoveX == gridSize ||
            _control[_lastMoveX % sectorsSize, _lastMoveY % sectorsSize] != 0 ||
            scopeX == _lastMoveX % sectorsSize && scopeY == _lastMoveY % sectorsSize
        ){
            _grid[x, y] = _turn;
        }else{
            return false;
        }

        CheckIfOccupied(x, y, _turn);

        _lastMoveX = x;
        _lastMoveY = y;

        _turn = _turn == 1u ? 2u : 1u;

        return true;
    }

    // updates control table if needed, player = 1 (first player), player = 2 (second player)
    private void CheckIfOccupied(uint x, uint y, uint player){ 
        uint scopeX = x / sectorsSize;
        uint scopeY = y / sectorsSize;

        uint localX = x - scopeX * sectorsSize;
        uint localY = y - scopeY * sectorsSize;

        if (
            _grid[scopeX*sectorsSize, scopeY*sectorsSize] == player && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize+1] == player && _grid[scopeX*sectorsSize+2, scopeY*sectorsSize+2] == player ||
            _grid[scopeX*sectorsSize+2, scopeY*sectorsSize] == player && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize+1] == player && _grid[scopeX*sectorsSize, scopeY*sectorsSize+2] == player ||

            localX == 0 && _grid[scopeX*sectorsSize, scopeY*sectorsSize] == player && _grid[scopeX*sectorsSize, scopeY*sectorsSize+1] == player && _grid[scopeX*sectorsSize, scopeY*sectorsSize+2] == player ||
            localX == 1 && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize] == player && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize+1] == player && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize+2] == player ||
            localX == 2 && _grid[scopeX*sectorsSize+2, scopeY*sectorsSize] == player && _grid[scopeX*sectorsSize+2, scopeY*sectorsSize+1] == player && _grid[scopeX*sectorsSize+2, scopeY*sectorsSize+2] == player ||

            localY == 0 && _grid[scopeX*sectorsSize, scopeY*sectorsSize] == player && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize] == player && _grid[scopeX*sectorsSize+2, scopeY*sectorsSize] == player ||
            localY == 1 && _grid[scopeX*sectorsSize, scopeY*sectorsSize+1] == player && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize+1] == player && _grid[scopeX*sectorsSize+2, scopeY*sectorsSize+1] == player ||
            localY == 2 && _grid[scopeX*sectorsSize, scopeY*sectorsSize+2] == player && _grid[scopeX*sectorsSize+1, scopeY*sectorsSize+2] == player && _grid[scopeX*sectorsSize+2, scopeY*sectorsSize+2] == player
        ){
            _control[scopeX, scopeY] = player;
        }

        CheckIfGameIsOver();
    }

    private void CheckIfGameIsOver(){
        bool player1Won = (
            _control[0, 0] == 1 && _control[1, 1] == 1 && _control[2, 2] == 1 ||
            _control[2, 0] == 1 && _control[1, 1] == 1 && _control[0, 2] == 1 ||

            _control[0, 0] == 1 && _control[0, 1] == 1 && _control[0, 2] == 1 ||
            _control[1, 0] == 1 && _control[1, 1] == 1 && _control[1, 2] == 1 ||
            _control[2, 0] == 1 && _control[2, 1] == 1 && _control[2, 2] == 1 ||

            _control[0, 0] == 1 && _control[1, 0] == 1 && _control[2, 0] == 1 ||
            _control[0, 1] == 1 && _control[1, 1] == 1 && _control[2, 1] == 1 ||
            _control[0, 2] == 1 && _control[1, 2] == 1 && _control[2, 2] == 1
        );

        bool player2Won = (
            _control[0, 0] == 2 && _control[1, 1] == 2 && _control[2, 2] == 2 ||
            _control[2, 0] == 2 && _control[1, 1] == 2 && _control[0, 2] == 2 ||

            _control[0, 0] == 2 && _control[0, 1] == 2 && _control[0, 2] == 2 ||
            _control[1, 0] == 2 && _control[1, 1] == 2 && _control[1, 2] == 2 ||
            _control[2, 0] == 2 && _control[2, 1] == 2 && _control[2, 2] == 2 ||

            _control[0, 0] == 2 && _control[1, 0] == 2 && _control[2, 0] == 2 ||
            _control[0, 1] == 2 && _control[1, 1] == 2 && _control[2, 1] == 2 ||
            _control[0, 2] == 2 && _control[1, 2] == 2 && _control[2, 2] == 2
        );

        _isGameOver = player1Won || player2Won;

        _winner = _isGameOver ? (player1Won ? 1u : 2u) : 0u;
    }
}
