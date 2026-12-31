namespace Berzerk.Core;

public sealed class Simulation
{
    private const byte ExitingState = 0xFF;
    private const byte PlayingState = 0x02;
    private const byte ExtraLifeState = 0x03;

    private byte _gameSelection;
    private byte _gameState;
    private byte _mazeNumber = 0xFF;
    private byte _mazeOffset;
    private byte _frameCount;
    private byte _colorEor;
    private byte _selectDebounce;
    private byte _attractModeTimer;
    private byte _gameVariation;
    private byte _playerVertPos;
    private byte _playerDirection = 2;
    private byte _playerAnimationIndex;
    private byte _playerMotion;
    private byte _playerHorizPos;
    private byte _playerMissileFlightTime;
    private byte _playerMissileDirection;
    private byte _playerMissileHorizPos;
    private byte _playerMissileVertPos;
    private byte _playerGraphicOffset;
    private byte _robotMissileDirection = CartridgeData.IdleMissileDirection;
    private byte _robotMissileDelay;
    private byte _robotMissileFlightTime;
    private byte _robotMissileHorizPos;
    private byte _robotMissileVertPos;
    private byte _delayRobotAnimation;
    private byte _upperPlayfieldLimit;
    private byte _robotMotion;
    private readonly byte[] _robotVertPos = new byte[CartridgeData.MaxRobots + 1];
    private readonly byte[] _robotHorizPos = new byte[CartridgeData.MaxRobots];
    private readonly byte[] _robotAnimationIndex = new byte[CartridgeData.MaxRobots];
    private readonly byte[] _playerCollisions = new byte[CartridgeData.MaxRobots];
    private byte _evilOttoHorizPos;
    private byte _prevEvilOttoVertPos;
    private byte _evilOttoVertPos;
    private sbyte _numberOfLives = -1;
    private byte _numberRobotsKilled;
    private byte _gameLevel;
    private readonly byte[] _playerScore = new byte[3];
    private byte _robotMotionDelay;
    private byte _mazePF0Value;
    private byte _playerStartingLocation;
    private byte _randomLo;
    private byte _randomHi;
    private byte _initRobotDelay;
    private byte _temp02;
    private byte _randomNumberMax = 127;
    private byte _evilOttoLaunchTimer;
    private byte _audioIndex;
    private byte _robotMissileSoundIndex;
    private sbyte _ottoVerticalDelta = 1;
    private byte _tempOttoVertPos;
    private byte _tempPlayerExitingPos;
    private byte _audC0;
    private byte _audF0;
    private byte _audV0;
    private byte _audC1;
    private byte _audF1;
    private byte _audV1;
    private byte _colorPlayer = CartridgeData.PlayerColor;
    private byte _colorRobot = CartridgeData.RobotColorTable[0];
    private byte _colorPlayfield = CartridgeData.PlayfieldColor;
    private byte _colorBackground;
    private byte _compRobotToMove;
    private bool _playerMissileWide;
    private bool _robotMissileWide;
    private bool _ottoVisible;
    private byte _ottoGraphicOffset = 1;
    private readonly DigitKind[] _digits = new DigitKind[FrameSnapshot.DigitCount];
    private Overlaps _overlaps;

    public Simulation()
        : this(0x5A, 0xA5)
    {
    }

    public Simulation(byte randomLo, byte randomHi)
    {
        _randomLo = randomLo;
        _randomHi = randomHi;
        ColdStart();
    }

    public byte GameSelection => _gameSelection;
    public byte GameState => _gameState;
    public byte GameVariation => _gameVariation;
    public byte GameLevel => _gameLevel;
    public sbyte Lives => _numberOfLives;
    public byte MazeNumber => _mazeNumber;
    public byte MazeOffset => _mazeOffset;
    public byte MazePF0Value => _mazePF0Value;
    public byte PlayerHoriz => _playerHorizPos;
    public byte PlayerVert => _playerVertPos;
    public byte PlayerDirection => _playerDirection;
    public byte PlayerAnimationIndex => _playerAnimationIndex;
    public byte PlayerMotion => _playerMotion;
    public byte PlayerMissileFlightTime => _playerMissileFlightTime;
    public byte PlayerMissileHoriz => _playerMissileHorizPos;
    public byte PlayerMissileVert => _playerMissileVertPos;
    public byte InitRobotDelay => _initRobotDelay;
    public byte NumberRobotsKilled => _numberRobotsKilled;
    public byte RobotMotionDelay => _robotMotionDelay;
    public byte EvilOttoLaunchTimer => _evilOttoLaunchTimer;
    public byte OttoHoriz => _evilOttoHorizPos;
    public byte OttoVert => _evilOttoVertPos;
    public bool OttoVisible => _ottoVisible;
    public byte AudC0 => _audC0;
    public byte AudF0 => _audF0;
    public byte AudV0 => _audV0;
    public byte AudC1 => _audC1;
    public byte AudF1 => _audF1;
    public byte AudV1 => _audV1;
    public byte FrameCount => _frameCount;
    public IReadOnlyList<byte> Score => _playerScore;
    public DigitKind[] Digits => _digits;

    public byte RobotHoriz(int index) => _robotHorizPos[index];
    public byte RobotVert(int index) => _robotVertPos[index];
    public byte RobotAnimation(int index) => _robotAnimationIndex[index];

    internal void TestAddScore(byte addend) => IncrementScore(addend);

    internal void TestSetRobotsKilled(byte count) => _numberRobotsKilled = count;

    internal void TestBeginExit(byte direction) => IncrementGameLevel(direction);

    internal void TestSetRobotVert(int index, byte vert) => _robotVertPos[index] = vert;

    internal void TestSetRobotHoriz(int index, byte horiz) => _robotHorizPos[index] = horiz;

    internal void TestSetRobotAnimation(int index, byte anim) => _robotAnimationIndex[index] = anim;

    internal void TestSetInitRobotDelay(byte delay) => _initRobotDelay = delay;

    internal void TestFireRobotMissile(byte direction, byte horiz, byte vert)
    {
        _robotMissileSoundIndex = 0xFF;
        _robotMissileDirection = direction;
        _robotMissileHorizPos = horiz;
        _robotMissileVertPos = vert;
        _robotMissileDelay = 0xFF;
        _robotMissileWide = (direction & 0x03) != 0;
    }

    internal void TestPlaceRobotsForNewBoard() => ResetRobotsForNewBoard();

    internal void TestSetPlayerPosition(byte horiz, byte vert)
    {
        _playerHorizPos = horiz;
        _playerVertPos = vert;
    }

    internal void TestSetOtto(byte horiz, byte vert, byte timer)
    {
        _evilOttoHorizPos = horiz;
        _evilOttoVertPos = vert;
        _prevEvilOttoVertPos = vert;
        _tempOttoVertPos = (byte)(vert + 16);
        _ottoVerticalDelta = 1;
        _evilOttoLaunchTimer = timer;
        _ottoVisible = timer >= 3;
    }

