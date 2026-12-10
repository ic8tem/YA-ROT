#!/usr/bin/env python3
# YA-ROT - descrizioni per i gestori di pacchetti: Windows (winget, Scoop, Chocolatey), Mac (Homebrew, dalla 1.10.3); Flathub in packaging/flathub, generate a ogni Release dal workflow.
# Uso: genera.py <versione> <cartella dist con i file della Release> <cartella di uscita>
# L'invio ai registri (winget-pkgs, Scoop bucket, community.chocolatey.org) NON e' automatico: lo decide IC8TEM.
import hashlib, json, os, sys
ver, dist, out = sys.argv[1], sys.argv[2], sys.argv[3]
R = 'https://github.com/ic8tem/YA-ROT/releases/download/v%s/' % ver
def sha(n): return hashlib.sha256(open(os.path.join(dist, n), 'rb').read()).hexdigest().upper()
setup = {a: 'YA-ROT-%s-windows-%s-setup.exe' % (ver, a) for a in ('x64', 'x86', 'arm64')}   # nomi dalla 1.3.1
zipw = {a: 'YA-ROT-%s-windows-%s-portatile.zip' % (ver, a) for a in ('x64', 'x86', 'arm64')}
os.makedirs(out, exist_ok=True)
desc_en = 'Antenna rotator control with azimuthal map, Moon, Sun, satellites, radio sources, AirScout and FT8 integration. By Costantino Cerrotta IC8TEM.'
# --- winget (manifest 1.6, tre file)
w = os.path.join(out, 'winget', 'manifests', 'i', 'ic8tem', 'YA-ROT', ver); os.makedirs(w, exist_ok=True)
open(os.path.join(w, 'ic8tem.YA-ROT.yaml'), 'w').write(
    'PackageIdentifier: ic8tem.YA-ROT\nPackageVersion: %s\nDefaultLocale: en-US\nManifestType: version\nManifestVersion: 1.6.0\n' % ver)
ins = ''.join('  - Architecture: %s\n    InstallerUrl: %s%s\n    InstallerSha256: %s\n' % ({'x64': 'x64', 'x86': 'x86', 'arm64': 'arm64'}[a], R, setup[a], sha(setup[a])) for a in setup)
open(os.path.join(w, 'ic8tem.YA-ROT.installer.yaml'), 'w').write(
    'PackageIdentifier: ic8tem.YA-ROT\nPackageVersion: %s\nInstallerType: inno\nScope: user\nInstallModes:\n  - interactive\n  - silent\n'
    'UpgradeBehavior: install\nMinimumOSVersion: 10.0.0.0\nInstallers:\n%sManifestType: installer\nManifestVersion: 1.6.0\n' % (ver, ins))
open(os.path.join(w, 'ic8tem.YA-ROT.locale.en-US.yaml'), 'w').write(
    'PackageIdentifier: ic8tem.YA-ROT\nPackageVersion: %s\nPackageLocale: en-US\nPublisher: Costantino Cerrotta IC8TEM\n'
    'PublisherUrl: https://github.com/ic8tem\nPackageName: YA-ROT\nPackageUrl: https://github.com/ic8tem/YA-ROT\nLicense: GPL-3.0\n'
    'LicenseUrl: https://github.com/ic8tem/YA-ROT/blob/main/LICENSE\nShortDescription: Antenna rotator control with azimuthal map\nDescription: %s\n'
    'Tags:\n  - antenna\n  - rotator\n  - ham-radio\n  - satellite\nManifestType: defaultLocale\nManifestVersion: 1.6.0\n' % (ver, desc_en))
# --- Scoop (versione portatile dallo zip, Dati/ conservata tra un aggiornamento e l'altro)
sc = {'version': ver, 'description': desc_en, 'homepage': 'https://github.com/ic8tem/YA-ROT', 'license': 'GPL-3.0-only',
      'architecture': {'64bit': {'url': R + zipw['x64'], 'hash': sha(zipw['x64']).lower()},
                       '32bit': {'url': R + zipw['x86'], 'hash': sha(zipw['x86']).lower()},
                       'arm64': {'url': R + zipw['arm64'], 'hash': sha(zipw['arm64']).lower()}},
      'extract_dir': 'YA-ROT', 'bin': 'YA-ROT.exe', 'shortcuts': [['YA-ROT.exe', 'YA-ROT']], 'persist': 'Dati',
      'checkver': 'github', 'autoupdate': {'architecture': {
          '64bit': {'url': 'https://github.com/ic8tem/YA-ROT/releases/download/v$version/YA-ROT-$version-windows-x64-portatile.zip'},
          '32bit': {'url': 'https://github.com/ic8tem/YA-ROT/releases/download/v$version/YA-ROT-$version-windows-x86-portatile.zip'},
          'arm64': {'url': 'https://github.com/ic8tem/YA-ROT/releases/download/v$version/YA-ROT-$version-windows-arm64-portatile.zip'}}}}
