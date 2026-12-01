<#
  Hosting and joining friends' games. Called by Play.cmd:
    invite.ps1 -HostGame -Port 2595 -Name "Shardwalker"   opens the port on the router (UPnP, if it allows it) and shows
                                                   the join codes (copied to the clipboard)
    invite.ps1 -JoinGame -Port 2595 -Name "Shardwalker"   asks for a friend's join code; prints "address port" for Play.cmd
                                                   (nothing if cancelled)
  A join code is the host's address and port and the world's join key, e.g. 81.2.69.160:2595#K7M2QX4P. The key
  (host-key.txt, made by Play.cmd) keeps everyone without the code out. Joining with a key prints
  "address port account password": the account is this install's own (made once, join-account.txt), the password is
  "key|this install's secret".
#>
param(
    [switch]$HostGame,
    [switch]$JoinGame,
    [int]$Port = 2595,
    [string]$Name = "the game"
)

$ErrorActionPreference = "SilentlyContinue"
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName Microsoft.VisualBasic

function LanAddress {
    $ip = Get-NetIPAddress -AddressFamily IPv4 |
        Where-Object { $_.IPAddress -notlike "169.254*" -and $_.IPAddress -ne "127.0.0.1" -and
                       $_.InterfaceAlias -notmatch "vEthernet|Loopback|VirtualBox|VMware|WSL" } |
        Sort-Object { $_.PrefixOrigin -ne "Dhcp" } | Select-Object -First 1
    return $ip.IPAddress
}

if ($HostGame) {
    $lan = LanAddress

    # Ask the router to forward the port to this computer (UPnP). Many home routers allow it; some don't.
    $upnp = $false
    $routerOutside = $null
    try {
        $nat = New-Object -ComObject HNetCfg.NATUPnP
        $maps = $nat.StaticPortMappingCollection
        if ($maps -and $lan) {
            try { $maps.Remove($Port, "TCP") | Out-Null } catch {}
            $map = $maps.Add($Port, "TCP", $Port, $lan, $true, $Name)
            $upnp = $true
            try { $routerOutside = $map.ExternalIPAddress } catch {}
        }
    } catch {}

    # This computer's internet address, as the outside world sees it.
    $public = $null
    try { $public = (Invoke-RestMethod -Uri "https://api.ipify.org" -TimeoutSec 6).ToString().Trim() } catch {}

    $keyFile = Join-Path $PSScriptRoot "host-key.txt"
    $key = if (Test-Path $keyFile) { "#" + (Get-Content $keyFile -Raw).Trim() } else { "" }

    $lines = @()
    if ($public) {
        $code = "${public}:$Port$key"
        Set-Clipboard -Value $code
        $lines += "Join code for friends:   $code"
        $lines += "(copied to your clipboard: paste it to your friends)"
    }
    if ($lan) {
        $lines += ""
        $lines += "Friends on the same network (same house) use:   ${lan}:$Port$key"
        if (-not $public) { Set-Clipboard -Value "${lan}:$Port$key" }
    }
    $lines += ""
    $lines += "Only people with the code can get in, so share it only with friends."
    $lines += "To shut everyone out who has it, delete host-key.txt in the game folder and host again (new code)."
    $lines += ""
    if ($upnp) {
        $lines += "Your router was asked to let friends in (UPnP)."
    } else {
        $lines += "Your router didn't open the way in by itself. For friends over the internet, forward port"
        $lines += "$Port (TCP) to this computer ($lan) in your router's settings, or all use a free VPN like Tailscale."
    }

    # Shared internet address (CGNAT): the router's outside address isn't the one the internet sees, so nobody
    # outside can reach this computer whatever the router does.
    $shared = $false
    if ($routerOutside -and $public -and $routerOutside -ne $public) {
        $o = $routerOutside.Split(".") | ForEach-Object { [int]$_ }
        $shared = ($o[0] -eq 100 -and $o[1] -ge 64 -and $o[1] -le 127) -or $o[0] -eq 10 -or
                  ($o[0] -eq 172 -and $o[1] -ge 16 -and $o[1] -le 31) -or ($o[0] -eq 192 -and $o[1] -eq 168)
    }

    $lines += ""
    $lines += "If Windows asks whether to allow the game through the firewall, choose Allow."
    $lines += "Friends: install $Name, then use 'Join a friend's game' and paste the code."
    $lines += "Your world stays open while you play; it closes a couple of minutes after you leave."

    # Can friends actually get in? Ask an outside service to try the port (over IPv4, which the world uses).
    function Test-Reachable {
        try {
            $req = [System.Net.HttpWebRequest]::Create("https://ifconfig.co/port/$Port")
            $req.Accept = "application/json"
            $req.Timeout = 15000
            $req.ServicePoint.BindIPEndPointDelegate = {
                param($sp, $remote, $retry)
                if ($remote.AddressFamily -ne "InterNetwork") { throw "IPv4 only" }
                New-Object System.Net.IPEndPoint ([System.Net.IPAddress]::Any), 0
            }
            $resp = $req.GetResponse()
            $json = (New-Object IO.StreamReader $resp.GetResponseStream()).ReadToEnd() | ConvertFrom-Json
            $resp.Close()
            return [bool]$json.reachable
        } catch {
            return $null
        }
    }

    while ($true) {
        $reach = Test-Reachable
        if ($reach -eq $false) {
            Start-Sleep -Seconds 4   # a router can take a moment to open the port: one more try
            $reach = Test-Reachable
        }

        $status = @()
        if ($reach -eq $true) {
            $status += "CHECKED: friends can reach your world over the internet."
        } elseif ($reach -eq $false) {
            $status += "CHECKED: friends CAN'T reach your world over the internet yet."
            if ($shared) {
                $status += "Your internet provider shares one address between many homes (CGNAT), so nobody outside"
                $status += "can connect to you. Friends in your house still can; for others, all use a free VPN like Tailscale."
            } else {
                $status += "Usually: Windows asked about the firewall and wasn't allowed (allow it, then check again),"
                $status += "or the router needs port $Port (TCP) forwarded to this computer ($lan)."
            }
        } else {
            $status += "(Couldn't check from here whether friends can reach you.)"
        }

        $text = (($status + "" + $lines) -join "`r`n")
        if ($reach -ne $false) {
            [System.Windows.Forms.MessageBox]::Show($text, "$Name - hosting for friends") | Out-Null
            break
        }

        $answer = [System.Windows.Forms.MessageBox]::Show($text + "`r`n`r`nCheck again now?", "$Name - hosting for friends",
            [System.Windows.Forms.MessageBoxButtons]::YesNo)
        if ($answer -ne [System.Windows.Forms.DialogResult]::Yes) { break }
    }
    exit 0
}