    internal void TestSetLives(sbyte lives) => _numberOfLives = lives;

    internal void TestForcePlaying()
    {
        _numberOfLives = 2;
        _gameState = PlayingState;
        _initRobotDelay = 0xFF;
        _mazeNumber = 0;
        _mazeOffset = 0;
        _mazePF0Value = 0;
        _playerStartingLocation = 1;
        _playerVertPos = 100;
        _playerHorizPos = 96;
        _playerAnimationIndex = 0;
        _playerMotion = 0;
        _playerMissileFlightTime = 0;
        _robotMissileDirection = CartridgeData.IdleMissileDirection;
        _audioIndex = 0;
        _robotMissileSoundIndex = 0;
        _audC0 = _audF0 = _audV0 = 0;
        _audC1 = _audF1 = _audV1 = 0;
        _overlaps = default;
        _ottoVisible = false;
        _evilOttoLaunchTimer = 0;
        for (int i = 0; i < CartridgeData.MaxRobots; i++)
        {
            _robotVertPos[i] = 0x7F;
            _robotAnimationIndex[i] = 0;
            _playerCollisions[i] = 0;
        }
    }

    internal void TestExit(byte direction)
    {
        IncrementGameLevel(direction);
        for (int i = 0; i < 120 && (_gameState & 0x80) != 0; i++)
        {
            Tick(FrameInput.None);
        }
    }

    internal void TestSetLevel(byte level) => _gameLevel = level;

    internal void TestSetRobotMotionDelay(byte delay) => _robotMotionDelay = delay;

    public void SeedRandom(byte lo, byte hi)
    {
        _randomLo = lo;
        _randomHi = hi;
    }

    public FrameSnapshot Tick(FrameInput input)
    {
        _input = input;
        if ((_gameState & 0x80) != 0)
        {
            SetupForPlayerExitingRoom();
        }
        else if (_numberOfLives < 0 && input.Fire)
        {
            ResetFromStartRam(input);
            return CaptureAfterLogic();
        }
        else if (ReadConsoleSwitches(input))
        {
            return CaptureAfterLogic();
        }
        else if (_numberOfLives >= 0)
        {
            if (_initRobotDelay != 0xFF)
            {
                _initRobotDelay = (byte)((_initRobotDelay >> 1) | 0x80);
                DetermineEvilOttoParameters();
            }
            else
            {
                DetermineToTurnOffMissiles();
                DeterminePlayerSpriteAnimation();
            }
        }
        else
        {
            AttractColors();
            DetermineEvilOttoParameters();
        }

        _frameCount++;
        BuildDigits();
        if ((_gameState & 0x80) == 0)
        {
            UpdateRobots();
            if (_initRobotDelay == 0xFF)
            {
                DetermineToFireRobotMissile();
            }
            else
            {
                UpdateRobotMissileSound(missileMoved: false);
            }
        }

        return CaptureAfterLogic();
    }

    private FrameSnapshot CaptureAfterLogic()
    {
        ComputeOverlaps();
        SetColors();
        FrameSnapshot snapshot = Capture();
        if (PlayerInRoom)
        {
            _playerGraphicOffset = 0;
        }

        return snapshot;
    }

    public FrameSnapshot AdvanceToPlay()
    {
        FrameSnapshot snapshot = Capture();
        for (int i = 0; i < 200 && (_gameState & 0x80) != 0; i++)
        {
            snapshot = Tick(FrameInput.None);
        }

        for (int i = 0; i < 40 && _numberOfLives < 0; i++)
        {
            snapshot = Tick(new FrameInput(Reset: true));
        }

        for (int i = 0; i < 200 && (_gameState & 0x80) != 0; i++)
        {
            snapshot = Tick(FrameInput.None);
        }

        return snapshot;
    }

    private void ColdStart()
    {
        _robotVertPos[CartridgeData.MaxRobots] = 0x7F;
        _robotMissileDirection = CartridgeData.IdleMissileDirection;
        _playerDirection = 2;
        _numberOfLives = -1;
        ApplyGameVariation();
        _attractModeTimer++;
        SetCopyrightDigits();
        IncrementGameLevel(3);
    }

    private void ResetFromStartRam(FrameInput input)
    {
        byte seed = _frameCount;
        _colorEor = 0;
        _selectDebounce = 0;
        _attractModeTimer = 0;
        _playerVertPos = 0;
        _playerAnimationIndex = 0;
        _playerMotion = 0;
        _playerHorizPos = 0;
        _playerMissileFlightTime = 0;
        _playerMissileDirection = 0;
        _playerMissileHorizPos = 0;
        _playerMissileVertPos = 0;
        _robotMissileDelay = 0;
        _robotMissileFlightTime = 0;
        _robotMissileHorizPos = 0;
        _robotMissileVertPos = 0;
        _delayRobotAnimation = 0;
        _upperPlayfieldLimit = 0;
        _robotMotion = 0;
        Array.Clear(_robotVertPos, 0, CartridgeData.MaxRobots);
        Array.Clear(_robotHorizPos);
        Array.Clear(_robotAnimationIndex);
        Array.Clear(_playerCollisions);
        _evilOttoHorizPos = 0;
        _prevEvilOttoVertPos = 0;
        _evilOttoVertPos = 0;
        _numberRobotsKilled = 0;
        _gameLevel = 0;
        Array.Clear(_playerScore);
        for (int i = 0; i < _digits.Length; i++)
        {
            _digits[i] = DigitKind.Blank;
        }
        _robotMotionDelay = 0;
        _mazePF0Value = 0;
        _playerStartingLocation = 0;
        _initRobotDelay = 0;
        _evilOttoLaunchTimer = 0;
        _audioIndex = 0;
        _robotMissileSoundIndex = 0;
        _audC0 = _audF0 = _audV0 = 0;
        _audC1 = _audF1 = _audV1 = 0;
        _robotVertPos[CartridgeData.MaxRobots] = 0x7F;
        _randomHi = seed;
        _randomLo = (byte)(seed ^ 0b10110101);
        _robotMissileDirection = CartridgeData.IdleMissileDirection;
        _playerDirection = 2;
        _numberOfLives = _gameState == 0 ? (sbyte)-1 : (sbyte)(3 - 1);
        ApplyGameVariation();
        _attractModeTimer++;
        IncrementGameLevel(3);
        _ = input;
    }

    private bool ReadConsoleSwitches(FrameInput input)
    {
        if (input.Reset)
        {
            ResetFromStartRam(input);
            return true;
        }

        if (_gameSelection == 0)
        {
            _gameSelection = 1;
        }

        if (input.Select)
        {
            _audV0 = 0;
            _audV1 = 0;
            if (_selectDebounce == 0)
            {
                if (_gameSelection < CartridgeData.MaxGameSelection)
                {
                    _gameSelection = BcdAdd(_gameSelection, 1);
                }
                else
                {
                    _gameSelection = 0;
                    _gameSelection = BcdAdd(_gameSelection, 1);
                }

                SetGameSelection();
                _selectDebounce = CartridgeData.SelectDelay;
            }
        }
        else
        {
            _selectDebounce = 2;
        }

        _selectDebounce--;
        return false;
    }

