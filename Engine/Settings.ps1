param([string]$Action = 'list', [string]$Ids = '')
$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
function Emit([string]$s) { Write-Output ('@@' + $s) }
try { $script:Build = [int](Get-CimInstance Win32_OperatingSystem -ErrorAction Stop).BuildNumber } catch { $script:Build = 0 }
$script:IsWin11 = ($script:Build -ge 22000)
function Get-RegValue {
    param([string]$Path, [string]$Name)
    try { return (Get-ItemProperty -LiteralPath $Path -Name $Name -ErrorAction Stop).$Name } catch { return $null }
}

function Set-RegValue {
    param([string]$Path, [string]$Name, $Value, [string]$Type = 'DWord')
    if (-not (Test-Path -LiteralPath $Path)) { New-Item -Path $Path -Force | Out-Null }
    New-ItemProperty -LiteralPath $Path -Name $Name -Value $Value -PropertyType $Type -Force | Out-Null
}

function Remove-RegValue {
    param([string]$Path, [string]$Name)
    Remove-ItemProperty -LiteralPath $Path -Name $Name -ErrorAction SilentlyContinue
}

function Remove-RegKey {
    param([string]$Path)
    Remove-Item -LiteralPath $Path -Recurse -Force -ErrorAction SilentlyContinue
}

$script:RegAdv    = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
$script:RegSearch = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Search'
$script:RegCDM    = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager'
$script:RegIcons  = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel'
$script:RegSys    = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System'
$script:RegWU     = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate'
$script:RegEdge   = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge'
$script:ClsidMenu = '{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}'

# ------------------------------------------------------------------------------------
# ILOVALAR (UWP) YORDAMCHILARI
# ------------------------------------------------------------------------------------
$script:AppNames = @()

function Update-AppCache {
    $script:AppNames = @(Get-AppxPackage -AllUsers -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name)
}

function Test-AppsPresent {
    param([string[]]$Patterns)
    foreach ($p in $Patterns) {
        if ($script:AppNames | Where-Object { $_ -like $p }) { return $true }
    }
    return $false
}

function Remove-AppsByPattern {
    param([string[]]$Patterns)
    $installed = @(Get-AppxPackage -AllUsers -ErrorAction SilentlyContinue)
    $prov      = @(Get-AppxProvisionedPackage -Online -ErrorAction SilentlyContinue)
    $removed   = 0
    foreach ($p in $Patterns) {
        foreach ($pkg in ($installed | Where-Object { $_.Name -like $p })) {
            try { Remove-AppxPackage -Package $pkg.PackageFullName -AllUsers -ErrorAction Stop; $removed++ } catch { }
        }
        foreach ($pp in ($prov | Where-Object { $_.DisplayName -like $p })) {
            try { Remove-AppxProvisionedPackage -Online -PackageName $pp.PackageName -ErrorAction Stop | Out-Null } catch { }
        }
    }
    return "$removed ta ilova paketi o'chirildi"
}

$script:GameApps = @(
    'Microsoft.MicrosoftSolitaireCollection', 'Microsoft.MicrosoftMahjong', 'Microsoft.MicrosoftJigsaw',
    'Microsoft.MicrosoftMinesweeper', 'Microsoft.MicrosoftTreasureHunt', 'Microsoft.MicrosoftUltimateWordGames',
    'Microsoft.XboxApp', 'Microsoft.GamingApp', 'Microsoft.XboxGameOverlay', 'Microsoft.XboxGamingOverlay',
    'Microsoft.XboxIdentityProvider', 'Microsoft.XboxSpeechToTextOverlay', 'Microsoft.Xbox.TCUI',
    '*CandyCrush*', 'king.com.*', '*BubbleWitch*', '*FarmVille*', '*MarchofEmpires*', '*RoyalRevolt*'
)