os.makedirs(os.path.join(out, 'scoop'), exist_ok=True)
json.dump(sc, open(os.path.join(out, 'scoop', 'ya-rot.json'), 'w'), indent=4)
# --- Chocolatey (sorgenti del pacchetto: choco pack nella cartella)
c = os.path.join(out, 'chocolatey'); os.makedirs(os.path.join(c, 'tools'), exist_ok=True)
open(os.path.join(c, 'ya-rot.nuspec'), 'w').write('''<?xml version="1.0" encoding="utf-8"?>
<package xmlns="http://schemas.microsoft.com/packaging/2015/06/nuspec.xsd">
  <metadata>
    <id>ya-rot</id>
    <version>%s</version>
    <title>YA-ROT</title>
    <authors>Costantino Cerrotta IC8TEM</authors>
    <owners>IC8TEM</owners>
    <projectUrl>https://github.com/ic8tem/YA-ROT</projectUrl>
    <licenseUrl>https://github.com/ic8tem/YA-ROT/blob/main/LICENSE</licenseUrl>
    <requireLicenseAcceptance>false</requireLicenseAcceptance>
    <projectSourceUrl>https://github.com/ic8tem/YA-ROT</projectSourceUrl>
    <docsUrl>https://github.com/ic8tem/YA-ROT/wiki</docsUrl>
    <tags>ya-rot antenna rotator ham-radio satellite moon</tags>
    <summary>Antenna rotator control with azimuthal map</summary>
    <description>%s</description>
  </metadata>
  <files><file src="tools\\**" target="tools" /></files>
</package>
''' % (ver, desc_en))
open(os.path.join(c, 'tools', 'chocolateyinstall.ps1'), 'w').write('''$ErrorActionPreference = 'Stop'
$args = @{
  packageName    = 'ya-rot'
  fileType       = 'exe'
  url            = '%s%s'
  checksum       = '%s'
  checksumType   = 'sha256'
  url64bit       = '%s%s'
  checksum64     = '%s'
  checksumType64 = 'sha256'
  silentArgs     = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /ALLUSERS'
  validExitCodes = @(0)
}
Install-ChocolateyPackage @args
''' % (R, setup['x86'], sha(setup['x86']), R, setup['x64'], sha(setup['x64'])))

# --- Homebrew (1.10.3, IC8TEM 02/12/2026): cask per il tap ic8tem/homebrew-tap (Casks/ya-rot.rb). Nel .dmg c'e' la cartella YA-ROT
# (YA-ROT.app con Dati/ accanto), quindi "suite": la cartella intera va in Applicazioni. Firma ad hoc, senza certificato Apple.
dmg = {'arm': 'YA-ROT-%s-mac-apple-silicon.dmg' % ver, 'intel': 'YA-ROT-%s-mac-intel.dmg' % ver}
h = os.path.join(out, 'homebrew', 'Casks'); os.makedirs(h, exist_ok=True)
CASK = '''cask "ya-rot" do
  arch arm: "apple-silicon", intel: "intel"

  version "@VER@"
  sha256 arm:   "@SHAARM@",
         intel: "@SHAINTEL@"

  url "https://github.com/ic8tem/YA-ROT/releases/download/v#{version}/YA-ROT-#{version}-mac-#{arch}.dmg"
  name "YA-ROT"
  desc "Antenna rotator control with azimuthal map for radio amateurs"
  homepage "https://github.com/ic8tem/YA-ROT"

  livecheck do
    url :url
    strategy :github_latest
  end

  depends_on macos: ">= :big_sur"

  suite "YA-ROT"

  caveats <<~EOS
    YA-ROT is signed ad hoc (no Apple Developer certificate). If macOS blocks the first start,
    open System Settings > Privacy & Security and choose "Open Anyway", or run:
      xattr -dr com.apple.quarantine "/Applications/YA-ROT"
  EOS
end
'''
# 0.7.2: se i .dmg mancano (GitHub non ha assegnato un Mac) la ricetta Homebrew si salta, il resto si genera lo stesso
if all(os.path.exists(os.path.join(dist, dmg[k])) for k in dmg):
    open(os.path.join(h, 'ya-rot.rb'), 'w').write(CASK.replace('@VER@', ver).replace('@SHAARM@', sha(dmg['arm']).lower()).replace('@SHAINTEL@', sha(dmg['intel']).lower()))
else:
    print('Homebrew saltato: .dmg del Mac assenti')

# --- Flatpak / Flathub: compilato dai sorgenti, file preparati dal workflow flathub-files (packaging/flathub/make-flathub.sh)
print('descrizioni scritte in', out)
