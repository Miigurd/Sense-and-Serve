using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class BlindPractice
    {
        readonly CookTouch stoveHand=new CookTouch();
        PlateSession grabbedBatch;

        void CancelTouch()
        {
            stoveHand.Reset();
            grabbedBatch=null;
        }

        // Called on the host after time and outstanding crew transfers have
        // advanced. A drag may never heat a replacement tray on the same side.
        bool PointStove(double dt)
        {
            if(testing || crewCheck || Modal || helpOpen || hideControls ||
                Key(KeyCode.C) || Key(KeyCode.F2) || Key(KeyCode.Home) ||
                Key(KeyCode.Alpha1) || Key(KeyCode.Alpha2) || Key(KeyCode.Q))
            {
                CancelTouch();
                return false;
            }
            return PointStove(MenuMouse,Clicked,Input.GetMouseButton(0),Input.GetMouseButtonDown(1),
                Input.mouseScrollDelta.y,(float)dt);
        }

        bool PointStove(Vector2 pointer,bool down,bool held,bool right,float wheel,float dt)
        {
            bool near=KitchenFloor.Near(floor.state,1);
            bool wasDragging=stoveHand.Captured;
            if(wasDragging && grabbedBatch!=shift.Burner(stoveHand.Side))
            {
                CancelTouch();
                return true;
            }
            var act=stoveHand.Read(pointer,near,down,held,right,wheel);
            int side=stoveHand.Side;
            if(!wasDragging && stoveHand.Captured) grabbedBatch=shift.Burner(side);
            stoveHand.Animate(pointer,(float)dt,Controls.reducedMotion);
            if(act==StoveAction.None) return wasDragging || stoveHand.Captured;
            if(act==StoveAction.Replay) { sound.ServiceCall(plate); return true; }
            if(act==StoveAction.Home) { PanHome(); return true; }
            if(act==StoveAction.Walk)
            {
                if(floor.Working(station)) floor.Focus(station,false);
                else PanHome();
                CancelTouch();
                return true;
            }
            if(act==StoveAction.Adjust && side!=burner) sound.Signal("Knock",side);
            if(stoveHand.Part!=TouchPart.Inspect) burner=side;
            floor.Recenter(burner);
            if(act==StoveAction.Input || act==StoveAction.Output)
            {
                var op=plate==null?Transfer.None:KitchenHands.Use(new SeatPlate(plate,station),floor.state,station);
                bool input=act==StoveAction.Input;
                bool matches=op==Transfer.Lift?plate.Side==side && (plate.Location==Tray.Input)==input:
                    input?op==(side==0?Transfer.Left:Transfer.Right):op==Transfer.Restore && plate.Side==side;
                if(matches) HandleFood(station,plate.Number,op);
                else sound.Feedback("blocked");
                return true;
            }
            ServiceStove(act);
            return true;
        }
    }
}
