using UnityEngine;
using UnityEngine.UI;

namespace CoinCatcher3D
{
    /// <summary>
    /// 遊戲導演 (Director) 腳本：
    /// 1. 更新 UI（所持金錢數 Money、倒數時間 Timer、即時接幣提示）
    /// 2. 接收角色 (PlayerController) 接住硬幣的通知並更新分數
    /// 3. 倒數時間結束後停止遊戲並顯示結算畫面
    /// </summary>
    public class GameDirector : MonoBehaviour
    {
        [Header("Game Settings")]
        [Tooltip("遊戲倒數總時間 (秒)，預設 60 秒")]
        [SerializeField] private float gameDuration = 60f;

        [Header("Scene References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private CoinFactory coinFactory;

        [Header("Ambient Background Clouds")]
        [SerializeField] private Transform[] driftingClouds;

        [Header("UI References")]
        [SerializeField] private Text moneyText;
        [SerializeField] private Text timerText;
        [SerializeField] private Text catchPopupText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private Text finalMoneyText;
        [SerializeField] private Text statsDetailText;
        [SerializeField] private Button restartButton;

        private int currentMoney = 0;
        private int goldCount = 0;
        private int silverCount = 0;
        private int copperCount = 0;
        private float remainingTime = 60f;
        private bool isGameRunning = false;
        private float popupTimer = 0f;

        private void Awake()
        {
            if (player == null)
            {
#if UNITY_6000_0_OR_NEWER
                player = FindFirstObjectByType<PlayerController>();
#else
                player = FindObjectOfType<PlayerController>();
#endif
            }

            if (coinFactory == null)
            {
#if UNITY_6000_0_OR_NEWER
                coinFactory = FindFirstObjectByType<CoinFactory>();
#else
                coinFactory = FindObjectOfType<CoinFactory>();
#endif
            }
        }

        private void OnEnable()
        {
            if (player != null)
            {
                player.OnCoinCollected += HandlePlayerCoinCollected;
            }

            if (restartButton != null)
            {
                restartButton.onClick.AddListener(RestartGame);
            }
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.OnCoinCollected -= HandlePlayerCoinCollected;
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(RestartGame);
            }
        }

        private void Start()
        {
            StartGame();
        }

        private void Update()
        {
            AnimateClouds();
            UpdateCatchPopupFade();

            if (!isGameRunning) return;

            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f)
            {
                remainingTime = 0f;
                UpdateTimerUI();
                StopGame();
                return;
            }

            UpdateTimerUI();
        }

        private void AnimateClouds()
        {
            if (driftingClouds == null) return;
            for (int i = 0; i < driftingClouds.Length; i++)
            {
                Transform cloud = driftingClouds[i];
                if (cloud == null) continue;
                float speed = 0.35f + (i % 3) * 0.16f;
                Vector3 p = cloud.position;
                p.x += speed * Time.deltaTime;
                if (p.x > 26f) p.x = -26f;
                cloud.position = p;
            }
        }

        private void UpdateCatchPopupFade()
        {
            if (catchPopupText == null) return;
            if (popupTimer > 0f)
            {
                popupTimer -= Time.deltaTime;
                Color c = catchPopupText.color;
                c.a = Mathf.Clamp01(popupTimer / 0.55f);
                catchPopupText.color = c;
            }
            else if (catchPopupText.gameObject.activeSelf)
            {
                catchPopupText.gameObject.SetActive(false);
            }
        }

        public void StartGame()
        {
            currentMoney = 0;
            goldCount = 0;
            silverCount = 0;
            copperCount = 0;
            remainingTime = gameDuration;
            isGameRunning = true;

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (catchPopupText != null)
            {
                catchPopupText.gameObject.SetActive(false);
            }

            if (player != null)
            {
                player.ResetPosition();
                player.SetCanMove(true);
            }

            if (coinFactory != null)
            {
                coinFactory.ClearAllSpawnedCoins();
                coinFactory.StartSpawning();
            }

            UpdateMoneyUI();
            UpdateTimerUI();
        }

        public void RestartGame()
        {
            StartGame();
        }

        /// <summary>
        /// 接收角色接住硬幣的通知並更新分數與 UI。
        /// </summary>
        private void HandlePlayerCoinCollected(int coinValue, string coinName, Color accentColor)
        {
            if (!isGameRunning) return;

            currentMoney += coinValue;
            if (coinValue >= 1000) goldCount++;
            else if (coinValue >= 100) silverCount++;
            else copperCount++;

            UpdateMoneyUI();

            if (catchPopupText != null)
            {
                catchPopupText.gameObject.SetActive(true);
                catchPopupText.text = $"{coinName} +${coinValue:N0}";
                catchPopupText.color = accentColor;
                popupTimer = 0.85f;
            }
        }

        /// <summary>
        /// 時間結束後停止遊戲（停止產生器、鎖定角色、顯示結算 UI）。
        /// </summary>
        private void StopGame()
        {
            isGameRunning = false;

            if (coinFactory != null)
            {
                coinFactory.StopSpawning();
                coinFactory.ClearAllSpawnedCoins();
            }

            if (player != null)
            {
                player.SetCanMove(false);
            }

            if (finalMoneyText != null)
            {
                finalMoneyText.text = $"最終所持金錢：${currentMoney:N0}";
            }

            if (statsDetailText != null)
            {
                statsDetailText.text = $"金幣 {goldCount} 枚  ·  銀幣 {silverCount} 枚  ·  銅幣 {copperCount} 枚";
            }

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
            }

            Debug.Log($"[GameDirector] 時間結束！遊戲停止，最終金額：${currentMoney:N0}");
        }

        private void UpdateMoneyUI()
        {
            if (moneyText != null)
            {
                moneyText.text = $"Money: ${currentMoney:N0}";
            }
        }

        private void UpdateTimerUI()
        {
            if (timerText != null)
            {
                timerText.text = $"Timer: {remainingTime:0.0}s";
                timerText.color = remainingTime <= 10f
                    ? new Color(1f, 0.35f, 0.32f)
                    : Color.white;
            }
        }
    }
}
