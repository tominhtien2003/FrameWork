using System;
using System.Collections.Generic;

namespace FrameWork
{
    /// <summary>
    /// Game cung cấp kỳ bán hàng từ đồng hồ tin cậy và giá cả gói từ config.
    /// Mỗi chiều mua hoặc bán dùng số thứ tự bắt đầu từ 1 cho từng offer trong kỳ.
    /// Giữ nguyên kỳ và số thứ tự khi thử lại cùng yêu cầu.
    /// </summary>
    public sealed class ShopService
    {
        readonly InventoryService inventory;

        public ShopService(InventoryService inventory) =>
            this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

        static string Source(string offer, bool selling) =>
            (selling ? "shop/sell/" : "shop/buy/") + offer;

        public int Completed(string offer, int period, bool selling = false) =>
            inventory.LastExchange(Source(offer, selling), period);

        public bool TryBuy(string offer, string currency, string item, int price, int quantity,
            int period, int order, int limit, int discountPercent = 0)
        {
            if (price <= 0 || discountPercent < 0 || discountPercent >= 100) return false;
            int cost = (int)(((long)price * (100 - discountPercent) + 99) / 100);
            return Trade(offer, period, order, limit, false, currency, cost, item, quantity);
        }

        public bool TrySell(string offer, string currency, string item, int price, int quantity,
            int period, int order, int limit) =>
            Trade(offer, period, order, limit, true, item, quantity, currency, price);

        bool Trade(string offer, int period, int order, int limit, bool selling,
            string payment, int cost, string reward, int amount)
        {
            if (period < 0 || order < 1 || order > limit || cost <= 0 || amount <= 0 ||
                string.IsNullOrWhiteSpace(offer) || string.IsNullOrWhiteSpace(payment) ||
                string.IsNullOrWhiteSpace(reward) || payment == reward) return false;
            return inventory.TryExchange(Source(offer, selling), order,
                new Dictionary<string, int> { [payment] = cost },
                new Dictionary<string, int> { [reward] = amount }, period);
        }
    }
}
