using UnityEngine;

// Tương thích với nút cũ của các prefab menu.
public class MainMenuController : MonoBehaviour
{
    public void BamNutChoiMoi()
    {
        var menu = GetComponent<MainMenuManager>();
        if (menu != null) menu.StartNewGame();
    }
}
