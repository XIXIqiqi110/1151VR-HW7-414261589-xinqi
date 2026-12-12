using System;
using UnityEngine;

namespace CoinCatcher3D
{
    /// <summary>
    /// 掉落物腳本：從上方往下掉落、掉出畫面自動 Destroy、被角色接住觸發事件。
    /// 可用於金幣 (1000元)、銀幣 (100元)、銅幣 (10元) Prefab。
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CoinItem : MonoBehaviour
    {
        [Header("Coin Properties")]
        [Tooltip("硬幣顯示名稱（金幣 / 銀幣 / 銅幣）")]
        [SerializeField] private string coinName = "金幣";

        [Tooltip("硬幣價值：金幣=1000、銀幣=100、銅幣=10")]
        [SerializeField] private int coinValue = 1000;

        [Tooltip("接住時的火花與加分提示顏色")]
        [SerializeField] private Color sparkColor = new Color(1f, 0.82f, 0.25f);

        [Header("Falling Settings")]
        [Tooltip("掉落速度 (可由 CoinFactory 動態覆寫)")]
        [SerializeField] private float fallSpeed = 5.8f;

        [Tooltip("3D 硬幣自轉速度 (度/秒)")]
        [SerializeField] private float rotateSpeed = 160f;

        [Tooltip("掉出此 Y 座標以下時自動 Destroy")]
        [SerializeField] private float destroyY = -1.8f;

        /// <summary>
        /// 當硬幣被角色接住時觸發的事件
        /// </summary>
        public event Action<CoinItem> OnCaught;

        public string CoinName => coinName;
        public int CoinValue => coinValue;
        public Color SparkColor => sparkColor;

        private bool isCaught = false;
        private float wobbleOffset;

        private void Awake()
        {
            wobbleOffset = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        }

        /// <summary>
        /// 提供給 CoinFactory 在生成後設定掉落速度與參數。
        /// </summary>
        public void Initialize(float speed)
        {
            fallSpeed = Mathf.Max(0.5f, speed);
        }

        private void Update()
        {
            // 1. 從上方往下掉落 (世界座標垂直向下)
            transform.Translate(Vector3.down * fallSpeed * Time.deltaTime, Space.World);

            // 3D 硬幣自轉 + 輕微搖擺，讓金屬反光更生動
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
            float wobble = Mathf.Sin(Time.time * 4f + wobbleOffset) * 10f;
            Vector3 e = transform.localEulerAngles;
            transform.localEulerAngles = new Vector3(e.x, e.y, wobble);

            // 2. 掉出畫面下方自動 Destroy
            if (transform.position.y < destroyY)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (isCaught) return;

            // 3. 檢查是否被 3D 角色接住
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null || other.CompareTag("Player"))
            {
                isCaught = true;

                // 觸發被角色接住事件
                OnCaught?.Invoke(this);

                if (player != null)
                {
                    player.CatchCoin(this);
                }

                // 接住後銷毀此掉落物
                Destroy(gameObject);
            }
        }
    }
}
