using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CapyMergeDefense.Economy;
using CapyMergeDefense.Grid;
using CapyMergeDefense.Gacha;

namespace CapyMergeDefense.UI
{
    public class HudAndShopController : MonoBehaviour
    {
        public EconomyAndOfflineManager economy;
        public MergeGridManager grid;
        public GachaSystem gacha;

        public TextMeshProUGUI manaText;
        public TextMeshProUGUI summonCostText;
        public TextMeshProUGUI goldText;
        public TextMeshProUGUI gemsText;
        public TextMeshProUGUI pityText;
        public Button summonButton;

        private void Start()
        {
            if (summonButton != null)
            {
                summonButton.onClick.AddListener(OnSummonClicked);
            }
            RefreshUI();
        }

        public void OnSummonClicked()
        {
            if (economy == null || grid == null) return;
            if (grid.FindFirstEmptySlot() < 0)
            {
                Debug.Log("[HUD] Grid full! Merge units first.");
                return;
            }
            if (economy.TrySpendManaForSummon())
            {
                grid.TrySpawnUnit(1, out _);
                RefreshUI();
            }
        }

        public void RefreshUI()
        {
            if (economy != null)
            {
                if (manaText != null) manaText.text = $"Mana: {Mathf.FloorToInt(economy.currentMana)}";
                if (summonCostText != null) summonCostText.text = $"Invocar ({Mathf.FloorToInt(economy.GetNextSummonManaCost())})";
                if (goldText != null) goldText.text = $"Oro: {economy.permanentGold}";
                if (gemsText != null) gemsText.text = $"Gemas: {economy.gems}";
            }
            if (gacha != null && pityText != null)
            {
                pityText.text = $"Pity Legendario: {gacha.pullsWithoutLegendary}/{GachaSystem.PityLimit}";
            }
        }
    }
}
