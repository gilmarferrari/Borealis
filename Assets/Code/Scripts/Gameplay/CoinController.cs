using System.Collections;
using UnityEngine;

public class CoinController : MonoBehaviour
{
    private const float BobAmplitude = 0.12f;
    private const float BobFrequency = 5f;
    private const float CollectAnimationDuration = 0.22f;

    private float _speed;
    private float _restY;
    private float _bobPhase;
    private float _cameraX;
    private Vector3 _baseScale;
    private Color _baseColor;
    private SpriteRenderer _renderer;
    private Collider2D _coinCollider;
    private bool _isConfigured;
    private bool _isCollected;

    public void Configure(float platformSpeed, Camera camera)
    {
        _speed = Mathf.Max(0f, platformSpeed);
        _cameraX = camera != null ? camera.transform.position.x : 0f;
        _restY = transform.position.y;
        _baseScale = transform.localScale;
        _bobPhase = Random.Range(0f, Mathf.PI * 2f);
        _renderer = GetComponent<SpriteRenderer>();
        _coinCollider = GetComponent<Collider2D>();
        _isConfigured = true;
        ConfigureCollider();
        ConfigureSorting();
    }

    void Start()
    {
        if (!_isConfigured)
        {
            _restY = transform.position.y;
            _baseScale = transform.localScale;
            _renderer = GetComponent<SpriteRenderer>();
            _coinCollider = GetComponent<Collider2D>();
            _cameraX = Camera.main != null ? Camera.main.transform.position.x : 0f;
            ConfigureCollider();
            ConfigureSorting();
        }

        if (_renderer != null)
        {
            _baseColor = _renderer.color;
        }
    }

    void Update()
    {
        if (_isCollected)
        {
            return;
        }

        var position = transform.position;
        position.x -= _speed * 50f * Time.deltaTime;
        position.y = _restY + Mathf.Sin(Time.time * BobFrequency + _bobPhase) * BobAmplitude;
        transform.position = position;
        if (position.x < _cameraX - 40f)
        {
            Destroy(gameObject);
        }
    }

    public void Collect(PlayerController player)
    {
        if (_isCollected || player == null)
        {
            return;
        }

        _isCollected = true;
        if (_coinCollider != null)
        {
            _coinCollider.enabled = false;
        }

        player.CollectCoin();
        StartCoroutine(PlayCollectAnimation());
    }

    private IEnumerator PlayCollectAnimation()
    {
        var elapsed = 0f;
        while (elapsed < CollectAnimationDuration)
        {
            elapsed += Time.deltaTime;
            var progress = Mathf.Clamp01(elapsed / CollectAnimationDuration);
            var pulse = Mathf.Sin(progress * Mathf.PI);
            transform.localScale = _baseScale * (1f + pulse * 0.8f) * (1f - progress);
            if (_renderer != null)
            {
                var color = Color.Lerp(_baseColor, Color.white, pulse * 0.85f);
                color.a = 1f - progress;
                _renderer.color = color;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private void ConfigureCollider()
    {
        if (_coinCollider != null)
        {
            _coinCollider.isTrigger = true;
        }

        var boxCollider = _coinCollider as BoxCollider2D;
        if (boxCollider != null)
        {
            boxCollider.size = new Vector2(0.35f, 0.35f);
        }
    }

    private void ConfigureSorting()
    {
        if (_renderer != null)
        {
            _renderer.sortingLayerID = SortingLayer.NameToID("Platform");
            _renderer.sortingOrder = 5;
        }
    }
}