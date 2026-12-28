using UnityEngine;
using Command = PlayerInteract.Command;

public sealed partial class TicketHUD
{
    private int clickedFrame = -1;

    // IMGUI draws the HUD, but all gameplay input uses the same Input System devices.
    // Consume a press once even when multiple Game views repaint in a frame.
    private bool ActionButton(Rect rect, string label, GUIStyle style = null)
    {
        if (Event.current.type != EventType.Repaint) return false;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        bool over = false;
        if (mouse != null && GUI.enabled && Application.isFocused)
        {
            var point = mouse.position.ReadValue();
            point.y = Screen.height - point.y;
            over = rect.Contains(GUI.matrix.inverse.MultiplyPoint3x4(point));
        }
        if (diner) PaintButton(rect,label,over,over && mouse.leftButton.isPressed);
        else
        {
            style ??= GUI.skin.button;
            style.Draw(rect, new GUIContent(label), over, over && mouse.leftButton.isPressed, false, false);
        }
        if (!over || clickedFrame == Time.frameCount || !mouse.leftButton.wasPressedThisFrame) return false;
        clickedFrame = Time.frameCount;
        return true;
    }

    private void DrawOptions(PlayerRole role)
    {
        if (role != PlayerRole.Blind || navigation == null) return;
        var old = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 940f, Screen.height / 540f, 1.65f);
        GUI.matrix = Matrix4x4.TRS(new Vector3(8,Screen.height * .18f,0), Quaternion.identity, Vector3.one * scale);
        const float w = 230;
        var tint = GUI.color;
        GUI.color = new Color32(29,40,49,255);
        GUI.DrawTexture(new Rect(10,10,w,112),Texture2D.whiteTexture);
        GUI.color = tint;
        GUI.Box(new Rect(10,10,w,112), "Waiter accessibility");
        if (ActionButton(new Rect(18,38,w-16,32), spatial ? "Cues   /   Room" : "Cues   /   Classic"))
        {
            spatial = !spatial;
            navigation.Stop();
            if (cue) cue.Stop();
        }
        bool enabled = GUI.enabled;
        GUI.enabled = spatial && UnityEngine.InputSystem.Gamepad.current != null;
        if (ActionButton(new Rect(18,76,w-16,32), navigation.Haptics ? "Vibration   /   On" : "Vibration   /   Off"))
            navigation.ToggleHaptics();
        GUI.enabled = enabled;
        GUI.matrix = old;
    }

    private void DrawDispatch()
    {
        var monitor = ManagerMonitorUI.Instance;
        if (monitor.FloorView)
        {
            if (ActionButton(new Rect((Screen.width-170)/2f,10,170,36), "Return to dispatch")) monitor.ShowFloor(false);
            return;
        }

        var old = GUI.matrix;
        var color = GUI.color;
        int depth = GUI.depth;
        GUI.depth = -10;
        float height = 412 + 36 * Mathf.CeilToInt(menu.Count / 3f);
        float choicesY = height;
        foreach (var guest in calls)
            if (Live(guest) && guest.ChoiceOpen) height += 44;
        float scale = Mathf.Min(Screen.width / 870f, Screen.height / (choicesY + 120), 1.6f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 824*scale)/2,
            (Screen.height - (choicesY+88)*scale)/2,0), Quaternion.identity, Vector3.one * scale);
        var ink = new Color32(29,40,49,255);
        var paper = new Color32(255,241,210,255);
        var accent = new Color32(250,184,88,255);
        var actor = NetworkPlayerController.Local.GetComponent<PlayerInteract>();
        var button = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
        void Fill(Rect rect, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        bool Click(float x, float y, float w, string label, bool allowed = true)
        {
            var rect = new Rect(x,y,w,32);
            bool enabled = GUI.enabled;
            GUI.enabled = allowed && enabled;
            bool clicked = ActionButton(rect,label,button);
            GUI.enabled = enabled;
            return clicked;
        }
        void Label(float x, float y, string label, Color tint)
        {
            text.normal.textColor = tint;
            text.fontSize = 16;
            GUI.Label(new Rect(x,y,802-x,32),label,text);
        }

        Fill(new Rect(0,0,824,height),ink);
        if(diner) Fill(new Rect(0,0,824,5),Brass);
        var challenge = ChallengeLine(game);
        Label(18,10,challenge.Length > 0 ? challenge : "SERVICE    /    Dispatch" + priority,accent);
        if (Click(500,10,152,"Floor & signals")) monitor.ShowFloor(true);
        if (Click(658,10,148,"Close   [Tab]")) monitor.CloseMonitor();
        Label(18,50,ready + "      " + (route ?? "Waiter empty-handed"),paper);
        if (Click(18,88,180,"Window first")) actor.Send(game,Command.WindowFirst);
        if (Click(204,88,180,"Pass first")) actor.Send(game,Command.PassFirst);
        var booking = ReservationLine(game);
        Label(402,88,booking.Length > 0 ? booking : "Choose the same priority again to clear it.",accent);
        float y = 136;
        if (calls.Count == 0) Label(18,y,"Waiting for the first order at the window.",paper);
        foreach (var c in calls)
        {
            if (!Live(c)) continue;
            Fill(new Rect(18,y,788,34), c == selected ? accent : paper);
            string seat = c.assignedTable ? c.assignedTable.name.Replace("DiningTable_", "T") : "Seating";
            if (c.PartyMember) seat += " Pair";
            string call = c.Relayed.Length > 0 ? c.Relayed.ToString() : c.RepeatRequested ? "Repeat requested" : "No relay";
            string job = c.Posted.Length > 0 ? c.Posted.ToString() : "Unposted";
            string reply = c.Reply == Customer.KitchenReply.Out ? "Out of stock" :
                c.Reply == Customer.KitchenReply.Next ? "Next" : c.Reply == Customer.KitchenReply.Late ? "Late" : "";
            Label(28,y,$"{(c.Priority ? "!" : "")} #{c.Ticket}   {seat}    {c.currentPatience:0}s",ink);
            Label(228,y,call,ink);
            if(diner) DishMark(job,383,y+2,29);
            Label(416,y,job + "   " + reply,ink);
            if (Click(678,y+1,126,c == selected ? "Selected" : "Select")) selected = c;
            y += 40;
        }
        if (Live(selected))
        {
            Label(18,222,$"#{selected.Ticket}    /    Choose a dish to post or repeat its light",accent);
            for (int i = 0; i < menu.Count; i++)
            {
                string dish = menu[i].recipeName;
                bool repeat=selected.Posted.ToString()==dish;
                if (Click(18+264*(i%3),260+36*(i/3),258,repeat?"Relight "+dish:dish))
                {
                    if(repeat) monitor.BroadcastDishSignal(dish,ManagerMonitorUI.RecipeColors[dish]);
                    else actor.Send(selected,Command.Designate,dish);
                }
                if(diner) DishMark(dish,30+264*(i%3),262+36*(i/3),28);
            }
            y = choicesY - 136;
            if (Click(18,y,258,"Prioritize this ticket")) actor.Send(selected,Command.Priority);
            if (Click(282,y,258,"Ask for repeat")) actor.Send(selected,Command.Repeat);
            if (Click(546,y,260,"Clear posting",selected.Posted.Length>0)) actor.Send(selected,Command.Designate);
            void Redirect(Command kind, int x, string label)
            {
                var plate = PlateRoutes.Source(game.Runner,kind);
                var dish = Customer.Plate(plate);
                if (Click(x,y+40,390,label,dish && selected.Posted.ToString()==dish.recipeName &&
                    selected.RoutedPlate != plate.Object.Id)) actor.Send(selected,kind);
            }
            Redirect(Command.RoutePass,18,"Route pass plate here");
            Redirect(Command.RouteHands,416,"Route held plate here");
            Label(18,y+82,"Redirect only a matching dish. The Waiter chooses where to walk.",paper);
        }
        foreach (var guest in calls)
        {
            if (!Live(guest) || !guest.ChoiceOpen) continue;
            bool known = !string.IsNullOrEmpty(guest.Proposal);
            Label(18, choicesY, $"#{guest.Ticket}   Switch to {guest.Proposal}?   {guest.ChoiceSeconds}s   /   No reply keeps order", accent);
            if (Click(480, choicesY, 128, "Keep original", known)) actor.Send(guest, Command.KeepOrder);
            if (Click(614, choicesY, 192, $"Switch   +${Customer.ChangeTip} if served", known))
            {
                selected = guest;
                actor.Send(guest, Command.AcceptChange);
            }
            choicesY += 44;
        }
        GUI.matrix = old;
        GUI.color = color;
        GUI.depth = depth;
    }
}
