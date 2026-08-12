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
            aiCountIncreaseButton.onClick.AddListener(() =>
                MatchSettingsState.Instance.SetAiCount(MatchSettingsState.Instance.AiCount + 1));
            aiCountDecreaseButton.onClick.AddListener(() =>
                MatchSettingsState.Instance.SetAiCount(MatchSettingsState.Instance.AiCount - 1));
        }

        MatchSettingsState.Instance.OnAiCountChanged += HandleAiCountChanged;
        HandleAiCountChanged(MatchSettingsState.Instance.AiCount);
    }

    private void HandleAiCountChanged(int newValue)
    {
        aiCountText.text = newValue.ToString();
    }
}