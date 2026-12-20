using UnityEngine;
using TMPro;

public class BedInteraction : MonoBehaviour
{
    private bool isPlayerNear = false;
    private bool isSleeping = false; // Chặn spam phím E

    [Header("Cài đặt")]
    public string notebookItemID = "notebook";
    public TextMeshProUGUI interactPromptText;

    private void OnTriggerEnter(Collider other)
    {
        // Kiểm tra xem có đúng là Player chạm vào không
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
            if (interactPromptText != null)
            {
                interactPromptText.text = "Bấm [E] để ngủ qua đêm";
                interactPromptText.gameObject.SetActive(true);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
            if (interactPromptText != null) interactPromptText.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        var gm = GameManager.instance;
        if (gm == null || gm.NightOver || gm.isEscapeStart || Time.timeScale == 0) return;
        if (isPlayerNear && Input.GetKeyDown(KeyCode.E) && !isSleeping)
        {
            if (EnemyPatrol.totalChasingEnemies == 0)
            {
                isSleeping = true; // Khóa phím
                if (interactPromptText != null) interactPromptText.gameObject.SetActive(false);

                gm.SleepThroughNight();
            }
            else
            {
                if (interactPromptText != null)
                    interactPromptText.text = "<color=red>Thoát khỏi lính gác trước khi ngủ!</color>";
            }
        }
    }
}