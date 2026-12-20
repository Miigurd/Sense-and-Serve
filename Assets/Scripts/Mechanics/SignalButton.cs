using Fusion;
using UnityEngine;

public class SignalButton : NetworkBehaviour
{
    [Tooltip("The color this button will flash in the kitchen when pressed.")]
    public Color signalColor = Color.red;

    public void PressButton()
    {
        if (!GameManager.ActionsAllowed) return;
        // We allow anyone to press the button (though only Mute will physically see it)
        if (HasStateAuthority)
        {
            RPC_SendSignalClient(signalColor);
        }
        else
        {
            RPC_SendSignalServer(signalColor);
        }
    }

    // MIGRATION NOTE: Unified RPC attribute targets StateAuthority
    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_SendSignalServer(Color color)
    {
        if (!GameManager.ActionsAllowed) return;
        // Server receives the button press and tells all clients to flash the kitchen lights
        RPC_SendSignalClient(color);
    }

    // MIGRATION NOTE: Unified RPC attribute targets all clients
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_SendSignalClient(Color color)
    {
        if (SignalReceiver.Instance != null)
        {
            // Flash the lights in the kitchen!
            SignalReceiver.Instance.FlashLight(color);
        }
    }
}
