# Installazione

Scarica il pacchetto giusto dalla pagina [Releases](https://github.com/ic8tem/YA-ROT/releases).

| Sistema | Cosa scaricare |
|---|---|
| Windows 10/11 | `YA-ROT-<versione>-windows-x64-setup.exe`, oppure lo zip `-portatile` |
| Windows 7 SP1, 8, 8.1 | `-windows7-x64-setup.exe` o `-windows7-x86-setup.exe` |
| Mac Apple Silicon / Intel | `-mac-apple-silicon.dmg` / `-mac-intel.dmg` |
| Debian, Ubuntu, Mint | `ya-rot_<versione>_amd64.deb` |
| Fedora, openSUSE | `.x86_64.rpm` |
| Arch, Manjaro | `.pkg.tar.zst` |
| Qualsiasi Linux | `.AppImage` o `-linux-x64.tar.gz` |
| Raspberry Pi | `_arm64.deb` (64 bit) o `_armhf.deb` (32 bit) |

- **Windows**: l'installatore mette il programma in `C:\YA-ROT` e non chiede diritti di amministratore.
- **Mac**: trascina la cartella YA-ROT in Applicazioni. Al primo avvio fai tasto destro su YA-ROT.app › Apri, perché il programma non è firmato da Apple.
- **Linux**: i pacchetti installano in `/opt/YA-ROT` con la voce nel menu. Per usare la porta seriale aggiungi il tuo utente al gruppo `dialout`:

```
sudo usermod -aG dialout $USER
```

## Compilare dai sorgenti
Serve il .NET 8 SDK.
- Windows: `compila.bat`, oppure `avvia.bat` che compila al primo avvio. Per Windows 7: `compila_win7.bat`.
- Linux, Raspberry, Mac: `./compila.sh`.

## Aggiornamento automatico

YA-ROT controlla ogni 5 minuti se c'è una versione nuova. Dopo l'installazione si chiude e si riapre da solo (Windows, Linux e Mac), aspettando che la copia vecchia abbia finito, parcheggio compreso.

## Parametri da riga di comando

Si avvia per esempio da terminale con `YA-ROT --help`.

- `--help`, `-h`: elenco dei parametri
- `--version`, `-v`: solo la versione
- `--view-cfg`: dove stanno impostazioni, log e file di dati, rotore e porte seriali trovate
- `--force-setup`: riapre la prima configurazione all'avvio (le impostazioni restano e sono già compilate)
- `--istanza N`, `-i N`: istanza numero N, con impostazioni e porte UDP sue (se è già aperta, torna davanti)
- `--nuova-istanza`: apre un'istanza nuova col primo numero libero, per un rotore indipendente

Su Windows il testo compare nella finestra del prompt dei comandi da cui si lancia il programma. La prima configurazione si rifà anche da Impostazioni › Stazione › «Rifai la prima configurazione…».

## Avvio automatico con il sistema operativo
Dalla 1.0, in **Impostazioni › Viste e moduli** c'è «Avvia YA-ROT con il sistema operativo». Non servono permessi di amministratore:
- **Windows**: voce dell'utente in Esecuzione automatica (si vede anche in Gestione attività › App di avvio);
- **Linux**: file `~/.config/autostart/ya-rot.desktop` (KDE, GNOME, XFCE, LXQt, Cinnamon, MATE), anche con l'AppImage;
- **Mac**: `~/Library/LaunchAgents/com.ic8tem.ya-rot.plist`.

Dalla 1.0.7 la voce è solo della prima istanza: all'avvio del sistema parte la prima, che poi avvia le altre istanze configurate (con un rotore proprio). Le voci `ya-rot-2`, `ya-rot-3`… scritte dalle versioni precedenti si cancellano da sole. Togliendo la spunta la voce si cancella.
