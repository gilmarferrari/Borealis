using UnityEngine;

public class PlatformController : MonoBehaviour
{
    private static Sprite _whiteSprite;
    private bool _initialized;
    private Camera _camera;
    private BoxCollider2D _platformCollider;
    private BoxCollider2D _landingSensor;
    private Transform _visualRoot;
    private Vector3 _visualRestScale;
    private float _landingPulse;
    private float _width = 12f;
    private float _height = 0.55f;
    private float _difficulty;

    public float Speed;

    public void Configure(float width, float height, float speed, float difficulty)
    {
        _width = Mathf.Max(4f, width);
        _height = Mathf.Max(0.3f, height);
        Speed = Mathf.Max(0.01f, speed);
        _difficulty = Mathf.Clamp01(difficulty);
        if (_initialized)
        {
            ApplyConfiguration();
        }
    }

    void Start()
    {
        _camera = Camera.main;
        _platformCollider = GetComponent<BoxCollider2D>();
        if (_platformCollider == null)
        {
            _platformCollider = gameObject.AddComponent<BoxCollider2D>();
        }

        if (Speed <= 0f)
        {
            Speed = 0.1f;
        }

        CreateVisuals();
        _landingSensor = gameObject.AddComponent<BoxCollider2D>();
        _landingSensor.isTrigger = true;
        _initialized = true;
        ApplyConfiguration();
    }

    void FixedUpdate()
    {
        transform.position += Vector3.left * (Speed * 50f * Time.fixedDeltaTime);
        _landingPulse = Mathf.Max(0f, _landingPulse - Time.fixedDeltaTime);
        if (_visualRoot != null)
        {
            var pulse = _landingPulse > 0f ? Mathf.Sin((1f - _landingPulse / 0.18f) * Mathf.PI) : 0f;
            var targetScale = new Vector3(_visualRestScale.x * (1f + pulse * 0.045f), _visualRestScale.y * (1f - pulse * 0.14f), _visualRestScale.z);
            _visualRoot.localScale = Vector3.Lerp(_visualRoot.localScale, targetScale, Time.fixedDeltaTime * 24f);
        }

        var cameraX = _camera != null ? _camera.transform.position.x : 0f;
        if (transform.position.x < cameraX - 40f)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        var playerBody = other.attachedRigidbody;
        var playerController = other.GetComponentInParent<PlayerController>();
        if (playerBody == null || playerController == null || playerBody.velocity.y > 0.05f)
        {
            return;
        }

        var feetGap = other.bounds.min.y - _platformCollider.bounds.max.y;
        if (feetGap < -0.1f || feetGap > 0.18f)
        {
            return;
        }

        _landingPulse = 0.18f;
        playerController.PlayLandingFeedback();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            Destroy(gameObject);
        }

    }

    private void ApplyConfiguration()
    {
        transform.localScale = Vector3.one;
        _platformCollider.size = new Vector2(_width, _height);
        _platformCollider.offset = Vector2.zero;
        _platformCollider.isTrigger = false;
        _landingSensor.size = new Vector2(_width, 0.01f);
        _landingSensor.offset = new Vector2(0f, _height * 0.5f + 0.005f);
        UpdateVisuals();
    }

    private void CreateVisuals()
    {
        var sourceRenderer = GetComponent<SpriteRenderer>();
        var sortingLayer = sourceRenderer != null ? sourceRenderer.sortingLayerID : SortingLayer.NameToID("Platform");
        var sortingOrder = sourceRenderer != null ? sourceRenderer.sortingOrder : 0;
        if (sourceRenderer != null)
        {
            sourceRenderer.enabled = false;
        }

        var visualObject = new GameObject("Platform Visuals");
        visualObject.transform.SetParent(transform, false);
        _visualRoot = visualObject.transform;
        _visualRestScale = _visualRoot.localScale;

        var baseRenderer = CreateRectangle("Platform Body", visualObject.transform, sortingLayer, sortingOrder);
        var topRenderer = CreateRectangle("Platform Top", visualObject.transform, sortingLayer, sortingOrder + 1);
        UpdateVisuals(baseRenderer, topRenderer);
    }

    private SpriteRenderer CreateRectangle(string objectName, Transform parent, int sortingLayer, int sortingOrder)
    {
        var rectangle = new GameObject(objectName);
        rectangle.transform.SetParent(parent, false);
        var renderer = rectangle.AddComponent<SpriteRenderer>();
        renderer.sprite = GetWhiteSprite();
        renderer.sortingLayerID = sortingLayer;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private void UpdateVisuals()
    {
        var baseRenderer = _visualRoot.Find("Platform Body").GetComponent<SpriteRenderer>();
        var topRenderer = _visualRoot.Find("Platform Top").GetComponent<SpriteRenderer>();
        UpdateVisuals(baseRenderer, topRenderer);
    }

    private void UpdateVisuals(SpriteRenderer baseRenderer, SpriteRenderer topRenderer)
    {
        var topHeight = Mathf.Min(0.14f, _height * 0.28f);
        var bodyColor = new Color32(34, 29, 55, 255);
        var surfaceColor = new Color32(255, 183, 72, 255);
        switch (GameSettings.Scenery)
        {
            case Sceneries.Forest:
                bodyColor = new Color32(12, 42, 45, 255);
                surfaceColor = new Color32(88, 228, 156, 255);
                break;
            case Sceneries.City:
                bodyColor = new Color32(34, 20, 63, 255);
                surfaceColor = new Color32(243, 83, 220, 255);
                break;
        }

        baseRenderer.transform.localPosition = Vector3.zero;
        baseRenderer.transform.localScale = new Vector3(_width, _height, 1f);
        baseRenderer.color = bodyColor;

        topRenderer.transform.localPosition = new Vector3(0f, _height * 0.5f - topHeight * 0.5f, -0.01f);
        topRenderer.transform.localScale = new Vector3(_width, topHeight, 1f);
        topRenderer.color = Color.Lerp(surfaceColor, Color.Lerp(surfaceColor, new Color32(255, 108, 77, 255), 0.42f), _difficulty);
    }

    private static Sprite GetWhiteSprite()
    {
        if (_whiteSprite == null)
        {
            _whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        return _whiteSprite;
    }
}
