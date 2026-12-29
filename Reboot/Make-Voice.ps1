# Regenerate only when the script changes, using Windows PowerShell 5.1.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Speech
$folder = New-Item -Force -ItemType Directory (Join-Path $PSScriptRoot '../Game/Assets/Kitchen/Resources/Voice')
$voice = New-Object System.Speech.Synthesis.SpeechSynthesizer
$voice.SelectVoice('Microsoft Zira Desktop')
$voice.Rate = 2
$lines = @{
    intro='One pan practice. Enter for an order. Tab switches between solo and teammate practice. H for instructions. One through five preview sounds.'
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
try {
    foreach($key in $lines.Keys){
        $voice.SetOutputToWaveFile((Join-Path $folder.FullName "$key.wav"))
        $voice.Speak($lines[$key])
        $voice.SetOutputToNull()
    }
} finally { $voice.Dispose() }
"Created $($lines.Count) phrases"
