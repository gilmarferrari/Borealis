using TMPro;
using UnityEngine;

public class MapGenerationController : MonoBehaviour
{
    private const float SpawnAheadDistance = 20f;
    private const float StartingPlatformWidth = 20f;
    private const float PlatformThickness = 0.55f;

    private readonly PlatformGenerationDirector _director = new PlatformGenerationDirector();
    private GameObject _player;
    private GameObject _previousPlatform;
    private Camera _camera;
    private float _previousPlatformWidth;
    private float _previousPlatformY;
    private float _plannedSpeed;
    private int _plannedScore;
    private PlatformGenerationPlan _nextPlan;
    private ArcadePresentationController _presentation;

    public TextMeshProUGUI PlatformSpeedLabel;
    public GameObject CoinPrefab;

    void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player");
        _camera = Camera.main;
        _presentation = FindObjectOfType<ArcadePresentationController>();
        var cameraX = _camera != null ? _camera.transform.position.x : 0f;
        _previousPlatform = GameObject.FindGameObjectWithTag("Platform");

        if (_previousPlatform == null)
        {
            _previousPlatform = CreatePlatform(new Vector3(cameraX, -1.9f, 0f), StartingPlatformWidth, PlatformThickness, GetPlatformSpeed(), 0.08f);
        }

        _previousPlatformWidth = StartingPlatformWidth;
        _previousPlatformY = _previousPlatform.transform.position.y;
        var initialSpeed = GetPlatformSpeed();
        _previousPlatform.GetComponent<PlatformController>().Configure(StartingPlatformWidth, PlatformThickness, initialSpeed, 0.08f);
        SpawnCoin(_previousPlatform.transform.position, _previousPlatformWidth, PlatformThickness, initialSpeed);
        PlanNextPlatform();
    }

    void FixedUpdate()
    {
        var currentScore = _player.GetComponent<PlayerController>().Player.Score;
        if (currentScore != _plannedScore)
        {
            PlanNextPlatform();
        }

        _plannedSpeed = GetPlatformSpeed();
        if (PlatformSpeedLabel != null)
        {
            PlatformSpeedLabel.text = $"SPEED {_plannedSpeed * 100f:0} M/S";
        }
        if (_presentation != null)
        {
            _presentation.SetScrollSpeed(_plannedSpeed * 50f);
        }

        if (_previousPlatform == null)
        {
            return;
        }

        var cameraX = _camera != null ? _camera.transform.position.x : 0f;
        var nextSpawnX = cameraX + SpawnAheadDistance;
        var availableCenterDistance = nextSpawnX - _previousPlatform.transform.position.x;
        if (availableCenterDistance >= _nextPlan.CenterDistance)
        {
            SpawnNextPlatform(nextSpawnX);
        }
    }

    private void PlanNextPlatform()
    {
        var playerController = _player.GetComponent<PlayerController>();
        var playerBody = _player.GetComponent<Rigidbody2D>();
        var playerCollider = _player.GetComponent<Collider2D>();
        var playerHalfWidth = playerCollider != null ? playerCollider.bounds.extents.x : 0.5f;
        var gravityScale = playerBody != null ? playerBody.gravityScale : 1f;

        _plannedSpeed = GetPlatformSpeed();
        _plannedScore = playerController.Player.Score;
        _nextPlan = _director.CreateNext(
            _previousPlatformY,
            _previousPlatformWidth,
            _plannedSpeed * 50f,
            playerController.Player.JumpForce,
            gravityScale,
            playerHalfWidth,
            SpawnAheadDistance,
            playerController.Player.Score);
    }

    private void SpawnNextPlatform(float spawnX)
    {
        var position = new Vector3(spawnX, _nextPlan.Height, 0f);
        _previousPlatform = CreatePlatform(position, _nextPlan.Width, PlatformThickness, _plannedSpeed, _nextPlan.Difficulty);
        _previousPlatformWidth = _nextPlan.Width;
        _previousPlatformY = _nextPlan.Height;
        SpawnCoin(position, _nextPlan.Width, PlatformThickness, _plannedSpeed);
        PlanNextPlatform();
    }

    private void SpawnCoin(Vector3 platformPosition, float platformWidth, float platformThickness, float platformSpeed)
    {
        if (CoinPrefab == null)
        {
            return;
        }

        var horizontalOffset = Random.Range(-platformWidth * 0.28f, platformWidth * 0.28f);
        var heightAbovePlatform = Random.Range(0.7f, 1.8f);
        var coinPosition = new Vector3(
            platformPosition.x + horizontalOffset,
            platformPosition.y + platformThickness * 0.5f + heightAbovePlatform,
            platformPosition.z);
        var coin = Instantiate(CoinPrefab, coinPosition, Quaternion.identity);
        coin.name = "Procedural Coin";
        coin.transform.localScale = Vector3.one * 2f;
        var coinController = coin.GetComponent<CoinController>();
        if (coinController == null)
        {
            coinController = coin.AddComponent<CoinController>();
        }

        coinController.Configure(platformSpeed, _camera);
    }

    private GameObject CreatePlatform(Vector3 position, float width, float height, float speed, float difficulty)
    {
        var platform = new GameObject("Procedural Platform");
        platform.tag = "Platform";
        platform.transform.position = position;
        platform.AddComponent<BoxCollider2D>();
        var controller = platform.AddComponent<PlatformController>();
        controller.Configure(width, height, speed, difficulty);
        return platform;
    }

    private float GetPlatformSpeed()
    {
        var speed = 0.1f;
        var score = _player.GetComponent<PlayerController>().Player.Score;

        if (score > 40)
        {
            speed = 0.24f;
        }
        else if (score > 30)
        {
            speed = 0.20f;
        }
        else if (score > 20)
        {
            speed = 0.16f;
        }
        else if (score > 10)
        {
            speed = 0.12f;
        }

        return speed * GameSettings.PlatformGenerationSpeedFactor;
    }
}
