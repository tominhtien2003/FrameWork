using System;
using System.Collections.Generic;
using FrameWork.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork
{
    public class PopupWheelLuckySimple : UIPopup
    {
        [Tooltip("Config chứa danh sách ô, phần thưởng, trọng số, số lượt miễn phí và tùy chọn Ads.")]
        [SerializeField] private LuckyWheelConfig config;
        [Tooltip("Icon Ads trên nút quay. Tự bật khi hết lượt miễn phí và HasAds được bật.")]
        [SerializeField] private Image iconAdsButtonGacha;
        [Tooltip("Chỉ phần hình vòng quay. Pivot phải ở tâm; không chứa kim hoặc nút quay.")]
        [SerializeField] private RectTransform wheelRoot;
        [Tooltip("Mốc kim cố định. Đặt pivot tại đầu kim, không đặt trùng tâm vòng quay.")]
        [SerializeField] private RectTransform pointerRoot;
        [Tooltip("Nút quay. Tự dùng lượt miễn phí trước, sau đó yêu cầu Ads nếu được phép. Khóa trong lúc đang quay. Lượt Ads hiện chỉ ghi log trong Editor rồi quay ngay.")]
        [SerializeField] private Button spinButton;
        [Tooltip("Text trên nút quay, tự hiện lượt miễn phí còn lại hoặc yêu cầu xem Ads. Có thể để trống nếu game tự quản lý chữ trên nút.")]
        [SerializeField] private TMP_Text spinLabel;
        [Tooltip("Prefab ItemWheelLuckyView kế thừa PoolItem, đã gán Image icon và Text. Pivot nằm ở tâm vòng quay, nội dung kéo dài lên trên. Popup lấy các ô từ pool và gán dữ liệu config.")]
        [SerializeField] private ItemWheelLuckyView slotPrefab;
        [Tooltip("Thời gian quay và giảm tốc, tính bằng giây. Dùng thời gian thực nên vẫn quay khi Time.timeScale = 0.")]
        [SerializeField, Min(0.1f)] private float duration = 4f;
        [Tooltip("Số vòng tròn đầy đủ trước khi dừng vào ô thưởng. Tổng góc quay còn cộng thêm phần góc cần căn tới ô đích.")]
        [SerializeField, Min(1)] private int fullTurns = 5;

        private bool dataReady;
        private double totalWeight;
        private string usedKey;
        private string dayKey;
        private bool controlsReady;
        private bool completing;
        private bool busy;
        private int resultIndex = -1;
        private float elapsed;
        private float startAngle;
        private float endAngle;
        private Action<int, IReadOnlyList<TaskReward>> deliver;
        private List<TaskReward> rewards;
        private string resultTitle;
        private ComponentPool<ItemWheelLuckyView> slotPool;
        private RectTransform slotPoolRoot;
        private ItemWheelLuckyView pooledPrefab;

        #region Public API

        public bool IsBusy => busy;
        public LuckyWheelConfig Config => config;
        public int GetCurrentSlotIndex()
        {
            if (!dataReady) return -1;
            Vector3 point = wheelRoot.InverseTransformPoint(pointerRoot.position);
            return config.GetSlotIndex(Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg);
        }
        public int RemainingFreeSpins
        {
            get
            {
                if (!dataReady) return 0;
                RefreshDay();
                return Mathf.Max(0, config.FreeSpins - PlayerPrefs.GetInt(usedKey, 0));
            }
        }
        
        // Sau khi quay xong, sẽ gọi sự kiện này với index ô trúng thưởng và danh sách phần thưởng.
        // Nếu không có phần thưởng thì danh sách rỗng. Nếu có lỗi trong callback thì vẫn hoàn tất quay và log lỗi ra console.
        public event Action<int, IReadOnlyList<TaskReward>> RewardsClaimed;

        public bool CanStartSpin => !busy && isActiveAndEnabled && dataReady && (RemainingFreeSpins > 0 || config.HasAds);
        public bool RequiresAds => dataReady && RemainingFreeSpins == 0 && config.HasAds;
        public int LastResultIndex => resultIndex;
        
        public void RebuildSlots()
        {
            if (busy) return;
            dataReady = ValidateConfiguration();
            slotPool?.ReturnAll();
            if (slotPoolRoot != null && (slotPrefab != pooledPrefab || wheelRoot != slotPoolRoot.parent ||
                config == null || config.SlotCount > slotPool.Capacity))
            {
                slotPoolRoot.gameObject.SetActive(false);
                Destroy(slotPoolRoot.gameObject);
                slotPoolRoot = null;
                slotPool = null;
            }
            if (!dataReady || slotPrefab == null) return;
            if (slotPool == null)
            {
                slotPoolRoot = new GameObject("Wheel Slots", typeof(RectTransform)).GetComponent<RectTransform>();
                slotPoolRoot.SetParent(wheelRoot, false);
                slotPoolRoot.anchorMin = Vector2.zero;
                slotPoolRoot.anchorMax = Vector2.one;
                slotPoolRoot.sizeDelta = Vector2.zero;
                slotPoolRoot.anchoredPosition = Vector2.zero;
                pooledPrefab = slotPrefab;
                slotPool = new ComponentPool<ItemWheelLuckyView>(slotPrefab, slotPoolRoot, config.SlotCount, config.SlotCount);
            }
            for (int i = 0; i < config.SlotCount; i++)
            {
                var slot = config.Slots[i];
                var item = slotPool.Get();
                if (item == null) continue;
                var view = (RectTransform)item.transform;
                view.anchorMin = view.anchorMax = new Vector2(0.5f, 0.5f);
                view.anchoredPosition = Vector2.zero;
                Vector2 range = config.GetAngleRange(i);
                view.localRotation = Quaternion.Euler(0, 0, -(range.x + range.y) * 0.5f);
                item.Bind(slot);
            }
        }

        public void Spin()
        {
            if (!CanStartSpin) return;
            bool free = RemainingFreeSpins > 0;
            busy = true;
            RefreshUI();
            BeginSpin(free);
        }

        public void RefreshUI()
        {
            int free = RemainingFreeSpins;
            if (spinButton != null)
            {
                spinButton.interactable = !busy && dataReady && (free > 0 || config.HasAds);
            }

            if (iconAdsButtonGacha != null)
            {
                iconAdsButtonGacha.gameObject.SetActive(RequiresAds);
            }

            if (spinLabel != null)
            {
                spinLabel.text = busy ? "Spinning..." : free > 0 ? "Gacha" : dataReady && config.HasAds ? "Watch Ads" : "No Spins Left";
            }
        }

        public override void RequestClose()
        {
            if (!busy) base.RequestClose();
        }

        #endregion

        protected override void OnInitialize()
        {
            base.OnInitialize();
            InitializeControls();
            RefreshUI();
        }

        protected override void OnBeforeShow()
        {
            base.OnBeforeShow();
            RefreshUI();
        }

        private void InitializeControls()
        {
            if (controlsReady) return;
            if (spinLabel == null && spinButton != null)
                spinLabel = spinButton.GetComponentInChildren<TMP_Text>(true);
            if (spinButton != null) spinButton.onClick.AddListener(Spin);
            controlsReady = true;
            RebuildSlots();
        }


        private void RefreshDay()
        {
            if (!config.ResetFreeSpinsDaily) return;
            DateTime now = DateTime.Now;
            int today = now.Year * 10000 + now.Month * 100 + now.Day;
            string key = dayKey;
            if (today <= PlayerPrefs.GetInt(key, 0)) return;
            PlayerPrefs.SetInt(key, today);
            PlayerPrefs.SetInt(usedKey, 0);
            PlayerPrefs.Save();
        }

        private bool ValidateConfiguration()
        {
            totalWeight = 0;
            if (config == null || 
                string.IsNullOrWhiteSpace(config.SaveKey) || 
                config.SlotCount == 0 || 
                wheelRoot == null || 
                pointerRoot == null || 
                spinButton == null || 
                pointerRoot.IsChildOf(wheelRoot))
                return InvalidConfiguration();

            Vector3 point = wheelRoot.InverseTransformPoint(pointerRoot.position);
            if (new Vector2(point.x, point.y).sqrMagnitude < 0.001f) return InvalidConfiguration();
            foreach (var slot in config.Slots)
            {
                if (slot == null || slot.Weight < 0 || slot.Rewards == null) return InvalidConfiguration();
                foreach (var reward in slot.Rewards)
                    if (reward == null || string.IsNullOrWhiteSpace(reward.Key) || reward.Amount <= 0)
                        return InvalidConfiguration();
                totalWeight += slot.Weight;
            }
            if (totalWeight <= 0) return InvalidConfiguration();
            usedKey = config.SaveKey + ".used";
            dayKey = config.SaveKey + ".day";
            return true;
        }

        private bool InvalidConfiguration()
        {
            #if UNITY_EDITOR
            Debug.LogError("Wheel Lucky: kiểm tra Config, Slots, trọng số, phần thưởng, WheelRoot, PointerRoot và SpinButton.", this);
            #endif
            return false;
        }

        private void BeginSpin(bool free)
        {
            double pick = UnityEngine.Random.value * totalWeight;
            resultIndex = -1;
            for (int i = 0; i < config.SlotCount; i++)
            {
                if (config.Slots[i].Weight <= 0) continue;
                resultIndex = i;
                pick -= config.Slots[i].Weight;
                if (pick < 0) break;
            }
            var selected = config.Slots[resultIndex];
            rewards = new List<TaskReward>();
            foreach (var reward in selected.Rewards) rewards.Add(reward.Copy());
            deliver = RewardsClaimed;
            resultTitle = selected.Title;
            Vector2 range = config.GetAngleRange(resultIndex);
            float target = (range.x + range.y) * 0.5f;
            Vector3 localPointer = wheelRoot.InverseTransformPoint(pointerRoot.position);
            float current = Mathf.Atan2(localPointer.x, localPointer.y) * Mathf.Rad2Deg;
            startAngle = wheelRoot.localEulerAngles.z;
            endAngle = startAngle - Mathf.Max(1, fullTurns) * 360f - Mathf.Repeat(current - target, 360f);
            elapsed = 0f;
            if (free)
            {
                string key = usedKey;
                PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + 1);
                PlayerPrefs.Save();
            }
        }

        private void Update()
        {
            if (!busy || completing) return;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
            SetWheelAngle(Mathf.LerpUnclamped(startAngle, endAngle, 1f - Mathf.Pow(1f - t, 3f)));
            if (t >= 1f) CompleteSpin();
        }

        private void SetWheelAngle(float angle)
        {
            Vector3 angles = wheelRoot.localEulerAngles;
            angles.z = angle;
            wheelRoot.localEulerAngles = angles;
        }

        private void CompleteSpin()
        {
            if (!busy || completing) return;
            SetWheelAngle(endAngle);
            var callback = deliver;
            var granted = rewards;
            int index = resultIndex;
            deliver = null;
            rewards = null;
            completing = true;
            try
            {
#if UNITY_EDITOR
                Debug.LogError($"Wheel Lucky Result: Slot {index}, Title: {resultTitle}", this);
                if (granted != null)
                    for (int i = 0; i < granted.Count; i++)
                        Debug.LogError($"Wheel Lucky Reward: {granted[i].Key} x{granted[i].Amount}", this);
#endif
                callback?.Invoke(index, granted);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
            finally
            {
                completing = false;
                busy = false;
                RefreshUI();
            }
        }

        protected override void OnBeforeHide()
        {
            if (busy) CompleteSpin();
            base.OnBeforeHide();
        }

        private void OnDisable()
        {
            if (busy) CompleteSpin();
        }

        protected override void OnDestroy()
        {
            if (busy) CompleteSpin();
            if (spinButton != null) spinButton.onClick.RemoveListener(Spin);
            RewardsClaimed = null;
            base.OnDestroy();
        }
    }
}
