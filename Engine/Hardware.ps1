param([string]$Action = 'check', [string]$Path = '')
$ErrorActionPreference = 'Continue'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
function Emit([string]$k, [string]$st, [string]$t, [string]$d) { Write-Output ('@@{0}|{1}|{2}|{3}' -f $k, $st, $t, ($d -replace '[\r\n|]+', ' ')) }

if ($Action -eq 'check') {
    try {
        $c = Get-CimInstance Win32_Processor | Select-Object -First 1
        $ram = [math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB)
        $st = 'OK'; if ($ram -lt 4) { $st = 'WARN' }
        Emit 'cpu' $st 'Protsessor va xotira' ("{0}, {1} GB" -f $c.Name.Trim(), $ram)
    } catch { Emit 'cpu' 'INFO' 'Protsessor va xotira' 'aniqlanmadi' }

    try {
        $gpu = @(Get-CimInstance Win32_VideoController)
        $names = ($gpu | ForEach-Object { $_.Name }) -join ', '
        if ($gpu | Where-Object { $_.Name -match 'Basic Display|Basic Render' }) { Emit 'gpu' 'ERR' 'Video karta' ("Drayver kerak: {0}" -f $names) }
        elseif ($gpu.Count -eq 0) { Emit 'gpu' 'WARN' 'Video karta' 'topilmadi' }
        else { Emit 'gpu' 'OK' 'Video karta' $names }
    } catch { Emit 'gpu' 'INFO' 'Video karta' 'aniqlanmadi' }

    try {
        $bad = @(Get-CimInstance Win32_PnPEntity | Where-Object { $_.ConfigManagerErrorCode -and @(0, 22, 24, 45) -notcontains $_.ConfigManagerErrorCode })
        if ($bad.Count -gt 0) {
            $n = ($bad | Select-Object -First 3 | ForEach-Object { $_.Name }) -join '; '
            Emit 'pnp' 'ERR' 'Qurilmalar menejeri' ("{0} ta qurilmada xato: {1}" -f $bad.Count, $n)
        } else { Emit 'pnp' 'OK' 'Qurilmalar menejeri' 'Xatolar yoq' }
    } catch { Emit 'pnp' 'INFO' 'Qurilmalar menejeri' 'aniqlanmadi' }

    try {
        $d = Get-CimInstance Win32_LogicalDisk -Filter "DeviceID='$($env:SystemDrive)'"
        $free = [math]::Round($d.FreeSpace / 1GB); $tot = [math]::Round($d.Size / 1GB)
        $health = 'Healthy'; $media = ''
        try { $pd = Get-PhysicalDisk | Select-Object -First 1; $health = [string]$pd.HealthStatus; $media = [string]$pd.MediaType } catch { }
        $st = 'OK'
        if ($health -ne 'Healthy') { $st = 'ERR' } elseif (($d.FreeSpace / $d.Size) -lt 0.15) { $st = 'WARN' }
        Emit 'disk' $st 'Disk' ("{0} {1} GB, bosh {2} GB, holat: {3}" -f $media, $tot, $free, $health)
    } catch { Emit 'disk' 'INFO' 'Disk' 'aniqlanmadi' }

    try {
        $ad = @(Get-NetAdapter -Physical -ErrorAction SilentlyContinue)
        $ping = $false
        try { $ping = ((New-Object System.Net.NetworkInformation.Ping).Send('8.8.8.8', 2500).Status -eq 'Success') } catch { }
        if ($ad.Count -eq 0) { Emit 'net' 'ERR' 'Tarmoq' "Wi-Fi/LAN adapter topilmadi, drayver kerak" }
        elseif ($ping) { Emit 'net' 'OK' 'Tarmoq' ("{0} ta adapter, internet bor" -f $ad.Count) }
        else { Emit 'net' 'WARN' 'Tarmoq' ("{0} ta adapter, internet yoq" -f $ad.Count) }
    } catch { Emit 'net' 'INFO' 'Tarmoq' 'aniqlanmadi' }

    try {
        $bat = Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue
        if (-not $bat) { Emit 'bat' 'INFO' 'Batareya' "Batareya yoq (stol kompyuteri)" }
        else {
            $full = (Get-CimInstance -Namespace root\wmi -ClassName BatteryFullChargedCapacity -ErrorAction Stop | Select-Object -First 1).FullChargedCapacity
            $des = (Get-CimInstance -Namespace root\wmi -ClassName BatteryStaticData -ErrorAction Stop | Select-Object -First 1).DesignedCapacity
            if ($des -gt 0) {
                $wear = [math]::Round(100 - ($full * 100 / $des))
                $st = 'OK'; if ($wear -ge 30) { $st = 'WARN' }
                Emit 'bat' $st 'Batareya' ("Yeyilish {0}%" -f $wear)
            } else { Emit 'bat' 'INFO' 'Batareya' 'sigim aniqlanmadi' }
        }
    } catch { Emit 'bat' 'INFO' 'Batareya' 'sigim aniqlanmadi' }

    try {
        $snd = @(Get-CimInstance Win32_SoundDevice)
        if ($snd.Count -eq 0) { Emit 'snd' 'WARN' 'Tovush' 'Audio qurilma topilmadi' }
        else { Emit 'snd' 'OK' 'Tovush' (($snd | ForEach-Object { $_.Name }) -join ', ') }
    } catch { Emit 'snd' 'INFO' 'Tovush' 'aniqlanmadi' }

    try {
        $cam = @(Get-PnpDevice -Class Camera, Image -Status OK -ErrorAction SilentlyContinue)
        if ($cam.Count -gt 0) { Emit 'cam' 'OK' 'Kamera' $cam[0].FriendlyName }
        else { Emit 'cam' 'INFO' 'Kamera' 'Topilmadi (stol kompyuterida normal)' }
    } catch { Emit 'cam' 'INFO' 'Kamera' 'aniqlanmadi' }

    try {
        $lic = Get-CimInstance SoftwareLicensingProduct -Filter "ApplicationID='55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL" | Select-Object -First 1
        if ($lic -and $lic.LicenseStatus -eq 1) { Emit 'act' 'OK' 'Windows faollashtirish' 'Faollashtirilgan' }
        else { Emit 'act' 'WARN' 'Windows faollashtirish' 'Faollashtirilmagan' }
    } catch { Emit 'act' 'INFO' 'Windows faollashtirish' 'aniqlanmadi' }
}
elseif ($Action -eq 'wudrivers') {
    $svc = Get-Service -Name wuauserv -ErrorAction SilentlyContinue
    if (-not $svc) { Emit 'wu' 'ERR' 'Windows Update' 'xizmat topilmadi'; return }
    if ($svc.StartType -eq 'Disabled') { Emit 'wu' 'ERR' 'Windows Update' "xizmat ochirilgan. Avval Sozlamalar > Tizim bolimida Update ni yoqing"; return }
    $online = $false
    try { $online = ((New-Object System.Net.NetworkInformation.Ping).Send('8.8.8.8', 2500).Status -eq 'Success') } catch { }
    if (-not $online) { Emit 'wu' 'ERR' 'Windows Update' "internet yoq. Offline drayverlardan foydalaning"; return }
    Start-Service -Name wuauserv -ErrorAction SilentlyContinue
    try {
        Emit 'wu' 'INFO' 'Qidirilmoqda' 'bir necha daqiqa olishi mumkin'
        $session = New-Object -ComObject Microsoft.Update.Session
        $found = $session.CreateUpdateSearcher().Search("IsInstalled=0 and Type='Driver'")
        $updates = $found.Updates
        if ($updates.Count -eq 0) { Emit 'wu' 'OK' 'Windows Update' 'Yangi drayver topilmadi'; return }
        $coll = New-Object -ComObject Microsoft.Update.UpdateColl
        for ($i = 0; $i -lt $updates.Count; $i++) {
            $u = $updates.Item($i)
            if (-not $u.EulaAccepted) { $u.AcceptEula() }
            [void]$coll.Add($u)
            Emit 'wu' 'INFO' 'Topildi' $u.Title
        }
        $dl = $session.CreateUpdateDownloader(); $dl.Updates = $coll; [void]$dl.Download()
        $ready = New-Object -ComObject Microsoft.Update.UpdateColl
        for ($i = 0; $i -lt $coll.Count; $i++) { if ($coll.Item($i).IsDownloaded) { [void]$ready.Add($coll.Item($i)) } }
        if ($ready.Count -eq 0) { Emit 'wu' 'ERR' 'Windows Update' 'hech narsa yuklanmadi'; return }
        $inst = $session.CreateUpdateInstaller(); $inst.Updates = $ready
        $res = $inst.Install()
        $msg = "{0} ta drayver ornatildi" -f $ready.Count
        if ($res.RebootRequired) { $msg += ". Kompyuterni qayta yoqing" }
        Emit 'wu' 'OK' 'Windows Update' $msg
    } catch { Emit 'wu' 'ERR' 'Windows Update' $_.Exception.Message }
}
elseif ($Action -eq 'offline') {
    if (-not (Test-Path -LiteralPath $Path)) { Emit 'off' 'ERR' 'Offline drayverlar' ("Papka topilmadi: {0}" -f $Path); return }
    $infs = @(Get-ChildItem -LiteralPath $Path -Filter *.inf -Recurse -ErrorAction SilentlyContinue)
    $other = @(Get-ChildItem -LiteralPath $Path -File -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.Extension -in '.exe', '.msi', '.zip' })
    if ($infs.Count -eq 0) {
        $m = 'inf fayl topilmadi.'
        if ($other.Count -gt 0) { $m += ' exe/msi/zip fayllar bor, ularni qolda ornating yoki zipni oching.' }
        Emit 'off' 'WARN' 'Offline drayverlar' $m; return
    }
    & pnputil.exe /add-driver (Join-Path $Path '*.inf') /subdirs /install | Out-Null
    Emit 'off' 'OK' 'Offline drayverlar' ("{0} ta inf fayl qayta ishlandi" -f $infs.Count)
}
