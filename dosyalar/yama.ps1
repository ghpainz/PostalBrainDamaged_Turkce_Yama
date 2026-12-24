param([ValidateSet('kur','kaldir','dogrula')][string]$Islem = 'kur', [string]$OyunYolu = '')
$ErrorActionPreference = 'Stop'
try { [Console]::OutputEncoding = [Text.Encoding]::UTF8 } catch {}
$burasi = Split-Path -Parent $MyInvocation.MyCommand.Path

function Find-Oyun {
    $kokler = @()
    foreach ($k in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam') {
        $p = Get-ItemProperty $k -ErrorAction SilentlyContinue
        if ($p.SteamPath) { $kokler += $p.SteamPath }
        if ($p.InstallPath) { $kokler += $p.InstallPath }
    }
    $hepsi = @($kokler)
    foreach ($k in $kokler) {
        $v = Join-Path $k 'steamapps\libraryfolders.vdf'
        if (Test-Path -LiteralPath $v) {
            foreach ($m in [regex]::Matches((Get-Content -LiteralPath $v -Raw -Encoding UTF8), '"path"\s+"([^"]+)"')) { $hepsi += $m.Groups[1].Value.Replace('\\', '\') }
        }
    }
    foreach ($k in $hepsi) {
        $o = Join-Path $k 'steamapps\common\POSTAL Brain Damaged'
        if (Test-Path -LiteralPath (Join-Path $o 'POSTAL Brain Damaged_Data\resources.assets')) { return $o }
    }
    return $null
}

try {
    Write-Host ''
    Write-Host '  POSTAL: Brain Damaged - Türkçe Yama' -ForegroundColor Yellow
    Write-Host ''
    if (-not $OyunYolu) { $OyunYolu = Find-Oyun }
    while (-not $OyunYolu -or -not (Test-Path -LiteralPath (Join-Path $OyunYolu 'POSTAL Brain Damaged_Data'))) {
        $OyunYolu = (Read-Host 'Oyun bulunamadı. Oyun klasörünün tam yolunu yapıştır').Trim('"', ' ')
    }
    Write-Host "Oyun: $OyunYolu"
    if (Get-Process -Name 'POSTAL Brain Damaged' -ErrorAction SilentlyContinue) { throw 'Oyun açık. Önce oyunu kapat, sonra tekrar dene.' }

    Add-Type -TypeDefinition (Get-Content -LiteralPath (Join-Path $burasi 'Yama.cs') -Raw -Encoding UTF8) -Language CSharp
    $veri = Join-Path (Resolve-Path -LiteralPath $OyunYolu).ProviderPath 'POSTAL Brain Damaged_Data'
    $yama = Join-Path $burasi 'turkce.yama'

    if ($Islem -eq 'kur') {
        [PbdYama]::Kur($veri, $yama)
        Write-Host ''
        Write-Host 'KURULUM TAMAM! Oyun artık Türkçe açılır.' -ForegroundColor Green
        Write-Host 'Oyunda daha önce başka bir dil seçtiysen dil ayarından Türkçe yap.'
    }
    elseif ($Islem -eq 'dogrula') {
        if ([PbdYama]::Dogrula($veri, $yama, $true)) { Write-Host 'Yama eksiksiz kurulu.' -ForegroundColor Green } else { throw 'Yama kurulu değil ya da dosyalar değişmiş.' }
    }
    else {
        [PbdYama]::Kaldir($veri, $yama)
        Write-Host ''
        Write-Host 'KALDIRMA TAMAM.' -ForegroundColor Green
    }
    exit 0
}
catch {
    $h = $_.Exception; while ($h.InnerException) { $h = $h.InnerException }
    Write-Host ''
    Write-Host "HATA: $($h.Message)" -ForegroundColor Red
    exit 1
}
