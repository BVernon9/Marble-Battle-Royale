// Turns a player-supplied name into something safe to assign to a
// TMP_Text. Display names reach the UI from three sources the local
// client does not control - PlayerPrefs (player-editable on disk),
// Fusion session properties, and networked state written by a peer -
// and TextMeshPro parses "<...>" as rich-text markup by default, so an
// unsanitised name is markup rather than text.
//
// This lives in the UI layer deliberately: rendering is the only point
// that holds against a hostile peer, because a cap applied where the
// name is authored (SettingsManager) only binds a well-behaved client.
public static class DisplayNameSanitiser
{
    // Matches the NetworkString<_16> cap on the in-room roster path
    // (LobbyPlayerState.DisplayName), so the same player shows the same
    // name in the server browser and in the lobby. Session-property
    // strings carry no cap of their own.
    public const int MaxDisplayNameLength = 16;

    // The fallback used everywhere a name is missing or unusable -
    // SettingsManager.SetDisplayName, LobbyPlayerState.RpcSubmitLobbyData
    // and NetworkSessionManager's marble label all substitute "Player".
    private const string FallbackDisplayName = "Player";

    public static string ToSafeDisplayName(string untrustedName)
    {
        if (string.IsNullOrWhiteSpace(untrustedName))
        {
            return FallbackDisplayName;
        }

        string trimmedName = untrustedName.Trim();

        System.Text.StringBuilder safeName =
            new System.Text.StringBuilder(MaxDisplayNameLength);

        foreach (char character in trimmedName)
        {
            if (safeName.Length >= MaxDisplayNameLength)
            {
                break;
            }

            // '<' and '>' open and close every TMP rich-text tag, so
            // dropping them neutralises the markup without relying on
            // <noparse>, which the payload can close itself. Control
            // characters (newline, tab) survive markup neutralisation
            // but still break row layout, so they go too.
            if (character == '<' ||
                character == '>' ||
                char.IsControl(character))
            {
                continue;
            }

            safeName.Append(character);
        }

        // A name made up entirely of stripped characters would
        // otherwise render as a blank row with no clue why.
        return safeName.Length > 0
            ? safeName.ToString()
            : FallbackDisplayName;
    }
}