    private void SetGameSelection()
    {
        _playerScore[1] = _gameSelection;
        _playerScore[0] = 0xAA;
        _playerScore[2] = 0xAA;
        _numberOfLives = unchecked((sbyte)0xAA);
        _initRobotDelay = 0xAA;
        ApplyGameVariation();
    }

    private void ApplyGameVariation()
    {
        int index = Math.Min(_gameSelection, CartridgeData.GameVariationTable.Length - 1);
        _gameVariation = CartridgeData.GameVariationTable[index];
    }

    private void AttractColors()
    {
        if (_frameCount == 0)
        {
            _colorEor++;
        }

        _colorPlayer = AttractColor(0);
        _colorRobot = AttractColor(1);
        _colorPlayfield = AttractColor(2);
        _colorBackground = AttractColor(3);
    }

    private byte AttractColor(int index)
        => (byte)((CartridgeData.AttractModeColors[index] ^ _colorEor) & CartridgeData.ColorLightLum);

    private void IncrementGameLevel(byte exitDirection)
    {
        _tempPlayerExitingPos = exitDirection;
        _gameLevel++;
        if (_robotVertPos[0] == 0x7F)
        {
            IncrementScore((byte)(_numberRobotsKilled << 4));
        }

        _robotVertPos[0] = 0x7F;
        _playerVertPos = 0x7F;
        _robotMotionDelay = CartridgeData.RobotMotionDelayTable[(_gameLevel >> 1) & 7];
        _robotMissileDirection = CartridgeData.IdleMissileDirection;
        _robotMissileFlightTime = 0;
        _frameCount = 0;
        _upperPlayfieldLimit = 0;
        _audioIndex = _gameState == ExtraLifeState ? (byte)5 : (byte)0;
        _audV1 = 0;
        _playerAnimationIndex = 0;
        _playerMissileFlightTime = 0;
        _evilOttoLaunchTimer = 0;
        _lowerPlayfieldLimit = CartridgeData.KernelHeight / 2;
        _gameState = ExitingState;
        DetermineEvilOttoParameters();
    }

    private byte _lowerPlayfieldLimit = CartridgeData.KernelHeight / 2;

    private void SetupForPlayerExitingRoom()
    {
        if (_tempPlayerExitingPos != 1)
        {
            _upperPlayfieldLimit++;
        }

        if (_tempPlayerExitingPos != 0)
        {
            _lowerPlayfieldLimit--;
        }

        if (_upperPlayfieldLimit >= _lowerPlayfieldLimit)
        {
            SetupForNewScreen();
        }
        else
        {
            DetermineEvilOttoParameters();
        }
    }

    private void SetupForNewScreen()
    {
        _gameState = PlayingState;
        _mazePF0Value = _tempPlayerExitingPos >= 2 ? (byte)0x20 : (byte)0;
        _playerStartingLocation = CartridgeData.StartingLocationValues[_tempPlayerExitingPos];
        _playerVertPos = CartridgeData.InitVerticalPosition[_playerStartingLocation];
        _playerHorizPos = CartridgeData.InitHorizontalPosition[_playerStartingLocation];
        byte candidate = (byte)(_randomHi & 3);
        if (candidate == _mazeNumber)
        {
            candidate ^= 2;
        }

        _mazeNumber = candidate;
        _mazeOffset = CartridgeData.MazeOffsetTable[_mazeNumber];
        ResetRobotsForNewBoard();
        _overlaps = default;
        DetermineEvilOttoParameters();
    }

    private void ResetRobotsForNewBoard()
    {
        _numberRobotsKilled = 0;
        _initRobotDelay = 0;
        _temp02 = 0;
        _randomNumberMax = 135;
        byte vert = 75;
        for (int x = CartridgeData.MaxRobots - 1; x >= 0; x--)
        {
            _robotVertPos[x] = vert;
            _robotHorizPos[x] = NextRandom();
            _robotAnimationIndex[x] = (byte)(NextRandom() & 7);
            vert -= (byte)(CartridgeData.RobotHeight + 1);
        }

        _robotVertPos[CartridgeData.MaxRobots] = 0x7F;
    }

    private void DetermineToTurnOffMissiles()
    {
        if (MissileOutOfRange(_robotMissileHorizPos, _robotMissileVertPos)
            || _overlaps.MissilesCollided
            || _overlaps.RobotMissileHitRobot
            || _overlaps.RobotMissileHitPlayer
            || _overlaps.RobotMissileHitPlayfield)
        {
            TurnOffRobotMissile();
        }

        if (MissileOutOfRange(_playerMissileHorizPos, _playerMissileVertPos)
            || _overlaps.MissilesCollided
            || _overlaps.PlayerMissileHitOtto
            || _overlaps.PlayerMissileHitRobot
            || _overlaps.PlayerMissileHitPlayfield)
        {
            TurnOffPlayerMissile();
            if (_overlaps.PlayerMissileHitOtto && (_gameVariation & CartridgeData.OttoRebound) != 0)
            {
                _evilOttoLaunchTimer = 2;
            }
        }
    }

    private static bool MissileOutOfRange(byte horiz, byte vert)
    {
        foreach (byte limit in CartridgeData.MissileLimitsX)
        {
            if (horiz == limit)
            {
                return true;
            }
        }

        return vert == 0 || vert == (CartridgeData.KernelHeight - 8) / 2;
    }

    private void TurnOffRobotMissile()
    {
        if (_robotMissileDirection != CartridgeData.IdleMissileDirection)
        {
            _robotMissileDirection = 0;
        }

        _audV1 = 0;
    }

    private void TurnOffPlayerMissile()
    {
        _audV0 = 0;
        _playerMissileFlightTime = 0;
    }

    private void DeterminePlayerSpriteAnimation()
    {
        if (_playerAnimationIndex < CartridgeData.PlayerDeathAnim)
        {
            CheckPlayerOttoCollision();
            return;
        }

        if ((_playerAnimationIndex & 0x80) == 0)
        {
            DetermineDeathAnimationSprite();
            return;
        }

        _numberOfLives--;
        IncrementGameLevel(3);
    }

    private void DetermineDeathAnimationSprite()
    {
        byte previous = _playerAnimationIndex;
        _playerAnimationIndex++;
        _playerGraphicOffset = (previous & 2) == 0
            ? CartridgeData.PlayerHorizAnimationTable[0]
            : CartridgeData.PlayerHorizAnimationTable[3];
        _audF0 = (byte)((previous & 2) == 0 ? 0 : 1);
        _audV0 = 14;
        DeterminePlayerMissileActive(FrameInput.None);
    }

