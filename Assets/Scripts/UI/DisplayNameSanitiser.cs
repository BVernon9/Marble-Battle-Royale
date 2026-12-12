using System.Globalization;
using System.Text;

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
//
// Known residual: a run of combining marks over a single base character
// still renders as a vertical smear. The 16-unit cap bounds how far it
// can reach, and handling it properly needs grapheme-cluster splitting,
// which is more machinery than this display path warrants.
public static class DisplayNameSanitiser
{
    // Chosen to line up with the NetworkString<_16> on the in-room
    // roster path (LobbyPlayerState.DisplayName), so the same player
    // shows the same name in the server browser and in the lobby.
    // Session-property strings carry no cap of their own.
    //
    // This counts UTF-16 code units. Whether Fusion measures
    // NetworkString<_16> the same way, or in bytes, is worth confirming
    // against the current Fusion 2 docs - if it is bytes, a name using
    // multi-byte characters can still truncate differently over the
    // wire, which is a cosmetic mismatch rather than a safety one.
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

        StringBuilder safeName =
            new StringBuilder(MaxDisplayNameLength);

        for (int index = 0; index < trimmedName.Length; index++)
        {
            // A code point outside the Basic Multilingual Plane (an
            // emoji, say) is two chars, and both halves have to be kept
            // or dropped together.
            bool isSurrogatePair =
                char.IsHighSurrogate(trimmedName[index]) &&
                index + 1 < trimmedName.Length &&
                char.IsLowSurrogate(trimmedName[index + 1]);

            if (ShouldStrip(trimmedName, index))
            {
                if (isSurrogatePair)
                {
                    index++;
                }

                continue;
            }

            int characterWidth = isSurrogatePair ? 2 : 1;

            // Truncating mid-pair would leave an unpaired surrogate,
            // which is not well-formed UTF-16 and renders as tofu, so
            // the whole code point has to fit or the name stops here.
            if (safeName.Length + characterWidth > MaxDisplayNameLength)
            {
                break;
            }

            safeName.Append(trimmedName[index]);

            if (isSurrogatePair)
            {
                safeName.Append(trimmedName[index + 1]);
                index++;
            }
        }

        // A name made up entirely of stripped characters would
        // otherwise render as a blank row with no clue why.
        return safeName.Length > 0
            ? safeName.ToString()
            : FallbackDisplayName;
    }

    private static bool ShouldStrip(string name, int index)
    {
        char character = name[index];

        // '<' and '>' open and close every TMP rich-text tag, so
        // dropping them neutralises the markup without relying on
        // <noparse>, which the payload can close itself.
        if (character == '<' || character == '>')
        {
            return true;
        }

        // TMP_Text.parseCtrlCharacters, on by default, turns the literal
        // two-character sequences "\n" and "\t" into a real line break
        // or tab at render time - neither the backslash nor the letter
        // after it is a control character, so stripping control code
        // points alone would not catch this. Confirm the current
        // TextMeshPro docs before relying on that property instead of
        // this; the behaviour is TMP-version dependent.
        if (character == '\\')
        {
            return true;
        }

        // Reads the whole code point, so a supplementary-plane
        // character is categorised as itself rather than as two
        // surrogate halves.
        UnicodeCategory category =
            CharUnicodeInfo.GetUnicodeCategory(name, index);

        // Control: an embedded newline or tab breaks row layout even
        // once markup is neutralised.
        // Format: the invisible bidi overrides (U+202E and friends) and
        // tag characters, which reorder or hide a name on screen
        // without using any of the characters above.
        // Surrogate: only reported here for an unpaired half, which is
        // already-malformed input.
        return category == UnicodeCategory.Control ||
            category == UnicodeCategory.Format ||
            category == UnicodeCategory.Surrogate;
    }
}