if ($JoinGame) {
    $last = Join-Path $PSScriptRoot "last-join.txt"
    $default = if (Test-Path $last) { (Get-Content $last -Raw).Trim() } else { "" }
    $code = [Microsoft.VisualBasic.Interaction]::InputBox(
        "Paste the join code your friend sent you (like 81.2.69.160:2595#K7M2QX4P):", "$Name - join a friend's game", $default)
    $code = ($code -replace "\s", "")
    if (-not $code) { exit 1 }

    $joinKey = ""
    if ($code -match "^(.+)#([A-Za-z0-9]{4,16})$") { $code = $Matches[1]; $joinKey = $Matches[2].ToUpperInvariant() }
    $hostPart = $code; $portPart = $Port
    if ($code -match "^\[?([^\]]+?)\]?:(\d{2,5})$") { $hostPart = $Matches[1]; $portPart = [int]$Matches[2] }
    if ($hostPart -notmatch "^[A-Za-z0-9\.\-]+$") {
        [System.Windows.Forms.MessageBox]::Show("That doesn't look like a join code. It should look like 81.2.69.160:2595#K7M2QX4P.", $Name) | Out-Null
        exit 1
    }
    if ($joinKey) { $code = "$code#$joinKey" }

    Set-Content -Path $last -Value $code

    # Which of your characters comes along? (Their travel copies are kept by the game in ClassicUO\Data\Travel.)
    $travel = Join-Path $PSScriptRoot "ClassicUO\Data\Travel"
    $chars = @()
    if (Test-Path $travel) {
        foreach ($f in Get-ChildItem $travel -Filter "*.json") {
            try {
                $j = Get-Content $f.FullName -Raw | ConvertFrom-Json
                $chars += [pscustomobject]@{ Id = $j.id; Label = "$($j.name)   (saved $($f.LastWriteTime.ToString('g')))"; When = $f.LastWriteTime }
            } catch {}
        }
    }
    Remove-Item (Join-Path $travel "selected.txt") -ErrorAction SilentlyContinue

    if ($chars.Count -gt 0) {
        $chars = @($chars | Sort-Object When -Descending)
        $form = New-Object System.Windows.Forms.Form
        $form.Text = "$Name - who are you bringing?"
        $form.Size = New-Object System.Drawing.Size(460, 330)
        $form.StartPosition = "CenterScreen"
        $form.FormBorderStyle = "FixedDialog"
        $form.MaximizeBox = $false
        $label = New-Object System.Windows.Forms.Label
        $label.Text = "Bring one of your characters (with their skills, gear, story and companions), or make a new one in your friend's world. Then make a NEW character there; your traveller takes its place."
        $label.SetBounds(12, 10, 420, 50)
        $form.Controls.Add($label)
        $list = New-Object System.Windows.Forms.ListBox
        $list.SetBounds(12, 64, 420, 170)
        [void]$list.Items.Add("A new character (start fresh in their world)")
        foreach ($c in $chars) { [void]$list.Items.Add($c.Label) }
        $list.SelectedIndex = 1
        $form.Controls.Add($list)
        $ok = New-Object System.Windows.Forms.Button
        $ok.Text = "Join"
        $ok.SetBounds(332, 244, 100, 30)
        $ok.DialogResult = [System.Windows.Forms.DialogResult]::OK
        $form.AcceptButton = $ok
        $form.Controls.Add($ok)
        if ($form.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { exit 1 }
        if ($list.SelectedIndex -gt 0) {
            Set-Content -Path (Join-Path $travel "selected.txt") -Value $chars[$list.SelectedIndex - 1].Id
        }
    }

    if (-not $joinKey) {
        Write-Output "$hostPart $portPart"   # an old-style code: log in by hand
        exit 0
    }

    # This install's own login for friends' worlds: made once, the same for every world it joins.
    $acctFile = Join-Path $PSScriptRoot "join-account.txt"
    if (-not (Test-Path $acctFile)) {
        $abc = "abcdefghjkmnpqrstuvwxyz23456789".ToCharArray()
        function RandomText([int]$n) {
            $b = New-Object byte[] $n
            [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b)
            -join ($b | ForEach-Object { $abc[$_ % $abc.Length] })
        }
        $who = ($env:USERNAME -replace "[^A-Za-z0-9]", "")
        if ($who.Length -gt 12) { $who = $who.Substring(0, 12) }
        if (-not $who) { $who = "friend" }
        Set-Content -Path $acctFile -Value @("$who-$(RandomText 4)", (RandomText 16))
    }
    $acct = @(Get-Content $acctFile)
    Write-Output "$hostPart $portPart $($acct[0]) $joinKey|$($acct[1])"
    exit 0
}
