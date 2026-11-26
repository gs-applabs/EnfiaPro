# ΕΝΦΙΑ Pro · ENFIA Pro

<p align="center"><img src="Assets/app.png" width="96" alt="ΕΝΦΙΑ Pro"></p>

**Ελληνικά** · [English](#english)

Εφαρμογή WPF (.NET 11) για Windows με ελληνικό περιβάλλον, για υπολογισμό φόρων ακινήτων με τον νόμο της ημερομηνίας κάθε πράξης.

| | |
|---|---|
| **Έκδοση** | 3.0.2 (τελευταίο δημοσιευμένο release: 2.9.9· η 3.0.x απαιτεί .NET 11) · κανόνες `Data/rules.json` 2026.64 · 863 αυτοματοποιημένοι έλεγχοι |
| **Πλατφόρμα** | Windows 10 (19041+) / 11, x64 · .NET 11 Desktop Runtime (ο installer το κατεβάζει αν λείπει) |
| **Άδεια** | Με επιφύλαξη παντός δικαιώματος (προσωρινό κείμενο, βλ. `Data/docs/license.txt`) |

![Αρχική](docs/img/dash-Light.png)

## Τι κάνει
- **ΕΝΦΙΑ 2014–σήμερα:** Ε9, ζώνες, προσαυξήσεις, πρόστιμα, συγκριτικός πίνακας ετών.
- **Κληρονομιές, δωρεές, γονικές παροχές από 1.6.1979:** με τον νόμο της ημερομηνίας θανάτου/δωρεάς, πρώτη κατοικία, αναπηρία, γεωργικά αφορολόγητα 1979–2010.
- **ΦΜΑ μεταβίβασης / πλειστηριασμού από 1950**, με πρώτη κατοικία και αγροτική απαλλαγή.
- **Νομική βάση εκτός σύνδεσης:** ~90 έγγραφα ΦΕΚ/ΠΟΛ/αποφάσεων με PDF, λήψη ΦΕΚ από το Εθνικό Τυπογραφείο, OCR σκαναρισμένων ΦΕΚ, ανάλυση νέων ΦΕΚ.
- **Τιμή ζώνης** από τον χάρτη της ΑΑΔΕ (ανά σημείο) ή από τοπικά αρχεία.
- **Ενημέρωση κανόνων με Claude:** η εφαρμογή ετοιμάζει πακέτο ανάλυσης, το Claude προτείνει αλλαγές και **εσείς εγκρίνετε** (με αντίγραφο ασφαλείας). Τίποτα δεν αλλάζει μόνο του.

| Κληρονομιά | Μεταβίβαση / ΦΜΑ | Βάση κανόνων |
|---|---|---|
| ![](docs/img/inh-Dark.png) | ![](docs/img/tx-Dark.png) | ![](docs/img/rules-Dark.png) |

Όλες οι σελίδες υπάρχουν σε φωτεινό και σκούρο θέμα (`docs/img/*-Light.png`, `*-Dark.png`).

## Βασικές αρχές
1. **Νόμος της ημερομηνίας:** νέος νόμος = νέα περίοδος ισχύος στο `rules.json`, ποτέ διόρθωση της παλιάς.
2. **Οι κανόνες είναι δεδομένα** (`Data/rules.json`), όχι κώδικας.
3. **Πρωτογενείς πηγές:** κάθε νόμος/ΠΟΛ που αναφέρεται πρέπει να υπάρχει ως εκτός σύνδεσης πηγή (έλεγχος από τεστ). Κάθε υπολογισμός έχει τεστ με χειροκίνητο υπολογισμό από την πηγή.
4. **Τοπικά δεδομένα:** κανένας κωδικός myAADE, τα δεδομένα μένουν στον υπολογιστή σας.

> ⚠️ Τα αποτελέσματα είναι **ενδεικτικά** και δεν αποτελούν φορολογική ή νομική συμβουλή. Το επίσημο ποσό καθορίζεται από την ΑΑΔΕ/αρμόδια αρχή.

## Εγκατάσταση
1. Κατεβάστε το `EnfiaPro-Setup-<έκδοση>.exe` από τα [Releases](../../releases).
2. Επαληθεύστε το αρχείο (PowerShell):
   ```powershell
   Get-FileHash .\EnfiaPro-Setup-3.0.0.exe -Algorithm SHA256
   ```
   και συγκρίνετέ το με το `SHA256.txt` της έκδοσης.
3. Εκτελέστε τον installer. Για OCR ΦΕΚ ενεργοποιήστε στα Windows τη γλώσσα «Ελληνικά» με την προαιρετική λειτουργία «Αναγνώριση κειμένου».

## Ενημέρωση της εφαρμογής
Από την 3.0.0 η εφαρμογή μπορεί να ελέγχει και να εγκαθιστά νέες εκδόσεις της, **αλλά είναι ανενεργή μέχρι να ορίσετε πηγή** (Ρυθμίσεις → Ενημέρωση): αρχείο `manifest.json` με `version`, `url`, `sha256`, `notes` σε διεύθυνση https, κοινόχρηστο φάκελο ή τοπικό αρχείο. Το αποθετήριο είναι ιδιωτικό και η εφαρμογή δεν περιέχει κανένα token· οι επιλογές φιλοξενίας περιγράφονται στο [`docs/UPDATE-HOSTING-OPTIONS.md`](docs/UPDATE-HOSTING-OPTIONS.md). Κάθε λήψη ελέγχεται με SHA-256 (και υπογραφή, αν υπάρχει) πριν εκτελεστεί· αν δεν ταιριάζει, δεν εκτελείται τίποτα.

## Ανάπτυξη
```powershell
dotnet build -v q
dotnet test tests/EnfiaPro.Tests -m:1      # 863 τεστ, ~15 s
dotnet run --project EnfiaPro.csproj
```
Απαιτείται .NET 11 SDK. Νέος installer: `installer\build.ps1` (Inno Setup 7, ελληνικό UI με `Greek.isl`). Το CI (GitHub Actions) τρέχει τα τεστ σε Windows σε κάθε push.

Έγγραφα έργου: [`HANDOFF.md`](HANDOFF.md) (μεταφορά/συνέχιση, παγίδες, κανόνες) · [`ROADMAP.md`](ROADMAP.md) (τι μένει) · [`ENFIA_PROJECT_CONTEXT.md`](ENFIA_PROJECT_CONTEXT.md) (νομικό/τεχνικό πλαίσιο) · [`Data/docs/changelog.md`](Data/docs/changelog.md) (ιστορικό εκδόσεων) · [`SECURITY.md`](SECURITY.md).

## Δεδομένα χρήστη
`%APPDATA%\EnfiaPro` (ρυθμίσεις, cache ζωνών, σχέδια κανόνων, αυτόματο αντίγραφο). Μεταφορά: Αρχείο → «Αντίγραφο ασφαλείας δεδομένων χρήστη (ZIP)» / «Επαναφορά δεδομένων από αντίγραφο…». Οι φάκελοι πελατών είναι αρχεία `.enfia` (JSON).

---

## English

**ENFIA Pro** is a Windows desktop app (WPF, .NET 11, Greek UI) that calculates Greek property-related taxes using the law in force on the date of each event.

- **ENFIA (annual property tax) 2014–today:** E9 import, zones, surcharges, fines, year comparison.
- **Inheritance, gifts and parental grants since 1 June 1979**, with first-home, disability and agricultural allowances 1979–2010.
- **Transfer tax / auction tax since 1950.**
- **Offline legal library** of ~90 official-gazette documents (PDF), gazette download and OCR, analysis of new gazettes.
- **Zone values** from the AADE map or local files.
- **Rules update with Claude:** the app prepares an analysis package, Claude proposes changes, **you approve** them (with a backup). Nothing changes by itself.

Principles: the law of the date applies (new law = new era, never an edit of an old one); rules are data (`Data/rules.json`); every rule is traceable to an offline primary source and covered by a hand-computed test; everything stays local (no myAADE credentials).

> Results are **indicative** and not tax or legal advice.

**Install:** download `EnfiaPro-Setup-<version>.exe` from [Releases](../../releases), verify it with `Get-FileHash … -Algorithm SHA256` against `SHA256.txt`, run it. **Build:** `dotnet test tests/EnfiaPro.Tests -m:1` (797 tests), `dotnet run --project EnfiaPro.csproj`.

## Updating the application itself (3.0.0)
Disabled until you configure a source (Settings → Update): a `manifest.json` (`version`, `url`, `sha256`, `notes`) on an https URL, a shared folder or a local file. The repository is private and no token is embedded. Downloads are verified with SHA-256 (and Authenticode when signed) before anything runs; on a mismatch nothing is executed. The installer is started by the app itself with UAC — no PowerShell, no execution-policy bypass. See [`docs/UPDATE-HOSTING-OPTIONS.md`](docs/UPDATE-HOSTING-OPTIONS.md).

## Δυνατότητες ασφάλειας · Security notes
- Rules are never changed without explicit approval; a backup is kept; old eras are never edited.
- The automatic Claude analysis runs **without web tools** on the local package only, so web text cannot instruct it (2.9.9).
- No credentials are stored. See [`SECURITY.md`](SECURITY.md).
