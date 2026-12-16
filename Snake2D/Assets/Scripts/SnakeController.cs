using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class SnakeController : MonoBehaviour
{
    [Header("Board Settings")]
    [SerializeField] private GameObject board;
    [SerializeField] private int boardWidth;
    [SerializeField] private int boardHeight;

    [Header("Prefabs & Objects")]
    [SerializeField] private GameObject snakePartPrefab;
    [SerializeField] private GameObject apple;
    [SerializeField] private GameObject bombPrefab;
    [SerializeField] private GameObject explosionPrefab;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip appleCollectSound;
    [SerializeField] private AudioClip bombExplosionSound;
    [SerializeField] private AudioClip gameOverSound;

    private AudioSource musicSource;
    private AudioSource soundSource;

    [Header("Bomb Settings")]
    [SerializeField] private int maxBombsLimit = 10;
    [SerializeField] private int scorePerNewBomb = 5;
    [SerializeField] private float startBombSpawnInterval = 7f;
    [SerializeField] private float minBombSpawnInterval = 2.5f;
    [SerializeField] private float bombLifeTime = 2f;
    private List<GameObject> activeBombs = new List<GameObject>();
    private float currentBombSpawnInterval;

    [Header("UI Controls")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private Toggle ignoreWall;
    [SerializeField] private Toggle increaseSpeed;
    [SerializeField] private TMP_Dropdown skinDropdown;

    [Header("UI Text")]
    [SerializeField] private TextMeshProUGUI recordText;
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("Gameplay Speed")]
    [SerializeField] private float startMoveInterval = 0.3f;
    [SerializeField] private float minMoveInterval = 0.05f;

    private float[] xPositions;
    private float[] yPositions;

    private List<SnakePartController> snakeParts;

    private Vector2 direction;
    private Vector2 nextDirection;

    private int headX;
    private int headY;

    private float moveInterval;
    private float nextMoveTime;

    private bool isGameRunning;
    private bool isPaused;

    private int score;
    private int record;
    private Color snakeColor = Color.blue;

    private readonly Color[] rainbowColors = {
        Color.red,
        new Color(1f, 0.5f, 0f),
        Color.yellow,
        Color.green,
        Color.blue,
        new Color(0.29f, 0f, 0.51f),
        new Color(0.56f, 0f, 1f)
    };

    private Gradient runtimeGradient;

    private Coroutine bombTimerCoroutine;
    private Coroutine bombSpawnCoroutine;

    private void Start()
    {
        SetupGradient();

        musicSource = gameObject.AddComponent<AudioSource>();
        soundSource = gameObject.AddComponent<AudioSource>();

        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.volume = 0.4f;
        musicSource.Play();

        menuPanel.SetActive(true);

        record = PlayerPrefs.GetInt("Record", 0);
        recordText.text = $"Рекорд: {record:000}";

        skinDropdown.onValueChanged.AddListener(delegate { ChangeSkin(); });

        InitBoard();
        InitSnake();
        SetAppleRandomPosition();
    }

    private void SetupGradient()
    {
        runtimeGradient = new Gradient();

        GradientColorKey[] colorKeys = new GradientColorKey[7];
        colorKeys[0] = new GradientColorKey(Color.red, 0.0f);
        colorKeys[1] = new GradientColorKey(new Color(1f, 0.5f, 0f), 0.16f);
        colorKeys[2] = new GradientColorKey(Color.yellow, 0.33f);
        colorKeys[3] = new GradientColorKey(Color.green, 0.5f);
        colorKeys[4] = new GradientColorKey(Color.blue, 0.66f);
        colorKeys[5] = new GradientColorKey(new Color(0.29f, 0f, 0.51f), 0.83f);
        colorKeys[6] = new GradientColorKey(new Color(0.56f, 0f, 1f), 1.0f);

        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
        alphaKeys[0] = new GradientAlphaKey(1.0f, 0.0f);
        alphaKeys[1] = new GradientAlphaKey(1.0f, 1.0f);

        runtimeGradient.SetKeys(colorKeys, alphaKeys);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }

        if (!isGameRunning || isPaused)
        {
            return;
        }

        HandleInput();

        if (Time.time >= nextMoveTime)
        {
            MoveSnake();
            nextMoveTime = Time.time + moveInterval;
        }
    }

    private void TogglePause()
    {
        if (!isGameRunning) return;

        isPaused = !isPaused;

        foreach (var bomb in activeBombs)
        {
            if (bomb != null)
            {
                Animator bombAnimator = bomb.GetComponent<Animator>();
                if (bombAnimator != null)
                {
                    bombAnimator.speed = isPaused ? 0f : 1f;
                }
            }
        }

        if (isPaused)
        {
            musicSource.Pause();
            menuPanel.SetActive(true);
        }
        else
        {
            musicSource.UnPause();
            menuPanel.SetActive(false);
            nextMoveTime = Time.time + moveInterval;
        }
    }

    private void HandleInput()
    {
        var keyboard = Keyboard.current;

        if (keyboard.upArrowKey.wasPressedThisFrame && direction != Vector2.down)
        {
            nextDirection = Vector2.up;
        }
        else if (keyboard.downArrowKey.wasPressedThisFrame && direction != Vector2.up)
        {
            nextDirection = Vector2.down;
        }
        else if (keyboard.leftArrowKey.wasPressedThisFrame && direction != Vector2.right)
        {
            nextDirection = Vector2.left;
        }
        else if (keyboard.rightArrowKey.wasPressedThisFrame && direction != Vector2.left)
        {
            nextDirection = Vector2.right;
        }
    }

    public void OnStartButtonClick()
    {
        if (isPaused)
        {
            isPaused = false;
            musicSource.UnPause();
            menuPanel.SetActive(false);
            nextMoveTime = Time.time + moveInterval;
            return;
        }

        if (!musicSource.isPlaying)
        {
            musicSource.Play();
        }

        ChangeSkin();
        menuPanel.SetActive(false);

        isGameRunning = true;
        isPaused = false;

        moveInterval = startMoveInterval;
        currentBombSpawnInterval = startBombSpawnInterval;
        score = 0;
        nextMoveTime = Time.time;

        scoreText.text = "000";

        InitSnake();
        SetAppleRandomPosition();

        if (bombSpawnCoroutine != null) StopCoroutine(bombSpawnCoroutine);
        if (bombTimerCoroutine != null) StopCoroutine(bombTimerCoroutine);

        ClearAllBombs();

        SpawnBombsWave();
        bombSpawnCoroutine = StartCoroutine(BombSpawnRoutine());
    }

    private void GameOver()
    {
        if (bombTimerCoroutine != null) StopCoroutine(bombTimerCoroutine);
        if (bombSpawnCoroutine != null) StopCoroutine(bombSpawnCoroutine);

        ClearAllBombs();

        soundSource.PlayOneShot(gameOverSound);
        menuPanel.SetActive(true);
        isGameRunning = false;
    }

    private void MoveSnake()
    {
        headX += (int)nextDirection.x;
        headY += (int)nextDirection.y;

        if (CheckWalls() && !ignoreWall.isOn)
        {
            GameOver();
            return;
        }

        Vector2 newPos = new Vector2(xPositions[headX], yPositions[headY]);
        CheckBombCollision(newPos);

        bool ateApple = Mathf.Approximately(newPos.x, apple.transform.position.x) &&
                        Mathf.Approximately(newPos.y, apple.transform.position.y);

        SnakePartController newHead;

        if (ateApple)
        {
            newHead = CreatePart(headX, headY);
            SetAppleRandomPosition();
            IncreaseScore();
            soundSource.PlayOneShot(appleCollectSound);

            if (increaseSpeed.isOn && moveInterval > minMoveInterval)
            {
                moveInterval *= 0.95f;
            }

            if (currentBombSpawnInterval > minBombSpawnInterval)
            {
                currentBombSpawnInterval *= 0.95f;
            }
        }
        else
        {
            newHead = snakeParts[snakeParts.Count - 1];
            snakeParts.RemoveAt(snakeParts.Count - 1);

            var newTail = snakeParts[snakeParts.Count - 1];
            var beforeTail = snakeParts[snakeParts.Count - 2];

            Vector2 dir = beforeTail.transform.position - newTail.transform.position;
            newTail.SetTail(dir.normalized);
        }

        newHead.SetHead(nextDirection);
        newHead.transform.position = newPos;

        var oldHead = snakeParts[0];

        if (nextDirection == direction)
        {
            oldHead.SetBody(direction);
        }
        else
        {
            oldHead.SetCorner(nextDirection);
        }

        snakeParts.Insert(0, newHead);

        ApplyCurrentSkin();

        for (int i = 1; i < snakeParts.Count; i++)
        {
            var part = snakeParts[i];

            if (Mathf.Approximately(part.transform.position.x, newPos.x) &&
                Mathf.Approximately(part.transform.position.y, newPos.y))
            {
                GameOver();
                return;
            }
        }

        direction = nextDirection;
    }

    private void IncreaseScore()
    {
        score++;

        if (score > record)
        {
            record = score;
            PlayerPrefs.SetInt("Record", record);
            PlayerPrefs.Save();
        }

        scoreText.text = score.ToString("000");
        recordText.text = $"Рекорд: {record:000}";
    }

    private bool CheckWalls()
    {
        bool wrapped = false;

        if (headX < 0)
        {
            headX = boardWidth - 1;
            wrapped = true;
        }
        else if (headX >= boardWidth)
        {
            headX = 0;
            wrapped = true;
        }

        if (headY < 0)
        {
            headY = boardHeight - 1;
            wrapped = true;
        }
        else if (headY >= boardHeight)
        {
            headY = 0;
            wrapped = true;
        }

        return wrapped;
    }

    private void CheckBombCollision(Vector2 position)
    {
        for (int i = activeBombs.Count - 1; i >= 0; i--)
        {
            GameObject bomb = activeBombs[i];
            if (bomb == null) continue;

            if (Mathf.Approximately(position.x, bomb.transform.position.x) &&
                Mathf.Approximately(position.y, bomb.transform.position.y))
            {
                score -= 3;

                soundSource.PlayOneShot(bombExplosionSound);
                Instantiate(explosionPrefab, bomb.transform.position, Quaternion.identity);

                Destroy(bomb);
                activeBombs.RemoveAt(i);

                if (score < 0)
                {
                    GameOver();
                    return;
                }

                scoreText.text = score.ToString("000");
            }
        }
    }

    private void InitBoard()
    {
        xPositions = new float[boardWidth];
        yPositions = new float[boardHeight];

        var size = board.GetComponent<Renderer>().bounds.size;

        float xStep = size.x / boardWidth;
        float yStep = size.y / boardHeight;

        float startX = board.transform.position.x - size.x / 2 + xStep / 2;
        float startY = board.transform.position.y - size.y / 2 + yStep / 2;

        for (int i = 0; i < boardWidth; i++)
        {
            xPositions[i] = startX + i * xStep;
        }

        for (int i = 0; i < boardHeight; i++)
        {
            yPositions[i] = startY + i * yStep;
        }
    }

    private void InitSnake()
    {
        if (snakeParts != null)
        {
            foreach (var part in snakeParts)
            {
                Destroy(part.gameObject);
            }
        }

        direction = Vector2.left;
        nextDirection = Vector2.left;

        headX = boardWidth / 2;
        headY = boardHeight / 2;

        var head = CreatePart(headX, headY);
        head.SetHead(direction);

        var body = CreatePart(headX + 1, headY);
        body.SetBody(direction);

        var tail = CreatePart(headX + 2, headY);
        tail.SetTail(direction);

        snakeParts = new List<SnakePartController> { head, body, tail };

        ApplyCurrentSkin();
    }

    private SnakePartController CreatePart(int x, int y)
    {
        var obj = Instantiate(snakePartPrefab);
        obj.transform.position = new Vector2(xPositions[x], yPositions[y]);
        return obj.GetComponent<SnakePartController>();
    }

    private void SetAppleRandomPosition()
    {
        int attempts = 0;
        float x;
        float y;

        do
        {
            x = xPositions[Random.Range(0, xPositions.Length)];
            y = yPositions[Random.Range(0, yPositions.Length)];

            attempts++;

            if (attempts > 100) break;

        } while (snakeParts.Any(p =>
            Mathf.Approximately(p.transform.position.x, x) &&
            Mathf.Approximately(p.transform.position.y, y)));

        apple.transform.position = new Vector2(x, y);
    }

    public void ChangeSkin()
    {
        ApplyCurrentSkin();
    }

    private void ApplyCurrentSkin()
    {
        if (snakeParts == null || snakeParts.Count == 0) return;

        int skinIndex = skinDropdown.value;

        switch (skinIndex)
        {
            case 0: snakeColor = Color.blue; break;
            case 1: snakeColor = Color.green; break;
            case 2: snakeColor = Color.white; break;
            case 3: snakeColor = Color.red; break;
            case 4: snakeColor = new Color(1f, 0.5f, 0f); break;
            case 5: snakeColor = Color.yellow; break;
            case 6: snakeColor = new Color(0.29f, 0f, 0.51f); break;
            case 7: snakeColor = new Color(0.56f, 0f, 1f); break;
        }

        for (int i = 0; i < snakeParts.Count; i++)
        {
            if (snakeParts[i] == null) continue;

            var renderer = snakeParts[i].GetComponent<SpriteRenderer>();

            if (skinIndex <= 7)
            {
                renderer.color = snakeColor;
            }
            else if (skinIndex == 8)
            {
                renderer.color = rainbowColors[i % rainbowColors.Length];
            }
            else if (skinIndex == 9)
            {
                float t = snakeParts.Count > 1 ? (float)i / (snakeParts.Count - 1) : 0f;
                renderer.color = runtimeGradient.Evaluate(t);
            }
        }
    }

    private void SpawnBombsWave()
    {
        if (activeBombs.Count > 0)
        {
            ExplodeAllBombs();
        }

        if (bombTimerCoroutine != null) StopCoroutine(bombTimerCoroutine);

        int targetBombCount = 1 + (score / scorePerNewBomb);
        targetBombCount = Mathf.Min(targetBombCount, maxBombsLimit);

        for (int i = 0; i < targetBombCount; i++)
        {
            SpawnSingleBomb();
        }

        bombTimerCoroutine = StartCoroutine(BombTimerRoutine());
    }

    private void SpawnSingleBomb()
    {
        int attempts = 0;
        float x;
        float y;

        do
        {
            x = xPositions[Random.Range(0, xPositions.Length)];
            y = yPositions[Random.Range(0, yPositions.Length)];

            attempts++;

            if (attempts > 100) return;

        } while (
            snakeParts.Any(p =>
                Mathf.Approximately(p.transform.position.x, x) &&
                Mathf.Approximately(p.transform.position.y, y))
            ||
            (Mathf.Approximately(apple.transform.position.x, x) &&
             Mathf.Approximately(apple.transform.position.y, y))
            ||
            activeBombs.Any(b =>
                b != null &&
                Mathf.Approximately(b.transform.position.x, x) &&
                Mathf.Approximately(b.transform.position.y, y))
        );

        GameObject newBomb = Instantiate(bombPrefab, new Vector2(x, y), Quaternion.identity);
        activeBombs.Add(newBomb);
    }

    private System.Collections.IEnumerator BombTimerRoutine()
    {
        float elapsed = 0f;
        while (elapsed < bombLifeTime)
        {
            if (!isPaused && isGameRunning)
            {
                elapsed += Time.deltaTime;
            }
            yield return null;
        }

        ExplodeAllBombs();
    }

    private System.Collections.IEnumerator BombSpawnRoutine()
    {
        while (isGameRunning)
        {
            float elapsed = 0f;
            while (elapsed < currentBombSpawnInterval)
            {
                if (!isPaused) elapsed += Time.deltaTime;
                yield return null;
            }

            if (isGameRunning && !isPaused)
            {
                SpawnBombsWave();
            }
        }
    }

    private void ExplodeAllBombs()
    {
        bool playedSound = false;

        foreach (var bomb in activeBombs)
        {
            if (bomb != null)
            {
                if (!playedSound)
                {
                    soundSource.PlayOneShot(bombExplosionSound);
                    playedSound = true;
                }

                Instantiate(explosionPrefab, bomb.transform.position, Quaternion.identity);
                Destroy(bomb);
            }
        }
        activeBombs.Clear();
    }

    private void ClearAllBombs()
    {
        foreach (var bomb in activeBombs)
        {
            if (bomb != null) Destroy(bomb);
        }
        activeBombs.Clear();
    }
}