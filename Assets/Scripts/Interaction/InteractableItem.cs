using UnityEngine;

public class InteractableItem : MonoBehaviour
{
    public ItemData data;

    public void Interact()
    {
        var gm = GameManager.instance;
        if (gm == null || data == null || Time.timeScale == 0) return;
        string safeItemID = data.itemID.Trim().ToLowerInvariant();
        if (safeItemID == "phone")
        {
            if (gm.currentDay < 5 || gm.survival.phone) return;
            gm.survival.phone = true;
            gm.survival.Adjust(-25, 6);
            var night = FindFirstObjectByType<NightSurvival>();
            if (night != null) night.ShowPage(true);
            if (SaveManager.instance != null) SaveManager.instance.AutoSaveGameData();
            Destroy(gameObject);
            return;
        }

        // 1. Kiểm tra quyền nhặt đồ
        if (!GameManager.instance.CanCollectItems() && safeItemID != "notebook")
        {
            Debug.Log("Bạn cần tìm cuốn sổ tay trước khi thu thập vật phẩm này!");
            return;
        }

        // 2. KIỂM TRA ID VÀ LƯU VÀO GAME MANAGER + Ổ CỨNG (PLAYERPREFS)
        if (safeItemID == "notebook")
        {
            GameManager.instance.hasNotebook = true;
            PlayerPrefs.SetInt("HasNotebook", 1);
        }
        else if (safeItemID == "nippers") // Chú ý: Đảm bảo itemID của cái kềm là "nippers"
        {
            GameManager.instance.hasNippers = true;
            PlayerPrefs.SetInt("HasNippers", 1);
        }
        else if (safeItemID == "rope") // Dây thừng
        {
            GameManager.instance.hasRope = true;
            PlayerPrefs.SetInt("HasRope", 1);
        }
        else if (safeItemID == "key") // Chìa khóa
        {
            GameManager.instance.hasKey = true;
            PlayerPrefs.SetInt("HasKey", 1);
        }

        // Chốt sổ lưu vào máy tính!
        PlayerPrefs.Save();

        // 3. Tống vào túi đồ UI và xóa khỏi map
        if (InventoryManager.Instance != null) InventoryManager.Instance.AddItem(data);
        gm.survival.Adjust(-3, 4);
        if (SaveManager.instance != null) SaveManager.instance.AutoSaveGameData();
        Destroy(gameObject);
    }
}