    private void CheckPlayerOttoCollision()
    {
        if (_evilOttoLaunchTimer >= 3 && (_frameCount & 1) == 0)
        {
            int ottoRight = _evilOttoHorizPos + 7;
            int playerRight = _playerHorizPos + 7;
            bool horizOverlap = ottoRight >= _playerHorizPos && playerRight >= _evilOttoHorizPos;
            bool vertOverlap = _evilOttoVertPos + CartridgeData.PlayerHeight - 1 >= _playerVertPos
                && _playerVertPos + CartridgeData.PlayerHeight + 8 >= _evilOttoVertPos;
            if (horizOverlap && vertOverlap)
            {
                BeginPlayerDeath();
                return;
            }
        }

        CheckPlayerHarmfulCollisions();
    }

    private void CheckPlayerHarmfulCollisions()
    {
        if (_overlaps.RobotMissileHitPlayer || _overlaps.PlayerHitRobot || _overlaps.PlayerHitPlayfield)
        {
            BeginPlayerDeath();
            return;
        }

        ReadJoystickAndMove();
    }

    private void BeginPlayerDeath()
    {
        _playerAnimationIndex = CartridgeData.PlayerDeathAnim;
        _audC0 = 8;
        _audioIndex = 8;
        DetermineDeathAnimationSprite();
    }

    private void ReadJoystickAndMove()
    {
        ReadJoystickAndMove(FrameInput.None);
    }

    private FrameInput _input;

    private void DeterminePlayerSpriteAnimation(FrameInput input)
    {
        _input = input;
        DeterminePlayerSpriteAnimation();
    }

    private void ReadJoystickAndMove(FrameInput input)
    {
        if (input.Equals(FrameInput.None) && !_input.Equals(FrameInput.None))
        {
            input = _input;
        }

        _temp02 = 0;
        _randomNumberMax = 127;
        byte direction = input.JoystickBits;
        if (direction == 0)
        {
            _playerAnimationIndex = CartridgeData.PlayerStandAnim;
            _playerGraphicOffset = 0;
            _playerMotion = 0;
            if (_frameCount == 0)
            {
                _attractModeTimer++;
                if (_attractModeTimer == 0)
                {
                    SetGameSelection();
                    DetermineEvilOttoParameters();
                    return;
                }
            }
        }
        else
        {
            _playerDirection = direction;
        }

        CheckForFireButtonPressed(input);
    }

    private void CheckForFireButtonPressed(FrameInput input)
    {
        byte anim = _playerAnimationIndex;
        if (anim < CartridgeData.PlayerHorizAnimationTable.Length)
        {
            _playerGraphicOffset = CartridgeData.PlayerHorizAnimationTable[anim];
        }

        if (!input.Fire)
        {
            DeterminePlayerMissileActive(input);
            return;
        }

        _playerMotion = 0;
        _playerGraphicOffset = CartridgeData.PlayerShootingAnimationTable[_playerDirection & 3];
        if (_playerMissileFlightTime == 0)
        {
            NextRandom();
            _playerMissileFlightTime = 1;
            _playerMissileDirection = _playerDirection;
            int dir = _playerDirection;
            _playerMissileHorizPos = (byte)(_playerHorizPos + CartridgeData.InitMissileXOffsetTable[dir]);
            _playerMissileVertPos = (byte)((_playerVertPos >> 1) + CartridgeData.InitMissileYOffsetTable[dir]);
            _audC0 = 10;
            _audioIndex = 0xFF;
        }

        DeterminePlayerMissileActive(input);
    }

    private void DeterminePlayerMissileActive(FrameInput input)
    {
        _input = input;
        if (_playerMissileFlightTime != 0)
        {
            int dir = _playerMissileDirection;
            _playerMissileVertPos = (byte)(_playerMissileVertPos + CartridgeData.VerticalPixelOffsets[dir]);
            sbyte horizStep = CartridgeData.HorizontalPixelOffsets[dir];
            _playerMissileWide = horizStep != 0;
            if (_playerMissileWide)
            {
                _playerMissileHorizPos = (byte)(_playerMissileHorizPos + (horizStep * 2));
            }

            if ((_audioIndex & 0x80) != 0)
            {
                DecayShiftedTone(ref _audioIndex, out _audV0, out _audF0);
            }
        }

        DetermineToMovePlayer();
    }

    private void DetermineToMovePlayer()
    {
        if (_playerAnimationIndex >= CartridgeData.PlayerDeathAnim)
        {
            DetermineEvilOttoParameters();
            return;
        }

        int sum = _playerMotion + CartridgeData.PlayerFractionalDelay;
        _playerMotion = (byte)sum;
        if (sum > 255)
        {
            if (_playerAnimationIndex == 0)
            {
                _playerAnimationIndex = CartridgeData.PlayerRunAnim + 1;
            }
            else
            {
                _playerAnimationIndex--;
            }

            SetPlayerPositions();
            return;
        }

        DetermineEvilOttoParameters();
    }

    private void SetPlayerPositions()
    {
        int dir = _playerDirection;
        _playerVertPos = (byte)(_playerVertPos + CartridgeData.VerticalPixelOffsets[dir]);
        _playerHorizPos = (byte)(_playerHorizPos + CartridgeData.HorizontalPixelOffsets[dir]);
        if (_playerHorizPos == 0)
        {
            IncrementGameLevel(2);
            return;
        }

        if (_playerHorizPos >= CartridgeData.XMaxPlayer)
        {
            IncrementGameLevel(3);
            return;
        }

        if (_playerVertPos < 2)
        {
            IncrementGameLevel(0);
            return;
        }

        if (_playerVertPos == CartridgeData.KernelHeight - (CartridgeData.PlayerHeight * 2))
        {
            IncrementGameLevel(1);
            return;
        }

        DetermineEvilOttoParameters();
    }

    private void DetermineEvilOttoParameters()
    {
        if ((_frameCount & 1) == 0
            && _robotVertPos[CartridgeData.MaxRobots - 2] == 0x7F
            && (_gameVariation & (CartridgeData.OttoInvincible | CartridgeData.OttoRebound)) != 0)
        {
            if (_evilOttoLaunchTimer >= 3)
            {
                DetermineEvilOttoMovement();
                return;
            }

            if (_frameCount == 0)
            {
                _evilOttoLaunchTimer++;
                _ottoVerticalDelta = 1;
                byte start = _playerStartingLocation;
                _evilOttoVertPos = CartridgeData.InitVerticalPosition[start];
                _prevEvilOttoVertPos = _evilOttoVertPos;
                _tempOttoVertPos = (byte)(_evilOttoVertPos + 16);
                _evilOttoHorizPos = CartridgeData.InitHorizontalPosition[start];
            }
        }

        _ottoVisible = _evilOttoLaunchTimer >= 3;
    }