$script:JunkApps = @(
    'Microsoft.BingNews', 'Microsoft.BingWeather', 'Microsoft.BingSearch', 'Clipchamp.Clipchamp',
    'Microsoft.Todos', 'MSTeams', 'MicrosoftTeams', 'Microsoft.Copilot', 'Microsoft.MicrosoftOfficeHub',
    'Microsoft.YourPhone', 'Microsoft.WindowsFeedbackHub', 'Microsoft.GetHelp', 'Microsoft.Getstarted',
    'Microsoft.People', 'Microsoft.WindowsMaps', 'Microsoft.ZuneVideo', 'Microsoft.PowerAutomateDesktop',
    'Microsoft.Windows.DevHome', 'Microsoft.OutlookForWindows', 'Microsoft.549981C3F5F10',
    'MicrosoftCorporationII.MicrosoftFamily', 'Microsoft.SkypeApp', 'Microsoft.MixedReality.Portal',
    'Microsoft.3DBuilder', 'Microsoft.Microsoft3DViewer', 'Microsoft.Print3D', 'Microsoft.OneConnect',
    'Microsoft.Wallet', 'SpotifyAB.SpotifyMusic', '*Disney*', '*TikTok*', '*Instagram*', '*Facebook*',
    '*LinkedIn*', '*AmazonPrimeVideo*', '*Netflix*', '*Twitter*'
)

$script:CdmValues = @(
    'ContentDeliveryAllowed', 'FeatureManagementEnabled', 'OemPreInstalledAppsEnabled',
    'PreInstalledAppsEnabled', 'PreInstalledAppsEverEnabled', 'RotatingLockScreenOverlayEnabled',
    'SilentInstalledAppsEnabled', 'SoftLandingEnabled', 'SystemPaneSuggestionsEnabled',
    'SubscribedContentEnabled', 'SubscribedContent-310093Enabled', 'SubscribedContent-338387Enabled',
    'SubscribedContent-338388Enabled', 'SubscribedContent-338389Enabled', 'SubscribedContent-338393Enabled',
    'SubscribedContent-353694Enabled', 'SubscribedContent-353696Enabled', 'SubscribedContent-353698Enabled'
)

# ------------------------------------------------------------------------------------
# WINDOWS UPDATE: O'CHIRISH / YOQISH
# ------------------------------------------------------------------------------------
function Disable-KAWindowsUpdate {
    Set-RegValue "$($script:RegWU)\AU" 'NoAutoUpdate' 1
    foreach ($svc in 'wuauserv', 'UsoSvc') {
        try {
            Set-Service -Name $svc -StartupType Disabled -ErrorAction Stop
            Stop-Service -Name $svc -Force -ErrorAction SilentlyContinue
        } catch { "$svc xizmati o'chirilmadi: $($_.Exception.Message)" }
    }
    try {
        Set-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc' 'Start' 4
    } catch { "WaaSMedicSvc himoyalangan, o'chirilmadi. Katta yangilanishdan keyin Update qayta yoqilishi mumkin." }
    foreach ($tp in '\Microsoft\Windows\UpdateOrchestrator\', '\Microsoft\Windows\WindowsUpdate\') {
        Get-ScheduledTask -TaskPath $tp -ErrorAction SilentlyContinue |
            Disable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null
    }
    "Eslatma: Microsoft Store ilovalari va ba'zi komponentlar o'rnatilmasligi mumkin."
}

