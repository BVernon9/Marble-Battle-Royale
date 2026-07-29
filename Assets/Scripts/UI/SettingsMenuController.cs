using TMPro;
using UnityEngine;

public class SettingsMenuController : MonoBehaviour
{
    [Header("Player Settings")]
    [SerializeField] private TMP_InputField displayNameInput;
    [SerializeField] private TMP_Dropdown marbleColourDropdown;

    [Header("Match Settings")]
    [SerializeField] private TMP_Dropdown aiCountDropdown;

    private void OnEnable()
    {
        PopulateControls();
        AddListeners();
    }

    private void OnDisable()
    {
        RemoveListeners();
    }

    private void PopulateControls()
    {
        SettingsManager settingsManager = SettingsManager.Instance;

        if (settingsManager == null)
        {
            Debug.LogError(
                "SettingsMenuController could not find SettingsManager."
            );

            return;
        }

        displayNameInput.SetTextWithoutNotify(
            settingsManager.DisplayName
        );

        marbleColourDropdown.SetValueWithoutNotify(
            settingsManager.MarbleColourIndex
        );

        aiCountDropdown.SetValueWithoutNotify(
            settingsManager.AiCount
        );
    }

    private void AddListeners()
    {
        displayNameInput.onEndEdit.AddListener(
            HandleDisplayNameChanged
        );

        marbleColourDropdown.onValueChanged.AddListener(
            HandleMarbleColourChanged
        );

        aiCountDropdown.onValueChanged.AddListener(
            HandleAiCountChanged
        );
    }

    private void RemoveListeners()
    {
        displayNameInput.onEndEdit.RemoveListener(
            HandleDisplayNameChanged
        );

        marbleColourDropdown.onValueChanged.RemoveListener(
            HandleMarbleColourChanged
        );

        aiCountDropdown.onValueChanged.RemoveListener(
            HandleAiCountChanged
        );
    }

    private void HandleDisplayNameChanged(string newName)
    {
        SettingsManager.Instance.SetDisplayName(newName);

        displayNameInput.SetTextWithoutNotify(
            SettingsManager.Instance.DisplayName
        );
    }

    private void HandleMarbleColourChanged(int colourIndex)
    {
        SettingsManager.Instance.SetMarbleColourIndex(
            colourIndex
        );
    }

    private void HandleAiCountChanged(int aiCount)
    {
        SettingsManager.Instance.SetAiCount(aiCount);
    }
}