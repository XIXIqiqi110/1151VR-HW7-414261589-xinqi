using UnityEngine;

namespace CoinCatcher3D
{
    /// <summary>
    /// 掉落物產生器 (Factory)：每隔一定時間在隨機水平位置生成金幣、銀幣或銅幣 Prefab。
    /// 支援在 Inspector 即時調整 Interval / Speed / Rate 參數。
    /// </summary>
    public class CoinFactory : MonoBehaviour
    {
        [Header("Coin Prefabs")]
        [Tooltip("金幣 Prefab (1000元)")]
        public GameObject goldCoinPrefab;

        [Tooltip("銀幣 Prefab (100元)")]
        public GameObject silverCoinPrefab;

        [Tooltip("銅幣 Prefab (10元)")]
        public GameObject copperCoinPrefab;

        [Header("Factory Parameters (Interval / Speed / Rate)")]
        [Tooltip("產生間隔時間 (秒) — Interval")]
        [Range(0.15f, 3.0f)]
        public float spawnInterval = 0.7f;

        [Tooltip("基礎掉落速度 — Speed")]
        [Range(2.0f, 15.0f)]
        public float fallSpeed = 5.8f;

        [Tooltip("金幣出現機率權重 (1000元) — Gold Rate")]
        [Range(0f, 100f)]
        public float goldRate = 15f;

        [Tooltip("銀幣出現機率權重 (100元) — Silver Rate")]
        [Range(0f, 100f)]
        public float silverRate = 35f;

        [Tooltip("銅幣出現機率權重 (10元) — Copper Rate")]
        [Range(0f, 100f)]
        public float copperRate = 50f;

        [Header("Spawn Position Range (由左至右隨機掉落)")]
        [SerializeField] private float spawnMinX = -6.8f;
        [SerializeField] private float spawnMaxX = 6.8f;
        [SerializeField] private float spawnY = 9.6f;
        [SerializeField] private float spawnZ = 0f;

        [Tooltip("若場景直接啟動，自動開始掉落硬幣")]
        [SerializeField] private bool autoStartOnPlay = true;

        private float timer = 0f;
        private bool isSpawning = false;

        private void Start()
        {
            if (autoStartOnPlay && !isSpawning)
            {
                StartSpawning();
            }
        }

        private void Update()
        {
            if (!isSpawning) return;

            timer += Time.deltaTime;
            if (timer >= Mathf.Max(0.12f, spawnInterval))
            {
                timer = 0f;
                SpawnRandomCoin();
            }
        }

        public void StartSpawning()
        {
            isSpawning = true;
            timer = 0f;
            // 遊戲一開始立刻掉落第一枚硬幣，無需等待
            SpawnRandomCoin();
        }

        public void StopSpawning()
        {
            isSpawning = false;
        }

        /// <summary>
        /// 清除場上所有尚未落地或未接住的硬幣。
        /// </summary>
        public void ClearAllSpawnedCoins()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private void SpawnRandomCoin()
        {
            GameObject selectedPrefab = PickCoinPrefabByRate(out float speedMultiplier);
            if (selectedPrefab == null)
            {
                Debug.LogWarning("[CoinFactory] 尚未綁定硬幣 Prefab，請執行選單 Tools -> Coin Catcher -> 建立完整場景與 Prefab");
                return;
            }

            // 畫面由左至右隨機位置生成
            float randomX = Random.Range(spawnMinX, spawnMaxX);
            Vector3 spawnPos = new Vector3(randomX, spawnY, spawnZ);

            GameObject coinObj = Instantiate(selectedPrefab, spawnPos, Quaternion.identity, transform);
            CoinItem item = coinObj.GetComponent<CoinItem>();
            if (item != null)
            {
                item.Initialize(fallSpeed * speedMultiplier);
            }
        }

        private GameObject PickCoinPrefabByRate(out float speedMultiplier)
        {
            float totalRate = Mathf.Max(0.01f, goldRate + silverRate + copperRate);
            float roll = Random.Range(0f, totalRate);

            if (roll < goldRate && goldCoinPrefab != null)
            {
                speedMultiplier = 1.15f; // 金幣稍快增加挑戰性
                return goldCoinPrefab;
            }

            if (roll < goldRate + silverRate && silverCoinPrefab != null)
            {
                speedMultiplier = 1.0f;
                return silverCoinPrefab;
            }

            speedMultiplier = 0.9f;
            return copperCoinPrefab != null ? copperCoinPrefab : (silverCoinPrefab ?? goldCoinPrefab);
        }
    }
}
