using System;

namespace CapyMergeDefense.Data
{
    [Serializable]
    public sealed class PlayStoreCatalog
    {
        public PlayStoreProduct[] shop_products;
    }

    [Serializable]
    public sealed class PlayStoreProduct
    {
        public string sku;
        public string name;
        public float price_pen;
        public float price_usd;
        public bool one_time_purchase;
        public int gems;
        public int gold;
        public string guaranteed_unit_id;
        public bool removes_optional_ads;
        public int base_gems;
        public float first_purchase_multiplier;

        public string FormattedFallbackPrice =>
            price_pen > 0f ? $"S/ {price_pen:0.00}" : $"$ {price_usd:0.00}";

        public string Summary
        {
            get
            {
                if (removes_optional_ads) return "Beneficios de anuncios opcionales";
                if (one_time_purchase) return $"{gems} gemas · {gold:N0} oro · Caballero Rayo";
                return $"{base_gems} gemas · {(int)(base_gems * first_purchase_multiplier)} en la primera compra";
            }
        }
    }
}