    private void DetermineEvilOttoMovement()
    {
        _ottoVisible = true;
        bool lastRobotGone = _robotVertPos[0] == 0x7F;
        if (!lastRobotGone)
        {
            int sum = (_robotMotionDelay << 1) + _robotMotion;
            if (sum <= 255)
            {
                _ottoGraphicOffset = 1;
                return;
            }
        }

        _evilOttoVertPos = (byte)(_evilOttoVertPos + _ottoVerticalDelta);
        if (_evilOttoVertPos >= _prevEvilOttoVertPos)
        {
            if (_evilOttoVertPos >= _tempOttoVertPos)
            {
                _ottoVerticalDelta = -4;
                ChaseOttoHorizon();
                return;
            }

            DetermineOttoPosition();
            return;
        }

        _ottoVerticalDelta = 3;
        ChaseOttoHorizon();
    }

    private void ChaseOttoHorizon()
    {
        if (_prevEvilOttoVertPos < _playerVertPos)
        {
            _prevEvilOttoVertPos += 4;
        }

        _prevEvilOttoVertPos -= 2;
        int temp = _prevEvilOttoVertPos + 20;
        int cap = CartridgeData.KernelHeight - ((CartridgeData.PlayerHeight - 1) * 2);
        _tempOttoVertPos = (byte)(temp < cap + 1 ? temp : cap);
        DetermineOttoPosition();
    }

    private void DetermineOttoPosition()
    {
        if (_ottoVerticalDelta >= 0)
        {
            if (_prevEvilOttoVertPos + 5 < _evilOttoVertPos)
            {
                _evilOttoVertPos = _tempOttoVertPos;
                _ottoGraphicOffset = 14;
                return;
            }
        }

        DetermineOttoHorizPosition();
    }

    private void DetermineOttoHorizPosition()
    {
        if (_evilOttoHorizPos != _playerHorizPos)
        {
            if (_evilOttoHorizPos > _playerHorizPos)
            {
                _evilOttoHorizPos--;
            }
            else
            {
                _evilOttoHorizPos++;
            }
        }

        _ottoGraphicOffset = 1;
    }

    private void UpdateRobots()
    {
        NextRandom();
        int motion = _robotMotion + _robotMotionDelay;
        _robotMotion = (byte)motion;
        _delayRobotAnimation = motion > 255 ? (byte)1 : (byte)0;
        byte temp01 = 0;
        int x = 0;
        while (x < CartridgeData.MaxRobots)
        {
            if (_robotVertPos[x] == 0x7F)
            {
                x++;
                continue;
            }

            byte anim = _robotAnimationIndex[x];
            if (anim >= CartridgeData.RobotDeathAnim)
            {
                if (_playerCollisions[x] != 0)
                {
                    temp01++;
                }

                anim++;
                _robotAnimationIndex[x] = anim;
                if (anim >= CartridgeData.RobotDeathAnim + 4)
                {
                    SortRobotVariables(x);
                    IncrementScore(CartridgeData.ShootingRobotScore);
                    _numberRobotsKilled++;
                    continue;
                }

                x++;
                continue;
            }

            if (temp01 == 0 && _playerCollisions[x] != 0)
            {
                _robotAnimationIndex[x] = CartridgeData.RobotDeathAnim;
                if (_initRobotDelay != 0xFF)
                {
                    SortRobotVariables(x);
                }

                temp01++;
                x++;
                continue;
            }

            if (_delayRobotAnimation == 0)
            {
                x++;
                continue;
            }

            if (anim < CartridgeData.RobotLeftAnim - 1)
            {
                _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[anim];
                x++;
                continue;
            }

            if (anim == CartridgeData.PlayerStandAnim + 8)
            {
                if (_initRobotDelay != 0xFF)
                {
                    _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[anim];
                    x++;
                    continue;
                }

                DetermineRobotToMove();
                if (x != _compRobotToMove)
                {
                    _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[0];
                    x++;
                    continue;
                }

                if ((_randomHi & 0x80) != 0)
                {
                    byte playerTwoLine = (byte)(_playerVertPos >> 1);
                    if (playerTwoLine == _robotVertPos[x])
                    {
                        _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[0];
                    }
                    else if (playerTwoLine > _robotVertPos[x])
                    {
                        _robotAnimationIndex[x] = CartridgeData.RobotDownAnim;
                    }
                    else
                    {
                        _robotAnimationIndex[x] = (byte)(CartridgeData.RobotUpAnim + 1);
                    }
                }
                else
                {
                    DetermineRobotMovement(x);
                }

                x++;
                continue;
            }

            MoveRobot(x);
            x++;
        }
    }

    private void DetermineRobotToMove()
    {
        int y = 3;
        int acc = 0;
        for (; y >= 0; y--)
        {
            acc += 34;
            if (acc >= _playerHorizPos)
            {
                break;
            }
        }

        if (_playerVertPos < (CartridgeData.KernelHeight / 2) - CartridgeData.RobotHeight + 1)
        {
            y += 4;
        }

        _compRobotToMove = (byte)((y ^ _randomHi) & 7);
    }

    private void DetermineRobotMovement(int x)
    {
        if (_robotHorizPos[x] == _playerHorizPos)
        {
            _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[0];
            return;
        }

        _robotAnimationIndex[x] = _robotHorizPos[x] < _playerHorizPos
            ? CartridgeData.RobotRightAnim
            : CartridgeData.RobotLeftAnim;
    }

    private void MoveRobot(int x)
    {
        byte anim = _robotAnimationIndex[x];
        if (anim < CartridgeData.RobotRightAnim)
        {
            if (_robotHorizPos[x] <= _playerHorizPos)
            {
                _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[0];
                return;
            }

            _robotHorizPos[x]--;
            _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[Math.Min(anim, (byte)(CartridgeData.RobotAnimationTable.Length - 1))];
            return;
        }

        if (anim < CartridgeData.RobotUpAnim)
        {
            if (_robotHorizPos[x] >= _playerHorizPos)
            {
                _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[0];
                return;
            }

            _robotHorizPos[x]++;
            _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[Math.Min(anim, (byte)(CartridgeData.RobotAnimationTable.Length - 1))];
            return;
        }

        byte playerTwoLine = (byte)(_playerVertPos >> 1);
        if (anim < CartridgeData.RobotDownAnim)
        {
            if ((byte)(playerTwoLine + 3) == _robotVertPos[x])
            {
                _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[0];
                return;
            }

            if ((byte)(playerTwoLine + 3) < _robotVertPos[x])
            {
                if (x != 0 && _robotVertPos[x - 1] + CartridgeData.RobotHeight + 1 >= _robotVertPos[x])
                {
                    DetermineRobotMovement(x);
                    return;
                }

                if (anim is not (CartridgeData.RobotUpAnim or CartridgeData.RobotUpAnim + 2))
                {
                    _robotVertPos[x]--;
                }
            }
            else
            {
                DetermineRobotMovement(x);
                return;
            }
        }
        else
        {
            if (playerTwoLine <= _robotVertPos[x])
            {
                DetermineRobotMovement(x);
                return;
            }

            if (anim is not (CartridgeData.RobotDownAnim or CartridgeData.RobotDownAnim + 2))
            {
                byte next = _robotVertPos[x + 1];
                if (next != 0x7F && _robotVertPos[x] + CartridgeData.RobotHeight + 2 >= next)
                {
                    DetermineRobotMovement(x);
                    return;
                }

                _robotVertPos[x]++;
            }
        }

        if (anim < CartridgeData.RobotAnimationTable.Length)
        {
            _robotAnimationIndex[x] = CartridgeData.RobotAnimationTable[anim];
        }
    }

