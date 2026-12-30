# Regenerate only when the script changes, using Windows PowerShell 5.1.
param([switch]$PairOnly,[switch]$PlateOnly,[switch]$ServiceOnly,[switch]$CrewOnly)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$folder = New-Item -Force -ItemType Directory (Join-Path $PSScriptRoot '../Game/Assets/Kitchen/Resources/Voice')
$voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
$voice.SelectVoice('Microsoft Zira Desktop')
$voice.Rate = 2
$lines = @{
    pair='Two pans. One low knock for left. Two high knocks for right. Press Enter to hear both orders. You start on the left. T returns to one pan.'
    pairHelp='One selects left. Two selects right. Both cook until turned off. E checks the selected pan. R repeats its order. Backspace flags your last cooking action as a wrong pan. Partners use J or K for left, U or I for right.'
    left='Left. Ticket one.'
    right='Right. Ticket two.'
    empty='Empty.'
    Tapa='Beef tah pah.'
    Tocino='Pork toh see noh.'
    flagged='Wrong pan marked.'
    plateIntro='Ticket one. F one for prep, F two for cook, F three for finish. R repeats the order.'
    panLeft='Left pan.'
    panRight='Right pan.'
    trayReady='At the output.'
    plateHelp='One selects left, two right. E inspects. V raises heat. A lowers it. F flips. Space releases. R repeats. P pauses. Escape exits.'
    meal0='Ticket one. Beef tah pah. One scoop of garlic rice. Soft egg.'
    meal1='Ticket one. Beef tah pah. One scoop of garlic rice. Firm egg.'
    meal2='Ticket one. Beef tah pah. Two scoops of garlic rice. Soft egg.'
    meal3='Ticket one. Beef tah pah. Two scoops of garlic rice. Firm egg.'
    meal4='Ticket one. Pork toh see noh. One scoop of garlic rice. Soft egg.'
    meal5='Ticket one. Pork toh see noh. One scoop of garlic rice. Firm egg.'
    meal6='Ticket one. Pork toh see noh. Two scoops of garlic rice. Soft egg.'
    meal7='Ticket one. Pork toh see noh. Two scoops of garlic rice. Firm egg.'
    prepSays='Prep.'
    repeatPlease='Repeat please.'
    trayLeft='Loaded left.'
    trayRight='Loaded right.'
    readyCrew='All three seats connected. Enter to begin.'
    lostSeat='Seat disconnected. Service paused.'
    crewHelp='Q selects a ticket. R repeats. One and two select pans. E inspects. A and V change heat. F flips. Space releases. Use three through eight to tell Finish, beef, pork, one, two, soft, firm. Nine requests a repeat.'
    ticket='Ticket.'
    shiftEnd='Service closed. N for another shift. Escape returns to the menu.'
    serviceHelp='Q changes tickets. R repeats the selected call. One and two select pans independently. E inspects. F one prep, F two cook, F three finish. P pauses.'
    blocked='Output full.'
    intro='S for five minute service. B for breakfast plate. One pan practice. T for two pans. Enter for an order. Tab switches between solo and teammate practice. H for instructions. One through five preview sounds.'
    solo='Solo. No warnings.'
    partner='Teammate mode. Cook, look away. Your partner watches the pan and presses J for a heads up or K for an urgent warning.'
    help='Enter starts an order or retries. N for a new order. V raises heat. A lowers it. Off stops cooking. F flips. Space serves. R repeats the order. E reads the heat and flip status. P pauses or resumes. Only a teammate can warn you. Escape returns to practice. Q quits from the menu.'
    ready='Heat off. Press V twice for medium.'
    TapaSoft='Beef tah pah. Soft egg.'
    TapaFirm='Beef tah pah. Firm egg.'
    TocinoSoft='Pork toh see noh. Soft egg.'
    TocinoFirm='Pork toh see noh. Firm egg.'
    Off='Heat off.';Low='Low.';Medium='Medium.';High='High.'
    Raw='Cold pan.';Heating='Heating.';FlipReady='Flip point passed.'
    Soft='Soft.';Firm='Firm.';Burning='Burning.';Burnt='Burnt.'
    flipped='Flipped.';unflipped='Not flipped.';again='Already flipped.'
    cold='Heat the pan first.';paused='Paused. P to resume. H for help.'
    resume='Resumed.';score='Score.';flip='Flip.';release='Release.'
    missed='Missed.';early='Early.';late='Late.';exact='On target.'
    retry='Enter to retry. N for another order. R repeats results.'
    demo1='Double pop. Flip now.';demo2='Short bell. Soft egg.'
    demo3='Long bell. Firm egg.';demo4='Crackle. A teammate pressed J for a heads up.';demo5='Low buzz. A teammate pressed K for urgent attention.'
    volume='Voice level.';effects='Stove level.';guide='Pause first for instructions.'
}
0..19 + (20,30,40,50,60,70,80,90,100) | ForEach-Object { $lines["n$_"]="$_" }
0..7 | ForEach-Object { $lines["dish$_"]=$lines["meal$_"].Substring('Ticket one. '.Length) }
$keys = if ($CrewOnly) { 'prepSays','repeatPlease','trayLeft','trayRight','readyCrew','lostSeat','crewHelp' } elseif ($ServiceOnly) { 'intro','ticket','shiftEnd','serviceHelp','blocked','dish0','dish1','dish2','dish3','dish4','dish5','dish6','dish7' } elseif ($PlateOnly) { 'intro','plateIntro','panLeft','panRight','trayReady','plateHelp','meal0','meal1','meal2','meal3','meal4','meal5','meal6','meal7' } elseif ($PairOnly) { 'intro','pair','pairHelp','left','right','empty','Tapa','Tocino','flagged' } else { $lines.Keys }
try {
    foreach($key in $keys){
        $voice.SetOutputToWaveFile((Join-Path $folder.FullName "$key.wav"))
        $voice.Speak($lines[$key])
        $voice.SetOutputToNull()
    }
} finally { $voice.Dispose() }
"Created $($keys.Count) phrases"
