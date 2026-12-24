using Fusion;
using UnityEngine;

public class SignalButton : NetworkBehaviour
{
    [Tooltip("The color this button will flash in the kitchen when pressed.")]
    public Color signalColor = Color.red;

    public void PressButton()
    {
        var local = NetworkPlayerController.Local;
        if (local) local.GetComponent<PlayerInteract>().Send(this, PlayerInteract.Command.Signal);
    }

    internal void ApplySignal() => RPC_SendSignalClient(signalColor);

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