    private void SortRobotVariables(int x)
    {
        int saved = x;
        while (true)
        {
            byte nextVert = x + 1 < _robotVertPos.Length ? _robotVertPos[x + 1] : (byte)0x7F;
            _playerCollisions[x] = x + 1 < _playerCollisions.Length ? _playerCollisions[x + 1] : (byte)0;
            if (x + 1 < _robotAnimationIndex.Length)
            {
                _robotAnimationIndex[x] = _robotAnimationIndex[x + 1];
            }

            if (x + 1 < _robotHorizPos.Length)
            {
                _robotHorizPos[x] = _robotHorizPos[x + 1];
            }

            _robotVertPos[x] = nextVert;
            x++;
            if (nextVert == 0x7F)
            {
                break;
            }
        }

        _robotMotionDelay += 2;
        _audC1 = 8;
        _robotMissileSoundIndex = 0x0F;
        _ = saved;
    }

    private void DetermineToFireRobotMissile()
    {
        if ((_gameLevel >> 1) == 0)
        {
            UpdateRobotMissileSound(missileMoved: false);
            return;
        }

        if (_robotMissileDirection == CartridgeData.IdleMissileDirection)
        {
            _robotMissileFlightTime++;
            if ((_robotMissileFlightTime & 0x80) == 0)
            {
                UpdateRobotMissileSound(missileMoved: false);
                return;
            }

            _robotMissileDirection = 0;
        }

        if ((_gameVariation & CartridgeData.RobotShooting) == 0)
        {
            UpdateRobotMissileSound(missileMoved: false);
            return;
        }

        if (_robotMissileDirection == 0)
        {
            if (_delayRobotAnimation != 0)
            {
                UpdateRobotMissileSound(missileMoved: false);
                return;
            }

            _robotMissileDelay = 0xFF;
            int x = _frameCount & 7;
            if (_robotVertPos[x] == 0x7F || _robotAnimationIndex[x] >= CartridgeData.RobotDeathAnim)
            {
                UpdateRobotMissileSound(missileMoved: false);
                return;
            }

            int playerX = _playerHorizPos;
            int robotX = _robotHorizPos[x];
            if (playerX - 8 < robotX && playerX + 8 >= robotX)
            {
                byte dir = (_playerVertPos >> 1) >= _robotVertPos[x] ? (byte)4 : (byte)8;
                LaunchRobotMissile(x, dir);
            }
            else
            {
                int playerY = _playerVertPos >> 1;
                if (playerY - 6 < _robotVertPos[x] && playerY + 6 >= _robotVertPos[x])
                {
                    byte dir = robotX >= playerX ? (byte)2 : (byte)1;
                    LaunchRobotMissile(x, dir);
                }
            }
        }

        MoveRobotMissile();
    }

    private void LaunchRobotMissile(int x, byte direction)
    {
        if (_robotAnimationIndex[x] >= CartridgeData.RobotLeftAnim)
        {
            _robotAnimationIndex[x] = CartridgeData.RobotStandAnim;
        }

        _robotMissileSoundIndex = 0xFF;
        _robotMissileVertPos = (byte)(CartridgeData.InitRobotMissileYOffset[direction] + _robotVertPos[x]);
        _robotMissileHorizPos = (byte)(CartridgeData.InitRobotMissileXOffset[direction] + _robotHorizPos[x]);
        _robotMissileDirection = direction;
    }

    private void MoveRobotMissile()
    {
        _robotMissileWide = (_robotMissileDirection & 0x03) != 0;
        if (_gameLevel < 16)
        {
            int level = _gameLevel;
            bool odd = (level & 1) != 0;
            int index = level >> 1;
            int sum = CartridgeData.RobotMissileDelayTable[index] + _robotMissileDelay + (odd ? 1 : 0);
            _robotMissileDelay = (byte)sum;
            if (sum <= 255)
            {
                UpdateRobotMissileSound(missileMoved: false);
                return;
            }
        }

        if (_robotMissileDirection is 0 or CartridgeData.IdleMissileDirection)
        {
            UpdateRobotMissileSound(missileMoved: false);
            return;
        }

        if ((_robotMissileDirection & 0x0C) != 0)
        {
            if ((_robotMissileDirection & 0x04) != 0)
            {
                _robotMissileVertPos++;
            }
            else
            {
                _robotMissileVertPos--;
            }
        }

        if ((_robotMissileDirection & 0x03) != 0)
        {
            if ((_robotMissileDirection & 0x01) != 0)
            {
                _robotMissileHorizPos += 2;
            }
            else
            {
                _robotMissileHorizPos -= 2;
            }
        }

        UpdateRobotMissileSound(missileMoved: true);
    }

    private void UpdateRobotMissileSound(bool missileMoved)
    {
        if ((_robotMissileSoundIndex & 0x80) != 0)
        {
            if (missileMoved)
            {
                DecayShiftedTone(ref _robotMissileSoundIndex, out _audV1, out _audF1);
                _audC1 = 0x0E;
            }

            return;
        }

        byte heard = _robotMissileSoundIndex;
        _audV1 = heard;
        if (heard != 0)
        {
            _robotMissileSoundIndex--;
        }

        _audF1 = (byte)(heard ^ 0x0F);
        _audC1 = 8;
    }

    private static void DecayShiftedTone(ref byte index, out byte volume, out byte frequency)
    {
        volume = (byte)(index >> 1);
        byte nibble = (byte)(volume & 0x0F);
        if (nibble != 0)
        {
            index--;
        }

        frequency = (byte)(nibble ^ 0x0F);
    }

    private void SetCopyrightDigits()
    {
        _digits[0] = DigitKind.Blank;
        _digits[1] = DigitKind.Copyright0;
        _digits[2] = DigitKind.Copyright1;
        _digits[3] = DigitKind.Copyright2;
        _digits[4] = DigitKind.Copyright3;
        _digits[5] = DigitKind.Copyright4;
    }

