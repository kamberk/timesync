# TimeSync

Lagana Windows aplikacija koja automatski sinhronizuje sistemsko vreme i čuva
regionalna podešavanja računara. Radi tiho u sistemskoj traci (system tray).

Razvio **BKC Soft**.

---

## Šta radi

- **Sinhronizacija vremena** — automatski povlači tačno vreme sa NTP servera i
  ispravlja sistemski sat. Ako nema interneta, pokuša nekoliko puta pa ponovi
  kasnije; nikada se ne ruši zbog nedostupne mreže.
- **Regionalna podešavanja** — postavlja i automatski održava format datuma i
  vremena, separatore za brojeve i valutu, i jezik (Serbian Latin). Ako neko
  promeni podešavanje, aplikacija ga vrati na ispravno i obavesti korisnika.
- **Sistemska traka** — ikonica sa statusom u boji i obaveštenjima; ne smeta u radu.
- **Pokretanje uz Windows** — opciono se sama pokreće pri paljenju računara.

Radi na **Windows 7 SP1 do Windows 11**.

---

## Preuzimanje (gotova aplikacija)

Gotov `.exe` se preuzima sa stranice **[Releases](../../releases)** (desna strana,
ili kartica „Releases" na vrhu).

Preuzmi `TimeSync.exe`, pokreni ga **kao administrator** (desni klik → „Pokreni kao
administrator"). Pri prvom pokretanju otvara se prozor za podešavanja sa već
popunjenim vrednostima — samo klikni „Sačuvaj i pokreni".

> **Uslov:** na računaru mora biti instaliran **.NET Framework 4.8**.
> Windows 10 (verzija 1903 i novije) i Windows 11 ga već imaju.
> Na starijim sistemima (Win 7/8) instalira se jednom, besplatno, sa Microsoft sajta.

---

## Korišćenje

Posle pokretanja, ikonica stoji u sistemskoj traci (dole desno, pored sata).

- **Dvoklik** na ikonicu → otvara podešavanja.
- **Desni klik** → meni: ručna sinhronizacija, provera regiona, status, izlaz.
- **Prelazak mišem** preko ikonice → trenutni status.

Boja statusne tačke na ikonici:
- 🟢 zelena — sve u redu
- 🟡 žuta — sinhronizacija u toku
- 🔴 crvena — greška (npr. trenutno nema mreže)

### Napomena o promeni jezika i formata

Promena formata (Serbian Latin) i jezika za ne-Unicode programe u potpunosti se
primenjuje **tek nakon ponovnog pokretanja računara** — to je ograničenje Windows-a.
Brojevi, datum i separatori se primenjuju odmah. Aplikacija će te obavestiti kada
je potreban restart.

---

## Podešavanja koja se mogu menjati

Kroz prozor podešavanja (dvoklik na tray ikonicu) možeš da promeniš:

- NTP server, interval sinhronizacije, broj pokušaja
- format kratkog/dugog datuma i vremena
- decimalni separator, separator hiljada, broj decimala (za brojeve i valutu)
- glavni format (locale) i sistemski lokal
- da li se pokreće uz Windows i koliko često proverava regionalna podešavanja

Podešavanja se čuvaju u `%AppData%\TimeSync\config.json`.

---

## Za programere (build iz koda)

Projekat je C# / .NET Framework 4.8 (Windows Forms), bez spoljnih zavisnosti.

1. Otvori `TimeSync.sln` u **Visual Studio 2022** (workload „.NET desktop
   development" + komponenta „.NET Framework 4.8 targeting pack").
2. Izaberi **Release** konfiguraciju i uradi Build.
3. Rezultat: `bin\Release\TimeSync.exe` — jedan samostalni fajl.

Detaljnije tehničko uputstvo je u fajlu [`BUILD.md`](BUILD.md) unutar projekta
(ovaj fajl koji čitaš je `README` za korisnike).

---

## Licenca

[MIT](LICENSE) — slobodno koristi, menjaj i deli, uz zadržavanje napomene o autoru.
Softver se koristi „kakav jeste", bez garancija.
