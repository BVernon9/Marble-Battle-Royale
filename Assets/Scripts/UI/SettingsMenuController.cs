using TMPro;
using UnityEngine;

public class SettingsMenuController : MonoBehaviour
{
    [Header("Player Settings")]
    [SerializeField] private TMP_InputField displayNameInput;
    [SerializeField] private TMP_Dropdown marbleColourDropdown;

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
    }

    private void AddListeners()
    {
        displayNameInput.onEndEdit.AddListener(
            HandleDisplayNameChanged
        );

        marbleColourDropdown.onValueChanged.AddListener(
            HandleMarbleColourChanged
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
    }

    private void HandleDisplayNameChanged(string newName)
    {
        SettingsManager settingsManager = SettingsManager.Instance;

        if (settingsManager == null)
        {
            return;
        }

        settingsManager.SetDisplayName(newName);

        displayNameInput.SetTextWithoutNotify(
            settingsManager.DisplayName
        );
    }

    private void HandleMarbleColourChanged(int colourIndex)
    {
        SettingsManager settingsManager = SettingsManager.Instance;

        if (settingsManager == null)
        {
            return;
        }

        settingsManager.SetMarbleColourIndex(
            colourIndex
        );
    }
}