    private void BuildDigits()
    {
        if (_playerScore[0] == 0 && _playerScore[1] == 0 && _playerScore[2] == 0)
        {
            return;
        }

        if ((_gameState & 0x80) != 0)
        {
            int shown = Math.Clamp((int)_numberOfLives, 0, FrameSnapshot.DigitCount);
            for (int i = 0; i < FrameSnapshot.DigitCount; i++)
            {
                _digits[i] = DigitKind.Blank;
            }

            for (int i = 0; i < shown; i++)
            {
                _digits[FrameSnapshot.DigitCount - 1 - i] = DigitKind.Life;
            }

            return;
        }

        if (_numberOfLives >= 0 && _robotVertPos[0] == 0x7F)
        {
            _digits[0] = (DigitKind)Math.Min((int)_numberRobotsKilled, 9);
            _digits[1] = DigitKind.Zero;
            for (int i = 2; i < FrameSnapshot.DigitCount; i++)
            {
                _digits[i] = DigitKind.Blank;
            }

            return;
        }

        _digits[0] = (DigitKind)(_playerScore[0] >> 4);
        _digits[1] = (DigitKind)(_playerScore[0] & 0x0F);
        _digits[2] = (DigitKind)(_playerScore[1] >> 4);
        _digits[3] = (DigitKind)(_playerScore[1] & 0x0F);
        _digits[4] = (DigitKind)(_playerScore[2] >> 4);
        _digits[5] = (DigitKind)(_playerScore[2] & 0x0F);
        for (int i = 0; i < 5; i++)
        {
            if (_digits[i] != DigitKind.Zero)
            {
                break;
            }

            _digits[i] = DigitKind.Blank;
        }
    }

    private void IncrementScore(byte addend)
    {
        byte thousands = _playerScore[1];
        byte carry = addend;
        for (int i = 2; i >= 0; i--)
        {
            int result = DecimalAdd(_playerScore[i], carry, out carry);
            _playerScore[i] = (byte)result;
        }

        bool extra1000 = (_gameVariation & CartridgeData.ExtraLife1000) != 0;
        bool extra2000 = (_gameVariation & CartridgeData.ExtraLife2000) != 0;
        if (!extra1000 && !extra2000)
        {
            return;
        }

        if (extra2000 && (thousands & 0x1F) != 0x19)
        {
            return;
        }

        if ((thousands & 0x0F) != 0x09)
        {
            return;
        }

        if (thousands == _playerScore[1])
        {
            return;
        }

        _gameState = ExtraLifeState;
        _numberOfLives++;
    }

    private static int DecimalAdd(byte a, byte b, out byte carry)
    {
        int lo = (a & 0x0F) + (b & 0x0F);
        int hi = (a >> 4) + (b >> 4);
        int c = 0;
        if (lo > 9)
        {
            lo += 6;
            hi += lo >> 4;
            lo &= 0x0F;
        }

        if (hi > 9)
        {
            hi += 6;
            c = 1;
            hi &= 0x0F;
        }

        carry = (byte)c;
        return (hi << 4) | lo;
    }

    private static byte BcdAdd(byte value, byte addend)
    {
        int result = DecimalAdd(value, addend, out byte carry);
        _ = carry;
        return (byte)result;
    }

    private byte NextRandom()
    {
        int a = _randomLo;
        a = (a << 1) & 0xFF;
        a ^= _randomLo;
        a = (a << 1) & 0xFF;
        int carry = (a >> 7) & 1;
        a = (a << 1) & 0xFF;
        int hi = (_randomHi << 1) | carry;
        carry = (_randomHi >> 7) & 1;
        _randomHi = (byte)(hi & 0xFF);
        int lo = (_randomLo << 1) | carry;
        _randomLo = (byte)(lo & 0xFF);
        a = _randomHi & 0x7F;
        byte temp01 = (byte)a;
        while (true)
        {
            int sum = a + _temp02;
            if (sum <= _randomNumberMax)
            {
                return (byte)sum;
            }

            temp01 >>= 1;
            a = temp01;
        }
    }

    private void ComputeOverlaps()
    {
        _overlaps = default;
        ReadOnlySpan<byte> playerGraphic = PlayerGraphicSpan();
        int playerTop = _playerVertPos;
        if (PlayerInRoom)
        {
            _overlaps.PlayerHitPlayfield = Playfield.SpriteHitsPlayfield(
                _mazeOffset, _mazePF0Value, _playerStartingLocation, Playfield.SpriteColorClock(_playerHorizPos), playerTop, CartridgeData.PlayerHeight, playerGraphic, PlayerReflects());
        }

        bool playerMissile = _playerMissileFlightTime != 0;
        bool robotMissile = _robotMissileDirection is not (0 or CartridgeData.IdleMissileDirection);
        int playerMissileY = _playerMissileVertPos * 2;
        int robotMissileY = _robotMissileVertPos * 2;
        int playerMissileW = Playfield.MissileWidth(_playerMissileWide);
        int playerMissileH = Playfield.MissileHeight(_playerMissileWide);
        int robotMissileW = Playfield.MissileWidth(_robotMissileWide);
        int robotMissileH = Playfield.MissileHeight(_robotMissileWide);

        if (playerMissile)
        {
            _overlaps.PlayerMissileHitPlayfield = MissileHitsPlayfield(
                Playfield.SpriteColorClock(_playerMissileHorizPos), playerMissileY, playerMissileH);
        }

        if (robotMissile)
        {
            _overlaps.RobotMissileHitPlayfield = MissileHitsPlayfield(
                Playfield.SpriteColorClock(_robotMissileHorizPos), robotMissileY, robotMissileH);
        }

        if (playerMissile && robotMissile
            && BoxesOverlap(_playerMissileHorizPos, playerMissileY, playerMissileW, playerMissileH, _robotMissileHorizPos, robotMissileY, robotMissileW, robotMissileH))
        {
            _overlaps.MissilesCollided = true;
        }

        int playerDisplayHeight = Playfield.DisplayHeight(CartridgeData.PlayerHeight);
        if (robotMissile && PlayerInRoom
            && Playfield.MissileHitsSprite(
                _robotMissileHorizPos, robotMissileY, robotMissileW, robotMissileH,
                _playerHorizPos, playerTop, CartridgeData.PlayerHeight, playerGraphic, PlayerReflects()))
        {
            _overlaps.RobotMissileHitPlayer = true;
        }

        if (playerMissile && _ottoVisible
            && BoxesOverlap(_playerMissileHorizPos, playerMissileY, playerMissileW, playerMissileH, _evilOttoHorizPos, _evilOttoVertPos, 8, playerDisplayHeight))
        {
            _overlaps.PlayerMissileHitOtto = true;
        }

        Array.Clear(_playerCollisions);
        for (int i = 0; i < CartridgeData.MaxRobots; i++)
        {
            if (_robotVertPos[i] == 0x7F)
            {
                continue;
            }

            int robotTop = (_robotVertPos[i] * 2) + Playfield.RobotKernelPreambleScanlines;
            int robotX = Playfield.RobotColorClock(_robotHorizPos[i]);
            ReadOnlySpan<byte> graphic = RobotGraphicSpan(i);
            bool hitPf = Playfield.SpriteHitsPlayfield(
                _mazeOffset, _mazePF0Value, _playerStartingLocation, robotX, robotTop, CartridgeData.RobotHeight, graphic);
            bool hitPlayer = PlayerInRoom
                && Playfield.SpritesOverlap(
                    Playfield.SpriteColorClock(_playerHorizPos), playerTop, playerGraphic, PlayerReflects(),
                    robotX, robotTop, graphic);
            bool hitPlayerMissile = playerMissile
                && Playfield.MissileHitsSprite(
                    Playfield.SpriteColorClock(_playerMissileHorizPos), playerMissileY, playerMissileW, playerMissileH,
                    robotX, robotTop, CartridgeData.RobotHeight, graphic);
            bool hitRobotMissile = robotMissile
                && Playfield.MissileHitsSprite(
                    Playfield.SpriteColorClock(_robotMissileHorizPos), robotMissileY, robotMissileW, robotMissileH,
                    robotX, robotTop, CartridgeData.RobotHeight, graphic);
            if (hitPlayer)
            {
                _overlaps.PlayerHitRobot = true;
            }

            if (hitPlayerMissile)
            {
                _overlaps.PlayerMissileHitRobot = true;
            }

            if (hitRobotMissile)
            {
                _overlaps.RobotMissileHitRobot = true;
            }

            if (hitPf || hitPlayer || hitPlayerMissile || hitRobotMissile)
            {
                _playerCollisions[i] = 0x80;
            }
        }
    }

