using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyRoomSettingsController : MonoBehaviour
{
    [SerializeField] private TMP_Text aiCountText;
    [SerializeField] private Button aiCountIncreaseButton;
    [SerializeField] private Button aiCountDecreaseButton;

    private Coroutine waitCoroutine;
    private bool isHost;

    private void OnEnable()
    {
        waitCoroutine = StartCoroutine(WaitForMatchSettings());
    }

    private void OnDisable()
    {
        if (waitCoroutine != null)
            StopCoroutine(waitCoroutine);

        // Named handlers so they can be removed; safe even if the coroutine never reached AddListener.
        if (aiCountIncreaseButton != null)
            aiCountIncreaseButton.onClick.RemoveListener(HandleIncreaseClicked);

        if (aiCountDecreaseButton != null)
            aiCountDecreaseButton.onClick.RemoveListener(HandleDecreaseClicked);

        if (MatchSettingsState.Instance != null)
            MatchSettingsState.Instance.OnAiCountChanged -= HandleAiCountChanged;
    }

    private IEnumerator WaitForMatchSettings()
    {
        yield return new WaitUntil(() => MatchSettingsState.Instance != null);

        isHost = MatchSettingsState.Instance.Object.HasStateAuthority;

        aiCountIncreaseButton.gameObject.SetActive(isHost);
        aiCountDecreaseButton.gameObject.SetActive(isHost);

        if (isHost)
        {
            aiCountIncreaseButton.onClick.AddListener(HandleIncreaseClicked);
            aiCountDecreaseButton.onClick.AddListener(HandleDecreaseClicked);
        }

        MatchSettingsState.Instance.OnAiCountChanged += HandleAiCountChanged;
        HandleAiCountChanged(MatchSettingsState.Instance.AiCount);
    }

    private void HandleIncreaseClicked()
    {
        MatchSettingsState settings = MatchSettingsState.Instance;
        if (settings == null)
            return;

        settings.SetAiCount(settings.AiCount + 1);
    }

    private void HandleDecreaseClicked()
    {
        MatchSettingsState settings = MatchSettingsState.Instance;
        if (settings == null)
            return;

        settings.SetAiCount(settings.AiCount - 1);
    }

    private void HandleAiCountChanged(int newValue)
    {
        aiCountText.text = newValue.ToString();
    }
}