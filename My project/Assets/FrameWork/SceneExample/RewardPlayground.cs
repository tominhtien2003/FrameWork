using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FrameWork.Examples
{
    [DefaultExecutionOrder(-50)]
    public sealed class RewardPlayground : MonoBehaviour
    {
#if UNITY_EDITOR
        public static string TestId;
#endif
        [Header("Scene-local configs and inactive manager template")]
        public GameObject template;
        public DailyLoginConfig loginConfig;
        public DailyTaskConfig taskConfig;
        public PopupWheelLuckySimple wheel;
        public IndicatorManager indicator;
        public IndicatorTarget target;
        public IndicatorAction click, hold, automatic;
        public Button mode;
        public RectTransform wheelFace;
        public RectTransform interactionPoint;
        public Text balance, slots, loginInfo, taskInfo, stars, exchangeInfo, spinInfo, result, status, pending, interaction;
        public Image progress;
        public Button loginClaim, taskClaim, exchange, spin, adSuccess, adCancel, spend, reload, reset, fill, recover, range;
        public GameObject adPanel;
        public InventoryService Inventory { get; private set; }
        public DailyLoginManager Login { get; private set; }
        public DailyTaskManager Tasks { get; private set; }
        public PopupWheelLuckySimple Wheel => wheel;
        public IndicatorManager Indicator => indicator;

        private GameObject session;
        private RewardService rewards;
        private string prefix;
        private int adId;
        private bool changing, away, spinning, dirty;
        private float resetUntil;
        private static readonly Dictionary<string, int> Limits = new Dictionary<string, int>
        {
            ["coin"] = 1000, ["gem"] = 100, ["box"] = 1
        };

        private void Start()
        {
            // The configs are embedded in this scene, never project-wide game assets.
            string profile = "demo";
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(TestId)) profile = TestId;
#endif
            prefix = "fw.rewardlab." + profile + ".";
            loginConfig.SaveKey = prefix + "login";
            taskConfig.SaveKey = prefix + "tasks";
            wheel.Config.SaveKey = prefix + "wheel";
            wheel.AdRequested += RequestAd;
            click.Activated += Collect;
            hold.Activated += Collect;
            automatic.Activated += Collect;
            mode.onClick.AddListener(SwitchMode);
            indicator.SelectionChanged += Selection;
            loginClaim.onClick.AddListener(() => Claim(() => Login.Claim(Login.Service.NextDayIndex), "Đã nhận 50 xu đăng nhập."));
            taskClaim.onClick.AddListener(() => Claim(() => Tasks.ClaimTask(0, "collect"), "Đã nhận 2 ngọc và 3 sao."));
            exchange.onClick.AddListener(() => Claim(Tasks.ClaimReward, "Đã đổi 3 sao lấy 20 xu."));
            spin.onClick.AddListener(Spin);
            adSuccess.onClick.AddListener(() => Resolve(true));
            adCancel.onClick.AddListener(() => Resolve(false));
            spend.onClick.AddListener(() => Message(Inventory.TrySpend("coin", 10) ? "Đã tiêu 10 xu." : "Cần ít nhất 10 xu."));
            fill.onClick.AddListener(ToggleBoxes);
            recover.onClick.AddListener(Recover);
            reload.onClick.AddListener(() => Restart(false));
            reset.onClick.AddListener(ConfirmReset);
            range.onClick.AddListener(ToggleRange);
            OpenSession();
        }

        private void OpenSession()
        {
            session = Instantiate(template, template.transform.parent);
            session.name = "Demo services";
            Login = session.GetComponent<DailyLoginManager>();
            Tasks = session.GetComponent<DailyTaskManager>();
            session.SetActive(true);
            Inventory = new InventoryService(prefix + "inventory", 4, Limits);
            rewards = new RewardService(Inventory);
            rewards.Bind(Login);
            rewards.Bind(Tasks);
            wheelFace.localRotation = Quaternion.identity;
            wheel.RebuildSlots();
            rewards.Bind(wheel);
            Inventory.Changed += Invalidate;
            Tasks.Changed += Invalidate;
            Login.Changed += Invalidate;
            changing = false;
            result.text = "1 lượt miễn phí mỗi ngày";
            Message("Bắt đầu bằng điểm danh hoặc bấm Collect 3 lần.");
            Refresh();
        }

        private void Invalidate() => dirty = true;
        private void Selection(IndicatorTarget selected) => Invalidate();
        private void Message(string text) { status.text = text; dirty = true; }

        private void Collect(IndicatorAction action)
        {
            if (changing || away || indicator.CurrentTarget != target) return;
            if (Tasks.Service.GetProgress("collect") >= 3)
            {
                Message("Đã nhặt đủ 3 vật phẩm hôm nay.");
                return;
            }
            Tasks.Service.AddProgress("pickup");
            Message(Tasks.Service.CanClaim(0, "collect") ? "Đủ 3 lượt. Bấm Nhận nhiệm vụ." : "Đã nhặt thêm một vật phẩm.");
        }

        private void Claim(Func<bool> claim, string success)
        {
            if (changing) return;
            try { Message(claim() ? success : "Chưa đủ điều kiện hoặc đã nhận."); }
            catch (InvalidOperationException) when (Login.Pending != null || Tasks.Pending != null)
            {
                Message("Thưởng đang chờ. Dọn túi rồi bấm Khôi phục.");
            }
        }

        private void SwitchMode()
        {
            if (changing) return;
            var old = target.Actions[0];
            var next = old == click ? hold : old == hold ? automatic : click;
            target.RemoveAction(old);
            target.AddAction(next);
            Message(next == hold ? "Giữ nút Hold đủ 1 giây. Nhả sớm để hủy." :
                next == automatic ? "Auto nhặt một lần sau 1,4 giây trong tầm. Ra rồi vào tầm để thử lại." :
                "Bấm Collect để nhặt một vật phẩm.");
        }

        private void ToggleRange()
        {
            away = !away;
            indicator.Observer.position = target.transform.position + (away ? Vector3.right * 10f : Vector3.zero);
            indicator.EnableAutomaticSelection();
            Message(away ? "Đã ra ngoài tầm. Indicator sẽ ẩn." : "Đã trở về tầm tương tác.");
        }

        private void ToggleBoxes()
        {
            int count = Inventory.GetAmount("box");
            if (count > 0) Inventory.TrySpend("box", count);
            else Inventory.TryAdd("box", Inventory.Capacity - Inventory.UsedSlots);
            Message(count > 0 ? "Đã dọn hộp. Khôi phục thưởng đang chờ nếu có." :
                "Thử nhận loại tiền chưa có trong túi để tạo thưởng chờ.");
        }

        private void Recover()
        {
            if (changing || wheel.IsBusy) return;
            bool ok = rewards.Recover(Login) & rewards.Recover(Tasks) & rewards.Recover(wheel);
            Message(ok ? "Đã đối soát xong. Không còn thưởng chờ." : "Chưa đủ chỗ. Dọn túi và thử lại.");
        }

        private void Spin()
        {
            if (changing || !wheel.CanStartSpin) return;
            wheel.Spin();
            spinning = wheel.IsBusy && !adPanel.activeSelf;
            Invalidate();
        }

        private void RequestAd(int id)
        {
            adId = id;
            adPanel.SetActive(true);
            Message("Quảng cáo mô phỏng. Chọn kết quả để tiếp tục.");
        }

        private void Resolve(bool success)
        {
            if (!adPanel.activeSelf) return;
            adPanel.SetActive(false);
            wheel.ResolveAd(adId, success);
            spinning = wheel.IsBusy;
            Message(spinning ? "Quảng cáo thành công. Đang quay..." : "Đã hủy quảng cáo. Không cấp thưởng.");
        }

        private void ConfirmReset()
        {
            if (changing || wheel.IsBusy) return;
            if (resetUntil > Time.unscaledTime) { Restart(true); return; }
            resetUntil = Time.unscaledTime + 4;
            Message("Bấm Xóa demo lần nữa trong 4 giây để xác nhận.");
        }

        private void Restart(bool clear)
        {
            if (changing || wheel.IsBusy) return;
            resetUntil = 0;
            StartCoroutine(Reopen(clear));
        }

        private IEnumerator Reopen(bool clear)
        {
            changing = true;
            Refresh();
            Tasks.Save();
            Login.Save();
            PlayerPrefs.Save();
            Detach();
            Destroy(session);
            // Both managers write their snapshots again from OnDestroy.
            yield return null;
            if (clear)
            {
                PlayerPrefs.DeleteKey(prefix + "inventory");
                foreach (var source in new[] { "login", "tasks", "wheel" })
                    foreach (var suffix in new[] { "", ".sequence", ".pending", ".day", ".used" })
                        PlayerPrefs.DeleteKey(prefix + source + suffix);
                PlayerPrefs.Save();
            }
            if (clear)
            {
                away = false;
                target.RemoveAction(target.Actions[0]);
                target.AddAction(click);
                indicator.EnableAutomaticSelection();
            }
            OpenSession();
            Message(clear ? "Đã đặt lại dữ liệu demo." : "Đã nạp lại dữ liệu đã lưu.");
        }

        private void LateUpdate()
        {
            if (changing || Inventory == null) return;
            // Track a fixed point on the dashboard for all aspect ratios.
            var camera = indicator.WorldCamera;
            var point = camera.ScreenToWorldPoint(new Vector3(interactionPoint.position.x, interactionPoint.position.y, 10f));
            target.transform.position = point;
            indicator.Observer.position = point + (away ? Vector3.right * 10f : Vector3.zero);
            if (spinning && !wheel.IsBusy)
            {
                spinning = false;
                var item = wheel.Config.Slots[wheel.LastResultIndex];
                result.text = "Kết quả     " + item.Title;
                Message(wheel.Pending == null ? "Đã cộng thưởng vòng quay vào túi." : "Thưởng vòng quay đang chờ.");
            }
            if (resetUntil > 0 && Time.unscaledTime >= resetUntil)
            {
                resetUntil = 0;
                Message("Đã hủy yêu cầu xóa.");
            }
            if (dirty) Refresh();
        }

        private void Refresh()
        {
            dirty = false;
            bool waiting = wheel.IsBusy || changing;
            bool loginPending = Login.Pending != null;
            bool taskPending = Tasks.Pending != null;
            bool wheelPending = !wheel.IsBusy && wheel.Pending != null;
            bool hasPending = loginPending || taskPending || wheelPending;
            var board = Tasks.Service;
            int n = board.GetProgress("collect");
            balance.text = $"{Inventory.GetAmount("coin")} xu      {Inventory.GetAmount("gem")} ngọc";
            slots.text = $"{Inventory.UsedSlots} / 4 ô    •    {Inventory.GetAmount("box")} hộp thử";
            loginInfo.text = loginPending ? "Chờ cấp thưởng" : Login.Service.CanClaim ? "Hôm nay     +50 xu" : "Đã nhận hôm nay";
            taskInfo.text = board.IsClaimed("collect") ? "Đã hoàn thành" : $"Nhặt vật phẩm     {n} / 3";
            progress.fillAmount = n / 3f;
            stars.text = $"{board.Stars} sao";
            exchangeInfo.text = taskPending ? "Đang chờ khôi phục" : "3 sao đổi 20 xu";
            var action = target.Actions[0];
            interaction.text = action == click ? "Click   /   Đổi" : action == hold ? "Hold   /   Đổi" : "Auto   /   Đổi";
            mode.interactable = !waiting;
            spinInfo.text = wheel.IsBusy ? "Đang xử lý" : $"Lượt miễn phí còn lại     {wheel.RemainingFreeSpins}";
            pending.text = hasPending ? "Chờ cấp    " + (loginPending ? "Điểm danh  " : "") +
                (taskPending ? "Nhiệm vụ  " : "") + (wheelPending ? "Vòng quay" : "") : "Không có thưởng chờ";
            loginClaim.interactable = !waiting && Login.Service.CanClaim && !loginPending;
            taskClaim.interactable = !waiting && board.CanClaim(0, "collect") && !taskPending;
            exchange.interactable = !waiting && board.Stars >= 3 && !taskPending;
            spend.interactable = !waiting && Inventory.GetAmount("coin") >= 10;
            recover.interactable = !waiting && hasPending;
            reload.interactable = reset.interactable = fill.interactable = range.interactable = !waiting;
            spin.interactable = !waiting && wheel.CanStartSpin && Inventory.UsedSlots < Inventory.Capacity;
            spin.GetComponentInChildren<Text>().text = spinning ? "Đang quay..." : wheel.RequiresAds ? "Quay bằng Ads" : "Quay miễn phí";
            fill.GetComponentInChildren<Text>().text = Inventory.GetAmount("box") > 0 ? "Dọn hộp" : "Lấp đầy túi";
            range.GetComponentInChildren<Text>().text = away ? "Vào tầm" : "Ra ngoài tầm";
            reset.GetComponentInChildren<Text>().text = resetUntil > 0 ? "Xác nhận xóa" : "Xóa demo";
            click.SetText(n < 3 ? "Collect" : "Done");
        }

        private void Detach()
        {
            if (Inventory != null) Inventory.Changed -= Invalidate;
            if (Login != null) Login.Changed -= Invalidate;
            if (Tasks != null) Tasks.Changed -= Invalidate;
            rewards?.Dispose();
        }

        private void OnDestroy()
        {
            if (wheel != null)
            {
                if (wheel.IsBusy) wheel.gameObject.SetActive(false);
                wheel.AdRequested -= RequestAd;
            }
            if (click != null) click.Activated -= Collect;
            if (hold != null) hold.Activated -= Collect;
            if (automatic != null) automatic.Activated -= Collect;
            if (indicator != null) indicator.SelectionChanged -= Selection;
            Detach();
        }
    }
}
