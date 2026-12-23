# EnglishPartner 离线 TTS 发声脚本：由主程序调用，读取英文文本并用系统语音朗读。
# 用法：powershell -NoProfile -ExecutionPolicy Bypass -File speak.ps1 -Text "Hello"
param(
    [Parameter(Mandatory = $true)]
    [string]$Text,

    [int]$Rate = -1
)

$ErrorActionPreference = 'Stop'
try {
    Add-Type -AssemblyName System.Speech
    $synth = New-Object System.Speech.Synthesis.SpeechSynthesizer

    # 优先英文语音（应用内容是英文），没有则用默认语音
    $english = $synth.GetInstalledVoices() | Where-Object {
        $_.Enabled -and $_.VoiceInfo.Culture.Name -like 'en*'
    } | Select-Object -First 1
    if ($english) { $synth.SelectVoice($english.VoiceInfo.Name) }

    $synth.Rate = $Rate
    $synth.Speak($Text)
    $synth.Dispose()
    exit 0
}
catch {
    exit 1
}
