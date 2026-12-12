using Fusion;
using UnityEngine;

public struct MarbleInputData : INetworkInput
{
    // Untrusted: this is filled in on the input authority, so the state
    // authority cannot assume any bound on it. NetworkSessionManager.OnInput
    // normalises it, but that runs on the sender. Anything reading this on the
    // host must bound it first — see MarbleMovement.SanitiseMovementInput.
    public Vector2 Movement;
}