    private bool MissileHitsPlayfield(int colorClock, int top, int height)
    {
        for (int dy = 0; dy < height; dy++)
        {
            if (Playfield.IsSolid(_mazeOffset, _mazePF0Value, _playerStartingLocation, colorClock, top + dy))
            {
                return true;
            }
        }

        return false;
    }

    private static bool BoxesOverlap(int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh)
        => ax < bx + bw && ax + aw > bx && ay < by + bh && ay + ah > by;

    private bool PlayerInRoom => (_gameState & 0x80) == 0;

    private bool PlayerReflects() => (_playerDirection & 0x04) != 0;

    private ReadOnlySpan<byte> PlayerGraphicSpan()
    {
        int offset = Math.Min(_playerGraphicOffset, CartridgeData.PlayerSprites.Length - CartridgeData.PlayerHeight);
        return CartridgeData.PlayerSprites.AsSpan(offset, CartridgeData.PlayerHeight);
    }

    private ReadOnlySpan<byte> RobotGraphicSpan(int index)
    {
        byte anim = Math.Min(_robotAnimationIndex[index], (byte)(CartridgeData.RobotGraphicOffsets.Length - 1));
        int offset = CartridgeData.RobotGraphicOffsets[anim];
        return CartridgeData.RobotGraphics.AsSpan(offset, CartridgeData.RobotHeight);
    }

    private void SetColors()
    {
        if (_numberOfLives < 0)
        {
            if (_colorEor == 0)
            {
                _colorPlayer = 0;
                _colorRobot = 0;
            }
        }
        else
        {
            _colorPlayer = _initRobotDelay == 0xFF ? CartridgeData.PlayerColor : (byte)0;
            _colorRobot = CartridgeData.RobotColorTable[(_gameLevel >> 1) & 7];
            _colorPlayfield = CartridgeData.PlayfieldColor;
            _colorBackground = 0;
        }

        ApplyExitAudio();
    }

    private void ApplyExitAudio()
    {
        if ((_gameState & 0x80) == 0)
        {
            return;
        }

        if (_audioIndex == 0)
        {
            _audV0 = 0;
            return;
        }

        if ((_frameCount & 7) == 0)
        {
            int index = Math.Min(_audioIndex, CartridgeData.AudioFrequencyTable.Length - 1);
            _audF0 = CartridgeData.AudioFrequencyTable[index];
            _audioIndex--;
        }

        _audC0 = 13;
        _audV0 = 13;
    }

    private FrameSnapshot Capture()
    {
        bool inRoom = PlayerInRoom;
        var robots = new RobotView[CartridgeData.MaxRobots];
        for (int i = 0; i < robots.Length; i++)
        {
            robots[i] = new RobotView(_robotHorizPos[i], _robotVertPos[i], _robotAnimationIndex[i], inRoom && _robotVertPos[i] != 0x7F);
        }

        return new FrameSnapshot
        {
            MazeNumber = _mazeNumber == 0xFF ? (byte)0 : _mazeNumber,
            MazeOffset = _mazeOffset,
            MazePF0Value = _mazePF0Value,
            GameState = _gameState,
            GameSelection = _gameSelection,
            GameVariation = _gameVariation,
            GameLevel = _gameLevel,
            Lives = _numberOfLives,
            FrameCount = _frameCount,
            PlayerHoriz = _playerHorizPos,
            PlayerVert = _playerVertPos,
            PlayerDirection = _playerDirection,
            PlayerAnimationIndex = _playerAnimationIndex,
            PlayerGraphicOffset = _playerGraphicOffset,
            PlayerReflect = PlayerReflects(),
            PlayerVisible = inRoom,
            PlayerMissileHoriz = _playerMissileHorizPos,
            PlayerMissileVert = _playerMissileVertPos,
            PlayerMissileActive = inRoom && _playerMissileFlightTime != 0,
            PlayerMissileWide = _playerMissileWide,
            RobotMissileHoriz = _robotMissileHorizPos,
            RobotMissileVert = _robotMissileVertPos,
            RobotMissileDirection = _robotMissileDirection,
            RobotMissileActive = inRoom && _robotMissileDirection is not (0 or CartridgeData.IdleMissileDirection),
            RobotMissileWide = _robotMissileWide,
            OttoHoriz = _evilOttoHorizPos,
            OttoVert = _evilOttoVertPos,
            OttoGraphicOffset = _ottoGraphicOffset,
            OttoVisible = inRoom && _ottoVisible && _numberOfLives >= 0,
            UpperPlayfieldLimit = _upperPlayfieldLimit,
            LowerPlayfieldLimit = _lowerPlayfieldLimit,
            PlayerStartingLocation = _playerStartingLocation,
            ColorPlayer = _colorPlayer,
            ColorRobot = _colorRobot,
            ColorPlayfield = _colorPlayfield,
            ColorBackground = _colorBackground,
            ColorScore = (byte)(CartridgeData.ScoreColor ^ _colorEor),
            AudC0 = _audC0,
            AudF0 = _audF0,
            AudV0 = _audV0,
            AudC1 = _audC1,
            AudF1 = _audF1,
            AudV1 = _audV1,
            InitRobotDelay = _initRobotDelay,
            NumberRobotsKilled = _numberRobotsKilled,
            Score = [_playerScore[0], _playerScore[1], _playerScore[2]],
            Digits = (DigitKind[])_digits.Clone(),
            Robots = robots,
            Attract = _numberOfLives < 0,
        };
    }

    private struct Overlaps
    {
        public bool PlayerHitPlayfield;
        public bool PlayerHitRobot;
        public bool PlayerMissileHitPlayfield;
        public bool PlayerMissileHitRobot;
        public bool PlayerMissileHitOtto;
        public bool RobotMissileHitPlayfield;
        public bool RobotMissileHitPlayer;
        public bool RobotMissileHitRobot;
        public bool MissilesCollided;
    }
}
