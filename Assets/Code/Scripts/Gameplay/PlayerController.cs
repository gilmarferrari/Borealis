using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    private const float DashCameraCatchUpTime = 0.34f;
    private const float DashCameraMaxCatchUpSpeed = 12f;
    private AudioSource AudioSource;
    private Rigidbody2D _rigidbody;
    private float _nextJumpAllowedTime;
    private float _dashBurstTime;
    private Camera _camera;
    private Vector3 _cameraRestPosition;
    private float _cameraImpact;
    private float _cameraOffsetX;
    private float _cameraVelocityX;
    private bool _cameraFollowingDash;
    private Transform _bodyTransform;
    private Transform _leftArmTransform;
    private Transform _rightArmTransform;
    private Transform _leftLegTransform;
    private Transform _rightLegTransform;
    private Vector3 _bodyRestScale;
    private bool _wasGrounded;
    private float _landingSquash;
    private readonly HashSet<GameObject> _groundPlatforms = new HashSet<GameObject>();
    private static Sprite _pixelSprite;
    public Player Player { get; private set; } = new Player();
    public bool IsGrounded { get; private set; }
    public Animator Animator;
    public AudioClip JumpSound;
    public AudioClip GroundHitSound;
    public TextMeshProUGUI ScoreLabel;
    public Image DashCover;
    public Image GravityPotionEffectImage;
    public GameObject GameOverPanel;
    public TextMeshProUGUI GameOverScoreLabel;
    public TextMeshProUGUI GameOverRecordScoreLabel;
    public float JumpCooldownAfterLanding = 0.2f;

    void Awake()
    {
        AudioSource = GetComponent<AudioSource>();
        _rigidbody = GetComponent<Rigidbody2D>();
        _bodyTransform = transform.Find("Body");
        _leftArmTransform = transform.Find("Left_Arm");
        _rightArmTransform = transform.Find("Right_Arm");
        _leftLegTransform = transform.Find("Left_Leg");
        _rightLegTransform = transform.Find("Right_Leg");
        if (_bodyTransform != null)
        {
            _bodyRestScale = _bodyTransform.localScale;
        }
        _camera = Camera.main;
        if (_camera != null)
        {
            _cameraRestPosition = _camera.transform.position;
            _cameraOffsetX = _camera.transform.position.x - transform.position.x;
        }
        if (_pixelSprite == null)
        {
            _pixelSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }
        GameOverPanel.SetActive(false);
        Cursor.visible = false;
        ArcadePresentationController.BuildInGame(this);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Jump();
        }
        if (Input.GetKeyDown(KeyCode.D))
        {
            Dash();
        }

        ScoreLabel.text = $"SCORE {Player.Score:D4}";

        if (Player.CurrentGravityChangeCooldown > 0f)
        {
            Player.CurrentGravityChangeCooldown -= Time.unscaledDeltaTime;
            GravityPotionEffectImage.fillAmount = (Player.CurrentGravityChangeCooldown / Player.GravityChangeCooldownDuration);
        }
        else
        {
            Player.CurrentGravityChangeCooldown = 0f;
            GravityPotionEffectImage.fillAmount = 0;
            EndGravityPotion();
        }

        if (Player.CurrentDashingCooldown > 0f)
        {
            Player.CurrentDashingCooldown -= Time.unscaledDeltaTime;
            DashCover.fillAmount = 1f - (Player.CurrentDashingCooldown / Player.DashingCooldownDuration);
        }
        else
        {
            Player.CurrentDashingCooldown = 0f;
            DashCover.fillAmount = 1f;
        }
    }

    void FixedUpdate()
    {
        if (_dashBurstTime > 0f)
        {
            _dashBurstTime -= Time.fixedDeltaTime;
            if (_dashBurstTime <= 0f)
            {
                _rigidbody.velocity = new Vector2(0f, _rigidbody.velocity.y);
                EndDash();
            }
        }
    }

    void LateUpdate()
    {
        UpdateCharacterMotion();
        if (_camera == null)
        {
            return;
        }
        _cameraImpact = Mathf.MoveTowards(_cameraImpact, 0f, Time.deltaTime * 1.8f);
        var offset = _cameraImpact > 0f ? Random.insideUnitCircle * _cameraImpact : Vector2.zero;
        var cameraX = _cameraRestPosition.x;
        if (_cameraFollowingDash)
        {
            var targetX = transform.position.x + _cameraOffsetX;
            cameraX = Mathf.SmoothDamp(_camera.transform.position.x, targetX, ref _cameraVelocityX, DashCameraCatchUpTime, DashCameraMaxCatchUpSpeed, Time.deltaTime);
            if (_dashBurstTime <= 0f && Mathf.Abs(targetX - cameraX) < 0.02f)
            {
                cameraX = targetX;
                _cameraFollowingDash = false;
                _cameraVelocityX = 0f;
                _cameraRestPosition.x = targetX;
            }
        }
        _camera.transform.position = new Vector3(cameraX + offset.x, _cameraRestPosition.y + offset.y, _cameraRestPosition.z);
    }

    private void UpdateCharacterMotion()
    {
        var isJumping = Player.IsJumping && !Player.IsDashing;
        var walkCycle = Animator != null ? Animator.GetCurrentAnimatorStateInfo(0).normalizedTime : Time.time * 3f;
        var gaitPhase = walkCycle * Mathf.PI * 2f;
        var gaitSwing = Mathf.Cos(gaitPhase);

        if (_leftArmTransform != null && _rightArmTransform != null)
        {
            var leftArmAngle = -8f + gaitSwing * 25f;
            var rightArmAngle = 8f - gaitSwing * 25f;
            if (isJumping)
            {
                var verticalSpeed = Mathf.Clamp(_rigidbody.velocity.y / Mathf.Max(1f, Player.JumpForce), -1f, 1f);
                leftArmAngle = -140f + verticalSpeed * 10f;
                rightArmAngle = 140f - verticalSpeed * 10f;
            }
            else if (Player.IsDashing)
            {
                var dashSwing = Mathf.Sin(Time.time * 16f) * 24f;
                leftArmAngle = -8f + dashSwing;
                rightArmAngle = 8f - dashSwing;
            }

            var armBlend = 1f - Mathf.Exp(-14f * Time.deltaTime);
            var leftArmRotation = Quaternion.Euler(0f, 0f, leftArmAngle);
            var rightArmRotation = Quaternion.Euler(0f, 0f, rightArmAngle);
            _leftArmTransform.localRotation = Quaternion.Slerp(_leftArmTransform.localRotation, leftArmRotation, armBlend);
            _rightArmTransform.localRotation = Quaternion.Slerp(_rightArmTransform.localRotation, rightArmRotation, armBlend);
        }

        if (_leftLegTransform != null && _rightLegTransform != null)
        {
            var leftLegAngle = gaitSwing * 18f;
            var rightLegAngle = -gaitSwing * 18f;
            if (isJumping)
            {
                leftLegAngle = 22f;
                rightLegAngle = -22f;
            }
            else if (Player.IsDashing)
            {
                leftLegAngle = 0f;
                rightLegAngle = 0f;
            }

            var legBlend = 1f - Mathf.Exp(-18f * Time.deltaTime);
            _leftLegTransform.localRotation = Quaternion.Slerp(_leftLegTransform.localRotation, Quaternion.Euler(0f, 0f, leftLegAngle), legBlend);
            _rightLegTransform.localRotation = Quaternion.Slerp(_rightLegTransform.localRotation, Quaternion.Euler(0f, 0f, rightLegAngle), legBlend);
        }

        if (_bodyTransform != null)
        {
            var bodyScale = _bodyRestScale;
            if (isJumping)
            {
                var verticalSpeed = Mathf.Clamp(_rigidbody.velocity.y / Mathf.Max(1f, Player.JumpForce), -1f, 1f);
                var stretch = Mathf.Clamp01(verticalSpeed) * 0.1f;
                var fallCompress = Mathf.Clamp01(-verticalSpeed) * 0.025f;
                bodyScale.x *= 1f - stretch * 0.45f + fallCompress;
                bodyScale.y *= 1f + stretch - fallCompress;
            }
            else
            {
                if (IsGrounded && !_wasGrounded)
                {
                    _landingSquash = 1f;
                }
                _landingSquash = Mathf.MoveTowards(_landingSquash, 0f, Time.deltaTime * 8f);
                var bounce = Mathf.Cos(gaitPhase) * 0.012f;
                bodyScale.x *= 1f + bounce + _landingSquash * 0.08f;
                bodyScale.y *= 1f - bounce - _landingSquash * 0.08f;
            }

            _bodyTransform.localScale = bodyScale;
        }

        _wasGrounded = IsGrounded;
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        switch (collision.gameObject.tag)
        {
            case "DeathZone":
                Die();
                break;
            case "GravityPotion":
                TakeGravityPotion();
                Destroy(collision.gameObject);
                break;
            case "Coin":
                var coin = collision.GetComponent<CoinController>();
                if (coin != null)
                {
                    coin.Collect(this);
                }
                break;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        switch (collision.gameObject.tag)
        {
            case "Platform":
                UpdatePlatformSupport(collision);
                EndDash();
                break;
            case "Enemy":
                Die();
                break;
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            UpdatePlatformSupport(collision);
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Platform"))
        {
            _groundPlatforms.Remove(collision.gameObject);
            SetAirborneIfUnsupported();
        }
    }

    private void Jump()
    {
        if (!IsGrounded || Time.time < _nextJumpAllowedTime || Player.IsDead)
        {
            return;
        }

        IsGrounded = false;
        _groundPlatforms.Clear();
        _rigidbody.velocity = new Vector2(_rigidbody.velocity.x, Player.JumpForce);
        Player.IsJumping = true;
        Animator.SetBool("IsJumping", true);
        AudioSource.clip = JumpSound;
        AudioSource.Play();
    }

    public void JumpFromTouch()
    {
        Jump();
    }

    private void EndJump()
    {
        if (!IsGrounded)
        {
            var justLanded = Player.IsJumping;
            IsGrounded = true;
            Player.IsJumping = false;
            Animator.SetBool("IsJumping", false);
            if (justLanded)
            {
                _nextJumpAllowedTime = Time.time + Mathf.Max(0f, JumpCooldownAfterLanding);
                AudioSource.clip = GroundHitSound;
                AudioSource.Play();
            }
        }
    }

    private void UpdatePlatformSupport(Collision2D collision)
    {
        if (IsStandingOnPlatform(collision))
        {
            _groundPlatforms.Add(collision.gameObject);
            EndJump();
            return;
        }

        _groundPlatforms.Remove(collision.gameObject);
        SetAirborneIfUnsupported();
    }

    private bool IsStandingOnPlatform(Collision2D collision)
    {
        var playerCollider = GetComponent<Collider2D>();
        var platformCollider = collision.gameObject.GetComponent<Collider2D>();
        if (playerCollider == null || platformCollider == null || _rigidbody.velocity.y > 0.05f)
        {
            return false;
        }

        var feetGap = playerCollider.bounds.min.y - platformCollider.bounds.max.y;
        return feetGap >= -0.12f && feetGap <= 0.18f;
    }

    private void SetAirborneIfUnsupported()
    {
        if (_groundPlatforms.Count == 0 && IsGrounded)
        {
            IsGrounded = false;
            Player.IsJumping = true;
            Animator.SetBool("IsJumping", true);
        }
    }

    public void PlayLandingFeedback()
    {
        _cameraImpact = 0.09f;
        SpawnLandingDust();
    }

    public void CollectCoin()
    {
        if (Player.IsDead)
        {
            return;
        }

        Player.AddScore(1);
        _cameraImpact = 0.045f;
    }

    private void SpawnLandingDust()
    {
        var bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        var bounds = GetComponent<Collider2D>().bounds;
        for (var i = 0; i < 7; i++)
        {
            var pixel = new GameObject("Landing dust pixel");
            var renderer = pixel.AddComponent<SpriteRenderer>();
            renderer.sprite = _pixelSprite;
            renderer.color = new Color(0.78f, 0.92f, 1f, 1f);
            renderer.sortingLayerID = bodyRenderer != null ? bodyRenderer.sortingLayerID : 0;
            renderer.sortingOrder = bodyRenderer != null ? bodyRenderer.sortingOrder + 1 : 1;
            pixel.transform.position = new Vector3(bounds.center.x + Random.Range(-bounds.extents.x * 0.7f, bounds.extents.x * 0.7f), bounds.min.y, transform.position.z);
            pixel.transform.localScale = Vector3.one * Random.Range(0.035f, 0.065f);
            StartCoroutine(AnimateDustPixel(pixel, new Vector2(Random.Range(-2.8f, 2.8f), Random.Range(1.2f, 3.2f))));
        }
    }

    private IEnumerator AnimateDustPixel(GameObject pixel, Vector2 velocity)
    {
        var renderer = pixel.GetComponent<SpriteRenderer>();
        var elapsed = 0f;
        const float duration = 0.28f;
        while (elapsed < duration)
        {
            var delta = Time.deltaTime;
            elapsed += delta;
            pixel.transform.position += new Vector3(velocity.x, velocity.y, 0f) * delta;
            velocity.y -= 12f * delta;
            var color = renderer.color;
            color.a = 1f - elapsed / duration;
            renderer.color = color;
            yield return null;
        }
        Destroy(pixel);
    }

    private void Dash()
    {
        if (Player.IsJumping && !Player.IsDashing && Player.CurrentDashingCooldown <= 0f && !Player.IsDead)
        {
            Player.Dash();
            Animator.SetBool("IsDashing", true);
            DashCover.fillAmount = 1;
            _dashBurstTime = 0.16f;
            _cameraFollowingDash = true;
            _cameraVelocityX = 0f;
            _rigidbody.velocity = new Vector2(14f, 4f);
        }
    }

    public void DashFromTouch()
    {
        Dash();
    }

    private void EndDash()
    {
        if (Player.IsDashing)
        {
            Player.IsDashing = false;
            Animator.SetBool("IsDashing", false);
        }
    }

    private void TakeGravityPotion()
    {
        Player.ChangeGravity(0.8f);
        GravityPotionEffectImage.fillAmount = 1;
        _rigidbody.gravityScale = Player.CurrentGravity;
    }

    private void EndGravityPotion()
    {
        Player.ChangeGravity(1f);
        _rigidbody.gravityScale = Player.CurrentGravity;
    }

    public void Die()
    {
        Player.Die();
        // Lose the player's collider
        this.gameObject.GetComponent<Collider2D>().isTrigger = true;

        GameSettings.UpdateSceneryHighestScore(Player.Score);
        SaveSys.SaveData();

        GameOverPanel.SetActive(true);
        GameOverScoreLabel.text = $"SCORE // {Player.Score:D4}";
        GameOverRecordScoreLabel.text = $"HI SCORE // {GameSettings.GetCurrentSceneryHighestScore():D4}";
        Cursor.visible = true;
    }
}
