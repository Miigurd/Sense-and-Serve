using UnityEngine;

namespace Kitchen.Cooking
{
    public sealed partial class TicketInk
    {
        void Key(float x,float y,int w,string value)
        {
            Box(x,y-16,w,32,Sun);
            Text(x+w/2,y,value,Ink,label,true);
        }

        void Mark(int i,float x,float y,int color)
        {
            if(i==1) { Box(x,y,20,20,color); return; }
            for(int row=0;row<20;row++)
            {
                float dx=Mathf.Round(Mathf.Sqrt(100-(row-9.5f)*(row-9.5f)));
                Box(x+10-dx,y+row,2*dx,1,color);
            }
        }

        void Ticket(int i)
        {
            int x=60+i*256;
            bool selected=i==Slot;
            int fg=selected?Ink:Cream;
            if(selected)
            {
                Box(x,538,248,56,Sun);
                Box(x+3,541,242,50,Ink);
            }
            Box(x+6,544,236,44,selected?Paper:Navy);
            Mark(i,x+16,556,fg);
            Text(x+44,566,i==0?"07":"08",fg,label);
            Text(x+88,566,i==0?(sent?"Sent":"Plating"):(choice==0?"Prep":"Cutting"),fg);
            Text(x+164,566,i==0?(sent?"--:--":"00:42"):"01:16",selected?Ink:Sun,label);
        }

        void Rail()
        {
            Box(44,488,536,124,Ink);
            Text(60,514,"Tickets",Cream,label);
            Key(424,514,36,"Q");
            Text(472,514,"Switch",Mist);
            Ticket(0); Ticket(1);
        }

        void Header()
        {
            bool prep=Seat==Station.Prep;
            Box(44,28,408,96,Ink);
            Box(44,28,8,96,prep?Coral:Mint);
            Text(68,56,prep?"Prep":"Finish",Cream,label);
            Text(316,56,Slot==0?"Ticket 07":"Ticket 08",Sun,label);
            Box(68,78,360,2,Navy);
            Text(68,100,prep?"Finish gestures":"Cook says",Mint);
            Text(228,100,Message==""?"No message":Message,Message==""?Mist:Cream);
        }

        void Placement()
        {
            Box(604,28,432,112,Ink);
            Text(620,56,"Placement",Sun,label);
            Text(888,56,Slot==0?"Plate 07":"Plate 08",Cream,label);
            for(int i=0;i<3;i++)
            {
                int x=620+136*i;
                Box(x,80,128,44,Pine);
                Text(x+12,102,i==0?"L":i==1?"C":"R",Mint);
                Text(x+40,102,i==0?LeftZone:i==1?"Main":RightZone,Cream,label);
            }
        }

        void Action(string heading,string key,string action)
        {
            Box(604,488,432,124,Ink);
            Text(620,516,heading,Mint);
            Box(620,538,400,2,Navy);
            if(controls!=null && key.Length==1 && key[0]>='A' && key[0]<='Z')
                key=Shortcut(KeyCode.A+(key[0]-'A'));
            int w=key.Length==1?40:key.Length<=5?80:136;
            Key(620,568,w,key);
            Text(636+w,568,action,Cream,label);
        }
        void NextAction()
        {
            if(Seat==Station.Prep)
            {
                if(Slot==0) Action(sent?"Plate sent":"At Finish","Q","Go to ticket 08");
                else if(choice==0)
                {
                    Box(604,488,432,124,Ink);
                    Text(620,516,"Choose a main",Mint);
                    Box(620,538,400,2,Navy);
                    Key(620,568,40,"1"); Text(676,568,"Tapa",Cream,label);
                    Key(812,568,40,"2"); Text(868,568,"Tocino",Cream,label);
                }
                else Action(choice==1?"Tapa selected":"Tocino selected","Backspace","Choose again");
            }
            else if(Slot==1)
            {
                if(rice<2) Action("Rice on plate   "+rice,"V","Add rice");
                else Action("Rice on plate   2","A","Remove rice");
            }
            else if(sent) Action("Plate sent","Backspace","Reset preview");
            else if(Confirming) Action("Backspace to cancel","Enter","Send plate 07");
            else Action("Ready at the pass","Enter","Check plate 07");
        }

        void Orientation()
        {
            Box(0,0,1080,640,Ink);
            Text(68,72,"Cook",Sun,label);
            Text(208,72,Slot==0?"Ticket 07":"Ticket 08",Cream,label);
            Box(68,104,944,4,Blue);
            Box(68,112,944,2,Blue);
            Text(68,240,Side==0?"Left pan":"Right pan",Cream,title);
            Key(68,320,40,"1"); Text(124,320,"Left",Mint,label);
            Key(240,320,40,"2"); Text(296,320,"Right",Mint,label);
            Key(440,320,40,"E"); Text(496,320,"Inspect",Mint,label);
            Key(68,404,40,"R"); Text(124,404,"Repeat call",Cream,label);
            Key(328,404,40,"Q"); Text(384,404,"Switch ticket",Cream,label);
            Text(68,564,"H   Hide controls       Tab   Role       /   Help",Mist);
        }

        void Layout()
        {
            if(live!=null) { LiveLayout(); return; }
            if(Seat==Station.Cook) Orientation();
            else
            {
                Header();
                Box(468,28,120,80,Ink);
                Text(528,52,"Tab   Role",Cream,body,true);
                Text(528,84,"/   Help",Mist,body,true);
                if(Seat==Station.Finish) Placement();
                Rail();
                NextAction();
            }
            if(help)
            {
                Box(160,172,760,280,Ink);
                Box(160,172,760,4,Sun);
                Text(184,212,"Interface preview",Sun,label);
                Text(184,256,"Tab    Change role       Q    Switch ticket       H    Hide interface",Cream);
                Text(184,292,"Cook sends a word. Finish holds Shift to gesture to Prep.",Mint);
                Text(184,328,"3 Tapa     4 Tocino     5 One     6 Two     7 Soft     8 Firm     9 Repeat     0 Clear",Cream);
                Text(184,364,"Finish     M    Mirror placement       T    Change actual main",Mint);
                Text(184,412,"/    Close help       I    Art views       Esc    Exit",Sun);
            }
        }
    }
}
