using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace CoinCatcher3D
{
    /// <summary>
    /// 3D 角色控制腳本：負責左右移動、雙腳走路動畫、接幣籃彈跳特效，並通知導演 (GameDirector) 更新分數。
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [Tooltip("角色左右移動速度")]
        [SerializeField] private float moveSpeed = 10.5f;

        [Tooltip("角色可移動的左右邊界 (-X ~ +X)")]
        [SerializeField] private float moveLimitX = 7.0f;

        [Tooltip("移動時的微傾斜角度")]
        [SerializeField] private float maxTiltAngle = 11f;

        [Header("Character Animation Parts")]
        [SerializeField] private Transform bodyRoot;
        [SerializeField] private Transform leftLegPivot;
        [SerializeField] private Transform rightLegPivot;
        [SerializeField] private Transform basketVisual;
        [SerializeField] private ParticleSystem catchSparkParticles;

        /// <summary>
        /// 當角色接住硬幣時觸發事件，由 GameDirector 訂閱並更新分數 UI。
        /// 參數：(獲得金額, 硬幣名稱, 硬幣顏色)
        /// </summary>
        public event Action<int, string, Color> OnCoinCollected;

        private bool canMove = true;
        private float walkCycle = 0f;
        private float currentVelocityX = 0f;
        private float catchBounceTimer = 0f;
        private Vector3 basketDefaultLocalPos = new Vector3(0f, 2.52f, 0.05f);
        private Vector3 bodyDefaultLocalPos = Vector3.zero;

        private void Start()
        {
            if (basketVisual != null)
            {
                basketDefaultLocalPos = basketVisual.localPosition;
            }
            if (bodyRoot != null)
            {
                bodyDefaultLocalPos = bodyRoot.localPosition;
            }
        }

        private void Update()
        {
            if (canMove)
            {
                HandleMovement();
            }
            else
            {
                currentVelocityX = Mathf.Lerp(currentVelocityX, 0f, Time.deltaTime * 10f);
                UpdateLocomotionAnimation(0f);
            }

            UpdateCatchBounce();
        }

        private void HandleMovement()
        {
            // 支援 A/D 與 左/右 方向鍵（同時相容舊版 Input Manager 與 Unity 6 新版 Input System）
            float inputX = 0f;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            if (Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.aKey.isPressed) inputX -= 1f;
                if (Keyboard.current.rightArrowKey.isPressed || Keyboard.current.dKey.isPressed) inputX += 1f;
            }
#else
            inputX = Input.GetAxisRaw("Horizontal");
#endif

            float targetVelX = inputX * moveSpeed;
            currentVelocityX = Mathf.Lerp(currentVelocityX, targetVelX, Time.deltaTime * 14f);

            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + currentVelocityX * Time.deltaTime, -moveLimitX, moveLimitX);
            transform.position = pos;

            UpdateLocomotionAnimation(inputX);
        }

        private void UpdateLocomotionAnimation(float inputX)
        {
            float speedMag = Mathf.Abs(currentVelocityX);

            // 身體微幅傾斜與轉向，讓 3D 主角更有動感
            if (bodyRoot != null)
            {
                float targetTilt = -inputX * maxTiltAngle;
                float targetYaw = inputX * 22f;
                Quaternion targetRot = Quaternion.Euler(0f, targetYaw, targetTilt);
                bodyRoot.localRotation = Quaternion.Lerp(bodyRoot.localRotation, targetRot, Time.deltaTime * 10f);

                float bobY = speedMag > 0.4f ? Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f : 0f;
                bodyRoot.localPosition = Vector3.Lerp(
                    bodyRoot.localPosition,
                    bodyDefaultLocalPos + new Vector3(0f, bobY, 0f),
                    Time.deltaTime * 14f
                );
            }

            // 雙腳自然擺動步伐
            if (leftLegPivot != null && rightLegPivot != null)
            {
                if (speedMag > 0.35f)
                {
                    walkCycle += Time.deltaTime * (7.5f + speedMag * 0.65f);
                    float swingAngle = Mathf.Sin(walkCycle) * Mathf.Clamp(speedMag * 4.5f, 12f, 38f);
                    leftLegPivot.localRotation = Quaternion.Euler(swingAngle, 0f, 0f);
                    rightLegPivot.localRotation = Quaternion.Euler(-swingAngle, 0f, 0f);
                }
                else
                {
                    leftLegPivot.localRotation = Quaternion.Lerp(leftLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                    rightLegPivot.localRotation = Quaternion.Lerp(rightLegPivot.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                }
            }
        }

        private void UpdateCatchBounce()
        {
            if (basketVisual == null) return;

            if (catchBounceTimer > 0f)
            {
                catchBounceTimer = Mathf.Max(0f, catchBounceTimer - Time.deltaTime * 5.5f);
                float offset = Mathf.Sin(catchBounceTimer * Mathf.PI) * 0.16f;
                basketVisual.localPosition = basketDefaultLocalPos + Vector3.down * offset;
                basketVisual.localScale = new Vector3(1f + offset * 0.85f, 1f - offset * 0.5f, 1f + offset * 0.85f);
            }
            else
            {
                basketVisual.localPosition = basketDefaultLocalPos;
                basketVisual.localScale = Vector3.one;
            }
        }

        /// <summary>
        /// 由掉落物 (CoinItem) 在觸發碰撞時呼叫，通知角色成功接住硬幣。
        /// </summary>
        public void CatchCoin(CoinItem coin)
        {
            if (!canMove || coin == null) return;

            catchBounceTimer = 1f;

            // 播放接幣粒子火花特效
            if (catchSparkParticles != null)
            {
                var main = catchSparkParticles.main;
                main.startColor = coin.SparkColor;
                catchSparkParticles.Emit(coin.CoinValue >= 1000 ? 18 : (coin.CoinValue >= 100 ? 12 : 8));
            }

            Debug.Log($"[PlayerController] 接住 {coin.CoinName} (+{coin.CoinValue} 元)");

            // 發送通知事件給 GameDirector 更新 Money 分數與 UI
            OnCoinCollected?.Invoke(coin.CoinValue, coin.CoinName, coin.SparkColor);
        }

        /// <summary>
        /// 由 GameDirector 呼叫，時間結束時鎖定角色移動。
        /// </summary>
        public void SetCanMove(bool enabled)
        {
            canMove = enabled;
        }

        public void ResetPosition()
        {
            transform.position = new Vector3(0f, 0f, 0f);
            currentVelocityX = 0f;
            if (bodyRoot != null)
            {
                bodyRoot.localRotation = Quaternion.identity;
                bodyRoot.localPosition = bodyDefaultLocalPos;
            }
        }
    }
}