function Enable-KAWindowsUpdate {
    Remove-RegValue "$($script:RegWU)\AU" 'NoAutoUpdate'
    Remove-RegValue "$($script:RegWU)\AU" 'AUOptions'
    try { Set-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Services\WaaSMedicSvc' 'Start' 3 } catch { }
    foreach ($svc in 'wuauserv', 'UsoSvc') {
        try { Set-Service -Name $svc -StartupType Manual -ErrorAction Stop } catch { "$svc xizmati sozlanmadi: $($_.Exception.Message)" }
    }
    foreach ($tp in '\Microsoft\Windows\UpdateOrchestrator\', '\Microsoft\Windows\WindowsUpdate\') {
        Get-ScheduledTask -TaskPath $tp -ErrorAction SilentlyContinue |
            Enable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null
    }
    Start-Service -Name wuauserv -ErrorAction SilentlyContinue
    "Windows Update yoqildi."
}

# ------------------------------------------------------------------------------------
# SOZLAMALAR RO'YXATI
# ------------------------------------------------------------------------------------
$script:Settings = @()

function Add-Setting {
    param(
        [int]$Id,
        [string]$Name,
        [scriptblock]$Check,
        [scriptblock]$Apply,
        [scriptblock]$Undo,
        [string]$Warn = '',
        [switch]$Danger,
        [switch]$Win11Only,
        [switch]$NeedsExplorer,
        [switch]$NeedsReboot,
        [switch]$TouchesApps
    )
    $script:Settings += [pscustomobject]@{
        Id            = $Id
        Name          = $Name
        Check         = $Check
        Apply         = $Apply
        Undo          = $Undo
        Warn          = $Warn
        Danger        = [bool]$Danger
        Win11Only     = [bool]$Win11Only
        NeedsExplorer = [bool]$NeedsExplorer
        NeedsReboot   = [bool]$NeedsReboot
        TouchesApps   = [bool]$TouchesApps
    }
}

# 1. Fayl kengaytmalari
Add-Setting -Id 1 -Name "Fayl kengaytmalari ko'rinsin" -NeedsExplorer `
    -Check { (Get-RegValue $script:RegAdv 'HideFileExt') -eq 0 } `
    -Apply { Set-RegValue $script:RegAdv 'HideFileExt' 0 } `
    -Undo  { Set-RegValue $script:RegAdv 'HideFileExt' 1 }

# 2. Explorer This PC
Add-Setting -Id 2 -Name 'Explorer This PC da ochilsin' -NeedsExplorer `
    -Check { (Get-RegValue $script:RegAdv 'LaunchTo') -eq 1 } `
    -Apply { Set-RegValue $script:RegAdv 'LaunchTo' 1 } `
    -Undo  { Remove-RegValue $script:RegAdv 'LaunchTo' }

# 3. Klassik kontekst menyu
Add-Setting -Id 3 -Name 'Klassik kontekst menyu (Win11)' -Win11Only -NeedsExplorer `
    -Check { Test-Path -LiteralPath "HKCU:\Software\Classes\CLSID\$($script:ClsidMenu)\InprocServer32" } `
    -Apply { New-Item -Path "HKCU:\Software\Classes\CLSID\$($script:ClsidMenu)\InprocServer32" -Force -Value '' | Out-Null } `
    -Undo  { Remove-RegKey "HKCU:\Software\Classes\CLSID\$($script:ClsidMenu)" }

# 4. Taskbar tugmalari
Add-Setting -Id 4 -Name "Taskbar: Search yashirin, Task View/Widgets/Chat/Copilot o'chiq" -NeedsExplorer `
    -Check {
        ((Get-RegValue $script:RegSearch 'SearchboxTaskbarMode') -eq 0) -and
        ((Get-RegValue $script:RegAdv 'ShowTaskViewButton') -eq 0)
    } `
    -Apply {
        Set-RegValue $script:RegSearch 'SearchboxTaskbarMode' 0
        Set-RegValue $script:RegAdv 'ShowTaskViewButton' 0
        if ($script:IsWin11) {
            try { Set-RegValue $script:RegAdv 'TaskbarDa' 0 } catch { "Widgets: reestr bloklangan, siyosat orqali o'chiriladi." }
            Set-RegValue 'HKLM:\SOFTWARE\Policies\Microsoft\Dsh' 'AllowNewsAndInterests' 0
            try { Set-RegValue $script:RegAdv 'TaskbarMn' 0 } catch { }
            try { Set-RegValue $script:RegAdv 'ShowCopilotButton' 0 } catch { }
        } else {
            Set-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Feeds' 'ShellFeedsTaskbarViewMode' 2
        }
    } `
    -Undo {
        Remove-RegValue $script:RegSearch 'SearchboxTaskbarMode'
        Set-RegValue $script:RegAdv 'ShowTaskViewButton' 1
        if ($script:IsWin11) {
            try { Set-RegValue $script:RegAdv 'TaskbarDa' 1 } catch { }
            Remove-RegValue 'HKLM:\SOFTWARE\Policies\Microsoft\Dsh' 'AllowNewsAndInterests'
            try { Set-RegValue $script:RegAdv 'TaskbarMn' 1 } catch { }
            try { Set-RegValue $script:RegAdv 'ShowCopilotButton' 1 } catch { }
        } else {
            Set-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Feeds' 'ShellFeedsTaskbarViewMode' 0
        }
    }

# 5. Taskbar tozalash (qaytarish yo'q)
Add-Setting -Id 5 -Name 'Taskbar tozalash (qadalgan ikonkalar)' -NeedsExplorer `
    -Apply {
        $tb = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband'
        Remove-RegValue $tb 'Favorites'
        Remove-RegValue $tb 'FavoritesResolve'
        Remove-Item -Path "$env:APPDATA\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar\*" -Force -ErrorAction SilentlyContinue
    }

# 6. Desktop ikonkalari
Add-Setting -Id 6 -Name 'Desktopda This PC va user papka ikonkasi' -NeedsExplorer `
    -Check {
        ((Get-RegValue $script:RegIcons '{20D04FE0-3AEA-1069-A2D8-08002B30309D}') -eq 0) -and
        ((Get-RegValue $script:RegIcons '{59031a47-3f72-44a7-89c5-5595fe6b30ee}') -eq 0)
    } `
    -Apply {
        Set-RegValue $script:RegIcons '{20D04FE0-3AEA-1069-A2D8-08002B30309D}' 0
        Set-RegValue $script:RegIcons '{59031a47-3f72-44a7-89c5-5595fe6b30ee}' 0
    } `
    -Undo {
        Set-RegValue $script:RegIcons '{20D04FE0-3AEA-1069-A2D8-08002B30309D}' 1
        Set-RegValue $script:RegIcons '{59031a47-3f72-44a7-89c5-5595fe6b30ee}' 1
    }

# 7. Vaqt zonasi (qaytarish yo'q)
Add-Setting -Id 7 -Name 'Vaqt zonasi: Toshkent' `
    -Check { (Get-TimeZone).Id -eq 'West Asia Standard Time' } `
    -Apply { Set-TimeZone -Id 'West Asia Standard Time' }

# 8. Klaviatura tillari (qaytarish yo'q)
Add-Setting -Id 8 -Name 'Klaviatura: EN, RU, UZ' -NeedsReboot `
    -Check {
        $l = Get-WinUserLanguageList
        $ok = $true
        foreach ($tag in 'en-US', 'ru-RU', 'uz-Latn-UZ') {
            if (-not ($l | Where-Object { $_.LanguageTag -eq $tag })) { $ok = $false }
        }
        $ok
    } `
    -Apply {
        $l = Get-WinUserLanguageList
        foreach ($tag in 'en-US', 'ru-RU', 'uz-Latn-UZ') {
            if (-not ($l | Where-Object { $_.LanguageTag -eq $tag })) { $l.Add((New-WinUserLanguage -Language $tag)) }
        }
        Set-WinUserLanguageList -LanguageList $l -Force
        "Tillar qo'shildi. Almashtirish: Alt+Shift yoki Win+Space."
    }

# 9. O'yinlar va Xbox (qaytarish yo'q)
Add-Setting -Id 9 -Name "O'yinlar va Xbox ilovalarini o'chirish" -TouchesApps `
    -Check { -not (Test-AppsPresent $script:GameApps) } `
    -Apply {
        Remove-AppsByPattern $script:GameApps
        # Xbox Game Bar o'chirilgach chiqadigan "ms-gamingoverlay" xatosini oldini oladi
        Set-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\GameDVR' 'AppCaptureEnabled' 0
        Set-RegValue 'HKCU:\System\GameConfigStore' 'GameDVR_Enabled' 0
    }

# 10. OneDrive (qaytarish yo'q)
Add-Setting -Id 10 -Name "OneDrive ni o'chirish" -NeedsExplorer -NeedsReboot `
    -Check {
        ((Get-RegValue 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\OneDrive' 'DisableFileSyncNGSC') -eq 1)
    } `
    -Apply {
        $acc = Get-ChildItem 'HKCU:\Software\Microsoft\OneDrive\Accounts' -ErrorAction SilentlyContinue
        if ($acc) {
        }
        Stop-Process -Name OneDrive -Force -ErrorAction SilentlyContinue
        $un = Get-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\OneDriveSetup.exe' 'UninstallString'
        if ($un) {
            Start-Process -FilePath 'cmd.exe' -ArgumentList "/c $un" -Wait -WindowStyle Hidden
        } else {
            $setup = "$env:SystemRoot\SysWOW64\OneDriveSetup.exe"
            if (-not (Test-Path -LiteralPath $setup)) { $setup = "$env:SystemRoot\System32\OneDriveSetup.exe" }
            if (Test-Path -LiteralPath $setup) { Start-Process -FilePath $setup -ArgumentList '/uninstall' -Wait -WindowStyle Hidden }
        }
        Set-RegValue 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\OneDrive' 'DisableFileSyncNGSC' 1
        Set-RegValue 'HKCU:\Software\Classes\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}' 'System.IsPinnedToNameSpaceTree' 0
        Remove-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' 'OneDrive'
    }

# 11. Reklama va keraksiz ilovalar (qaytarish yo'q)
Add-Setting -Id 11 -Name 'Reklama va keraksiz ilovalar (News, Weather, Teams, Copilot...)' -TouchesApps `
    -Check { -not (Test-AppsPresent $script:JunkApps) } `
    -Apply { Remove-AppsByPattern $script:JunkApps }

# 12. Start va Lock screen reklamalari
Add-Setting -Id 12 -Name 'Start va Lock screen reklamalari' -NeedsExplorer `
    -Check {
        ((Get-RegValue $script:RegCDM 'SubscribedContent-338388Enabled') -eq 0) -and
        ((Get-RegValue $script:RegCDM 'SystemPaneSuggestionsEnabled') -eq 0)
    } `
    -Apply {
        foreach ($n in $script:CdmValues) { Set-RegValue $script:RegCDM $n 0 }
        Set-RegValue $script:RegAdv 'Start_IrisRecommendations' 0
        Set-RegValue $script:RegAdv 'Start_AccountNotifications' 0
        Set-RegValue $script:RegAdv 'ShowSyncProviderNotifications' 0
        Set-RegValue 'HKCU:\Software\Policies\Microsoft\Windows\Explorer' 'DisableSearchBoxSuggestions' 1
        Set-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo' 'Enabled' 0
        Set-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement' 'ScoobeSystemSettingEnabled' 0
    } `
    -Undo {
        foreach ($n in $script:CdmValues) { Remove-RegValue $script:RegCDM $n }
        Remove-RegValue $script:RegAdv 'Start_IrisRecommendations'
        Remove-RegValue $script:RegAdv 'Start_AccountNotifications'
        Remove-RegValue $script:RegAdv 'ShowSyncProviderNotifications'
        Remove-RegValue 'HKCU:\Software\Policies\Microsoft\Windows\Explorer' 'DisableSearchBoxSuggestions'
        Remove-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo' 'Enabled'
        Remove-RegValue 'HKCU:\Software\Microsoft\Windows\CurrentVersion\UserProfileEngagement' 'ScoobeSystemSettingEnabled'
    }

# 13. Edge birinchi ishga tushish
Add-Setting -Id 13 -Name 'Edge: birinchi ishga tushish oynalari' `
    -Check { (Get-RegValue $script:RegEdge 'HideFirstRunExperience') -eq 1 } `
    -Apply {
        Set-RegValue $script:RegEdge 'HideFirstRunExperience' 1
        Set-RegValue $script:RegEdge 'StartupBoostEnabled' 0
        Set-RegValue $script:RegEdge 'BackgroundModeEnabled' 0
        "Edge sozlamalarida 'tashkilot boshqaradi' yozuvi chiqishi mumkin."
    } `
    -Undo {
        Remove-RegValue $script:RegEdge 'HideFirstRunExperience'
        Remove-RegValue $script:RegEdge 'StartupBoostEnabled'
        Remove-RegValue $script:RegEdge 'BackgroundModeEnabled'
    }

# 14. Sticky Keys
Add-Setting -Id 14 -Name 'Sticky Keys oynasi' `
    -Check { (Get-RegValue 'HKCU:\Control Panel\Accessibility\StickyKeys' 'Flags') -eq '506' } `
    -Apply {
        Set-RegValue 'HKCU:\Control Panel\Accessibility\StickyKeys' 'Flags' '506' 'String'
        Set-RegValue 'HKCU:\Control Panel\Accessibility\Keyboard Response' 'Flags' '122' 'String'
        Set-RegValue 'HKCU:\Control Panel\Accessibility\ToggleKeys' 'Flags' '58' 'String'
    } `
    -Undo {
        Set-RegValue 'HKCU:\Control Panel\Accessibility\StickyKeys' 'Flags' '510' 'String'
        Set-RegValue 'HKCU:\Control Panel\Accessibility\Keyboard Response' 'Flags' '126' 'String'
        Set-RegValue 'HKCU:\Control Panel\Accessibility\ToggleKeys' 'Flags' '62' 'String'
    }

# 15. Uzun fayl yo'llari
Add-Setting -Id 15 -Name "Uzun fayl yo'llari (Long Paths)" -NeedsReboot `
    -Check { (Get-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem' 'LongPathsEnabled') -eq 1 } `
    -Apply { Set-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem' 'LongPathsEnabled' 1 } `
    -Undo  { Set-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem' 'LongPathsEnabled' 0 }

# 16. UAC
Add-Setting -Id 16 -Name "UAC: so'rovsiz rejim" `
    -Warn "UAC: dasturlar (zararlilari ham) so'rovsiz administrator huquqi oladi." `
    -Check { (Get-RegValue $script:RegSys 'ConsentPromptBehaviorAdmin') -eq 0 } `
    -Apply {
        Set-RegValue $script:RegSys 'ConsentPromptBehaviorAdmin' 0
        Set-RegValue $script:RegSys 'PromptOnSecureDesktop' 0
        Set-RegValue $script:RegSys 'EnableLUA' 1
    } `
    -Undo {
        Set-RegValue $script:RegSys 'ConsentPromptBehaviorAdmin' 5
        Set-RegValue $script:RegSys 'PromptOnSecureDesktop' 1
        Set-RegValue $script:RegSys 'EnableLUA' 1
    }

# 17. Windows Update: o'chirish
Add-Setting -Id 17 -Name "Windows Update: o'chirish" -Danger `
    -Warn "Windows Update: xavfsizlik yamoqlari ham kelmaydi. Mijozga aytilganmi?" `
    -Check {
        $svc = Get-Service -Name wuauserv -ErrorAction SilentlyContinue
        ($svc -and $svc.StartType -eq 'Disabled') -and ((Get-RegValue "$($script:RegWU)\AU" 'NoAutoUpdate') -eq 1)
    } `
    -Apply { Disable-KAWindowsUpdate } `
    -Undo  { Enable-KAWindowsUpdate }

# 18. Windows Update: yoqish
Add-Setting -Id 18 -Name 'Windows Update: yoqish (qaytarish)' -Danger `
    -Apply { Enable-KAWindowsUpdate }

# 19. Fast Startup va Hibernate
Add-Setting -Id 19 -Name "Fast Startup va Hibernate o'chirish" -Danger `
    -Check { (Get-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' 'HiberbootEnabled') -eq 0 } `
    -Apply {
        Set-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' 'HiberbootEnabled' 0
        & powercfg.exe /h off | Out-Null
    } `
    -Undo {
        & powercfg.exe /h on | Out-Null
        Set-RegValue 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power' 'HiberbootEnabled' 1
    }
function Get-Setting { param([int]$Id) return ($script:Settings | Where-Object { $_.Id -eq $Id } | Select-Object -First 1) }

if ($Action -eq 'list') {
    Update-AppCache
    foreach ($s in $script:Settings) {
        $st = '0'
        if ($s.Win11Only -and -not $script:IsWin11) { $st = 'NA' }
        elseif ($s.Check) { try { if (& $s.Check) { $st = '1' } } catch { $st = '0' } }
        Emit ("{0}|{1}" -f $s.Id, $st)
    }
}
elseif ($Action -eq 'apply' -or $Action -eq 'undo') {
    $needExplorer = $false
    foreach ($tok in ($Ids -split '[,\s]+' | Where-Object { $_ -ne '' })) {
        $s = Get-Setting ([int]$tok)
        if (-not $s) { Emit ("{0}|ERR|topilmadi" -f $tok); continue }
        $block = if ($Action -eq 'apply') { $s.Apply } else { $s.Undo }
        if (-not $block) { Emit ("{0}|ERR|qaytarib bo'lmaydi" -f $s.Id); continue }
        try {
            $out = (& $block 2>&1 | Out-String).Trim()
            $out = ($out -split "[\r\n]+" | Where-Object { $_ -ne '' } | Select-Object -Last 1)
            if ($s.NeedsExplorer) { $needExplorer = $true }
            Emit ("{0}|OK|{1}" -f $s.Id, $out)
        } catch {
            $m = $_.Exception.Message
            if ($m -like 'SKIP:*') { Emit ("{0}|SKIP|{1}" -f $s.Id, $m.Substring(5)) }
            else { Emit ("{0}|ERR|{1}" -f $s.Id, $m) }
        }
    }
    if ($needExplorer) {
        Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 3
        if (-not (Get-Process -Name explorer -ErrorAction SilentlyContinue)) { Start-Process explorer.exe }
    }
}
elseif ($Action -eq 'restorepoint') {
    $key = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore'
    $old = Get-RegValue $key 'SystemRestorePointCreationFrequency'
    try {
        Enable-ComputerRestore -Drive "$env:SystemDrive\" -ErrorAction Stop
        Set-RegValue $key 'SystemRestorePointCreationFrequency' 0
        Checkpoint-Computer -Description 'KA Windows Master' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop
        Emit 'RP|OK|Tiklash nuqtasi yaratildi'
    } catch { Emit ("RP|ERR|{0}" -f $_.Exception.Message) }
    finally {
        if ($null -eq $old) { Remove-RegValue $key 'SystemRestorePointCreationFrequency' } else { Set-RegValue $key 'SystemRestorePointCreationFrequency' $old }
    }
}
