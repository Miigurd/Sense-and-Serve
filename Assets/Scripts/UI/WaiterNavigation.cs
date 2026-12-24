using UnityEngine;
using UnityEngine.InputSystem;

// All navigation feedback belongs to the local Waiter. Never changes movement.
internal sealed class WaiterNavigation
{
    private readonly AudioSource beacon, steps;
    private readonly AudioClip tap, bell, clink, step;
    private readonly AudioSource ambience;
    private float ambientLevel, restoreAt, echoAt, stopPadAt, stepDistance;
    private Vector3 previous;
    private Gamepad vibrating;
    private bool ducked;
    internal bool Haptics { get; private set; }

    internal WaiterNavigation(Transform parent, AudioSource room)
    {
        ambience = room;
        var emitter = new GameObject("Waiter focus");
        emitter.transform.SetParent(parent, false);
        beacon = emitter.AddComponent<AudioSource>();
        beacon.spatialBlend = 1;
        beacon.dopplerLevel = 0;
        beacon.rolloffMode = AudioRolloffMode.Linear;
        beacon.minDistance = 1.5f;
        beacon.maxDistance = 24;
        steps = parent.gameObject.AddComponent<AudioSource>();
        tap = TicketHUD.Tone(285, .075f);
        bell = Resources.Load<AudioClip>("Audio/Bistro_ServiceBell_Ping");
        clink = TicketHUD.Tone(1530, .2f);
        step = TicketHUD.Tone(125, .12f);
    }

    internal void ToggleHaptics()
    {
        Haptics = !Haptics && Gamepad.current != null;
        StopPad();
    }

    internal void Play(Vector3 position, int index, Vector3 local)
    {
        beacon.Stop();
        beacon.transform.position = position + Vector3.up;
        beacon.clip = index == 0 ? tap : index == 1 && bell ? bell : clink;
        beacon.volume = .76f;
        beacon.pitch = local.z < 0 ? .89f : 1;
        beacon.Play();
        echoAt = Time.unscaledTime + Mathf.Lerp(.16f, .45f, local.magnitude / 12);
        restoreAt = echoAt + .4f;
        if (ambience && !ducked)
        {
            ambientLevel = ambience.volume;
            ambience.volume *= .35f;
            ducked = true;
        }
        if (Haptics && Gamepad.current != null)
        {
            StopPad();
            vibrating = Gamepad.current;
            float side = local.normalized.x;
            vibrating.SetMotorSpeeds(.35f * (1 - side), .35f * (1 + side));
            stopPadAt = Time.unscaledTime + .12f;
        }
    }

    internal void Tick(Vector3 player)
    {
        if (vibrating != null && Time.unscaledTime >= stopPadAt) StopPad();
        if (echoAt > 0 && Time.unscaledTime >= echoAt)
        {
            beacon.volume = .53f;
            beacon.Play();
            echoAt = 0;
        }
        if (ducked && Time.unscaledTime >= restoreAt) Restore();
        float distance = Vector3.Distance(player, previous);
        previous = player;
        if (distance > 2) { stepDistance = 0; return; }
        stepDistance += distance;
        if (stepDistance < 1.55f) return;
        stepDistance = 0;
        bool wall = NearWall(player);
        steps.pitch = wall ? 1.6f : .92f;
        steps.PlayOneShot(step, wall ? .25f : .1f);
    }

    internal static bool NearWall(Vector3 player)
    {
        foreach (var hit in Physics.OverlapSphere(player, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            // The diner's CounterCollider lives on a child of CounterDivider.
            for (var part = hit.transform; part; part = part.parent)
                if (part.name.StartsWith("Wall_") || part.name == "CounterDivider") return true;
        }
        return false;
    }

    internal void DrawArc(Vector3 local, float x, float y)
    {
        if (local.sqrMagnitude < .02f) return;
        float angle = Mathf.Atan2(local.x, local.z);
        for (int i = -3; i <= 3; i++)
        {
            float a = angle + i * .22f;
            float size = i == 0 ? 6 : 2;
            GUI.DrawTexture(new Rect(x + Mathf.Sin(a)*9 - size/2, y - Mathf.Cos(a)*9 - size/2, size, size), Texture2D.whiteTexture);
        }
    }

    private void StopPad()
    {
        if (vibrating != null && vibrating.added) vibrating.SetMotorSpeeds(0, 0);
        vibrating = null;
    }

    private void Restore()
    {
        if (ambience && ducked) ambience.volume = ambientLevel;
        ducked = false;
    }

    internal void Stop()
    {
        if (beacon && beacon.isPlaying) beacon.Stop();
        echoAt = 0;
        Restore();
        StopPad();
    }

    internal void Dispose()
    {
        Stop();
        Object.Destroy(tap);
        Object.Destroy(clink);
        Object.Destroy(step);
    }
}
