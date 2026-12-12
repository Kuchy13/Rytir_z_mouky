using UnityEngine;

public class PlayerItemAction : MonoBehaviour
{
    public enum HandItemType
    {
        None,
        Sword,    // Meè -> útok
        Pickaxe,  // Krumpáè -> tìžba
        HealItem  // Léèení
    }

    [System.Serializable]
    public struct HandItemVisual
    {
        public HandItemType itemType;
        public GameObject visualObject; // Zástupný objekt v ruce (napø. meè, krumpáè, lahvièka)
        public string animatorTrigger;  // Název Triggeru v Animatoru (napø. "Attack", "Mine", "Heal")
        public float cooldown;          // Pauza mezi použitími (v sekundách)
    }

    [Header("Co má hráè aktuálnì v ruce")]
    [SerializeField] private HandItemType currentItem = HandItemType.Sword;

    [Header("Nastavení pøedmìtù a animací")]
    [SerializeField] private HandItemVisual[] items;
    [SerializeField] private Animator animator;

    private float nextUseTime = 0f;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        RefreshHandVisuals();
    }

    private void OnValidate()
    {
        RefreshHandVisuals();
    }

    private void Update()
    {
        // Levé tlaèítko myši (0 = levé, 1 = pravé)
        if (Input.GetMouseButtonDown(0))
        {
            TryUseCurrentItem();
        }

        // Volitelné rychlé pøepínání v ruce klávesami 1, 2, 3 pro testování
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetHandItem(HandItemType.Sword);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetHandItem(HandItemType.Pickaxe);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetHandItem(HandItemType.HealItem);
        if (Input.GetKeyDown(KeyCode.Alpha0)) SetHandItem(HandItemType.None);
    }

    public void SetHandItem(HandItemType newItem)
    {
        currentItem = newItem;
        RefreshHandVisuals();
    }

    private void TryUseCurrentItem()
    {
        if (currentItem == HandItemType.None || Time.time < nextUseTime)
        {
            return;
        }

        HandItemVisual activeItem;
        if (!TryGetItemVisual(currentItem, out activeItem))
        {
            return;
        }

        nextUseTime = Time.time + Mathf.Max(0.05f, activeItem.cooldown);

        if (animator != null && !string.IsNullOrEmpty(activeItem.animatorTrigger))
        {
            animator.SetTrigger(activeItem.animatorTrigger);
        }

        // Sem si mùžete pozdìji doplnit samotný efekt zásahu / tìžby / vyléèení
        switch (currentItem)
        {
            case HandItemType.Sword:
                // napø. poškození nepøítele pøed hráèem
                break;
            case HandItemType.Pickaxe:
                // napø. tìžba rudy/kamene pøed hráèem
                break;
            case HandItemType.HealItem:
                // napø. pøidání životù hráèi
                break;
        }
    }

    private void RefreshHandVisuals()
    {
        if (items == null)
        {
            return;
        }

        foreach (var entry in items)
        {
            if (entry.visualObject != null)
            {
                entry.visualObject.SetActive(entry.itemType == currentItem);
            }
        }
    }

    private bool TryGetItemVisual(HandItemType type, out HandItemVisual found)
    {
        if (items != null)
        {
            foreach (var entry in items)
            {
                if (entry.itemType == type)
                {
                    found = entry;
                    return true;
                }
            }
        }

        found = default;
        return false;
    }
}