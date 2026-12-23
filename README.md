<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/banner-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="docs/banner-light.svg"/><img src="docs/banner-light.svg" alt="EnfiaPro" width="100%"/></picture></p>

<p align="center"><b>PUBLIC REPOSITORY · ΔΗΜΟΣΙΟ ΑΠΟΘΕΤΗΡΙΟ</b><br/><sub>All rights reserved · Με επιφύλαξη παντός δικαιώματος.</sub></p>

<p align="center"><a href="docs/GS-APP-LABS-FAQ.md">FAQ / Συχνές ερωτήσεις</a> · <a href="../../issues/new/choose">Feedback / Προτάσεις</a></p>

<p align="center"><b>Greek property taxation</b><br/>Υπολογισμοί φόρων ακινήτων με ιστορικούς κανόνες και τεκμηρίωση.</p>
<p align="center"><a href="../../releases">Releases / Εκδόσεις</a> · <a href="../../issues">Issues</a> · <a href="../../actions">Builds / CI</a></p>


<p align="center"><a href="docs/PRODUCT-EL.md">Ελληνικά</a> · <a href="docs/PRODUCT-EN.md">English</a></p>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/features-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="docs/features-light.svg"/><img src="docs/features-light.svg" alt="Property records, Tax workflows, Legal references" width="100%"/></picture>

## Product showcase / Παρουσίαση προϊόντος

<p align="center"><a href="docs/SHOWCASE.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/product-snapshots/Dark-dash.webp"/><source media="(prefers-color-scheme: light)" srcset="docs/product-snapshots/Light-dash.webp"/><img src="docs/product-snapshots/Light-dash.webp" width="100%" alt="EnfiaPro — original theme-matched preview"/></picture></a><br/><sub>Original Light/Dark captures / Πραγματικές λήψεις και των δύο θεμάτων.</sub></p>

**[Explore the visual gallery / Εξερεύνηση της συλλογής (20)](docs/SHOWCASE.md)** · [Original snapshots / Αρχικά στιγμιότυπα](docs/product-snapshots/README.md)

<sub>Actual WPF screens with empty demonstration records. Not a tax calculation validation, legal certification or advice. / Πραγματικές οθόνες χωρίς στοιχεία πελατών. Δεν αποτελούν πιστοποίηση φορολογικών υπολογισμών. Capture source: `205d599d32a3`. This preview may predate the current development branch.</sub>

## Product overview / Επισκόπηση προϊόντος

Greek property taxation with date-aware rules, local data and documented legal sources. / Φορολογία ακινήτων με κανόνες ανά ημερομηνία και τεκμηριωμένες πηγές.

| Area / Ενότητα | Capabilities / Δυνατότητες |
|---|---|
| **Property records / Ακίνητα** | E9 records, yearly comparison and Excel import/export / Ε9, σύγκριση ετών και Excel |
| **Tax workflows / Φορολογία** | ENFIA, inheritance, gift and transfer taxes / ΕΝΦΙΑ, κληρονομιά, δωρεά και μεταβίβαση |
| **Evidence / Τεκμηρίωση** | Calculation breakdown and legal rule references / Ανάλυση και παραπομπές στον νόμο |

### Technical profile / Τεχνικά στοιχεία

- **Platform / Πλατφόρμα:** Windows 10/11 x64 · WPF · .NET 11 Desktop Runtime.
- **Status / Κατάσταση:** README documents v3.3.0; under active development. Tax calculations require review against applicable law; no claim of official certification.
- **Documentation / Τεκμηρίωση:** See the detailed scope, date coverage, license and workflow documentation below.
- **Access / Πρόσβαση:** Public repository; releases are published here. All rights reserved. / Δημόσιο αποθετήριο με εκδόσεις στα Releases· με επιφύλαξη παντός δικαιώματος.

---

## Full documentation / Αναλυτική τεκμηρίωση

<p align="center"><img src="Assets/app.png" width="96" alt="ΕΝΦΙΑ Pro"></p>

# ΕΝΦΙΑ Pro — Φόροι ακινήτων με τον νόμο της ημερομηνίας

Εφαρμογή για Windows που υπολογίζει **ΕΝΦΙΑ, φόρο κληρονομιάς, φόρο δωρεάς/γονικής παροχής και ΦΜΑ μεταβίβασης/πλειστηριασμού** με τον νόμο που ίσχυε κάθε φορά που έγινε η πράξη — όχι με τον σημερινό. Λειτουργεί εκτός σύνδεσης, κρατά όλα τα δεδομένα στον υπολογιστή σας και τεκμηριώνει κάθε κανόνα με την πρωτογενή πηγή του (ΦΕΚ, ΠΟΛ, αποφάσεις).

*A Windows app that calculates Greek property taxes with the law in force on the date of each event — see the [English section](#english).*

## Περιεχόμενα / Contents
- [Ελληνικά](#ελληνικά)
- [English](#english)
- [Άδεια / License](#άδεια--license)

| | |
|---|---|
| **Έκδοση** | 3.3.0 · κανόνες `Data/rules.json` 2026.65 · 1048 αυτοματοποιημένοι έλεγχοι |
| **Πλατφόρμα** | Windows 10 (19041+) / 11, x64 · **.NET 11 Desktop Runtime** (ο installer το κατεβάζει αν λείπει) |
| **Τεχνολογία** | WPF, C#, .NET 11 · τοπικά αρχεία JSON (δεν υπάρχει βάση δεδομένων ή διακομιστής) |
| **Γλώσσα** | Ελληνικά |
| **Άδεια** | Με επιφύλαξη παντός δικαιώματος (προσωρινό κείμενο, βλ. `Data/docs/license.txt`) |

![Αρχική](docs/img/dash-Light.webp)

## Ελληνικά

### Τι υπολογίζει και από πότε

| Φόρος | Κάλυψη | Τι περιλαμβάνει |
|---|---|---|
| **ΕΝΦΙΑ** | 2014 – σήμερα, με τον νόμο κάθε έτους (ν.4223/2013 και τροποποιήσεις· από 2026 ΚΦΠ ν.5219/2025) | Κύριος και συμπληρωματικός φόρος, ζώνες, παλαιότητα, όροφος, συνιδιοκτησία (συντελεστής 0,90), κενά ακίνητα, μικροί οικισμοί, απαγόρευση χρήσης, απαλλαγές πυρόπληκτων/ειδικών περιοχών, διατηρητέα, γήπεδα και αγροτεμάχια (Α.Β.Α., άρδευση, απαλλοτρίωση), προσαυξήσεις, πρόστιμα και συγκριτικός πίνακας ετών 2014–2026 |
| **Κληρονομιά** | από 1.6.1979 | Κατηγορίες συγγένειας, κλίμακες και αφορολόγητα κάθε περιόδου, πρώτη κατοικία/οικόπεδο, αναπηρία, γεωργικά αφορολόγητα 1979–2010, επικαρπία/ψιλή κυριότητα, χρηματικά ποσά, οδηγός βήμα προς βήμα |
| **Δωρεά / γονική παροχή** | από 1.6.1979 | Κλίμακες και αφορολόγητα ανά έτος, μισός φόρος γονικής 2003–2007, ακίνητα, χρηματικά ποσά |
| **ΦΜΑ μεταβίβασης / πλειστηριασμού** | από 29.10.1950 | Συντελεστές κάθε εποχής, απαλλαγή πρώτης κατοικίας από 14.7.1980 (ποσά κάθε τροποποίησης), αγροτική απαλλαγή, ΦΠΑ αντί ΦΜΑ στα νεόδμητα |

Ημερομηνία χωρίς κανόνα εμφανίζει ρητό μήνυμα. **Ποτέ δεν εφαρμόζεται σιωπηλά ο σημερινός νόμος σε παλιά πράξη.**

### Οι σελίδες της εφαρμογής

| Σελίδα | Τι κάνει |
|---|---|
| 🏠 **Αρχική** | Πλακίδια ανά λειτουργία, σύνοψη φακέλου πελάτη, γρήγορη πρόσβαση, παλέτα εντολών (Ctrl+K) |
| 🏘 **Ακίνητα (Ε9)** | Πίνακας ακινήτων του φακέλου με φόρμα στοιχείων, εισαγωγή/εξαγωγή Ε9 σε Excel στη διάταξη Α.1035/2023, εκτύπωση Ε9 (Α4/Α3), έλεγχος πληρότητας (ΑΤΑΚ, διπλοί ΑΤΑΚ, βοηθητικοί, υπόγεια, όροφος, κύρια κατοικία) |
| 📅 **Ε9 ανά έτος** | Δηλώσεις ανά έτος, σύγκριση και κωδικοί μεταβολής |
| 🧮 **Υπολογισμός ΕΝΦΙΑ** | Ανάλυση ανά ακίνητο και συνολικά, με σημειώσεις για κάθε βήμα και τον νόμο που εφαρμόστηκε |
| ⚰ **Κληρονομιά** | Κληρονόμοι, μερίδες, αφορολόγητα, ακίνητα του φακέλου, αποτέλεσμα ανά κληρονόμο |
| 🎁 **Δωρεά / Γονική παροχή** | Δωρεές ακινήτων και χρημάτων με τον νόμο της ημερομηνίας |
| 🏛 **Μεταβίβαση / Πλειστηριασμός** | ΦΜΑ ή ΦΠΑ, πρώτη κατοικία, αγροτική απαλλαγή |
| 📚 **Βάση κανόνων** | Όλοι οι κανόνες ανά περίοδο, με πηγή και ιστορικό αλλαγών |

### Εργαλεία

- **Τιμή ζώνης:** από τον χάρτη της ΑΑΔΕ (ανά σημείο) ή από τοπικά αρχεία `.geojson`· **διοικητική υπαγωγή** και **εκτίμηση αξίας**, **αξία κατοικίας** (παρ. 8.1).
- **Τοπογραφικό (ΕΓΣΑ87):** αυτόματη εκτίμηση από το κέντρο του οικοπέδου → ζώνη → αξία → ΕΝΦΙΑ· **αναζήτηση ΚΑΕΚ** με γεωμετρία/εμβαδόν από ανοιχτά δεδομένα του Κτηματολογίου.
- **Προθεσμίες και υπενθυμίσεις:** προθεσμία Ε9 (από τους κανόνες), δόσεις ΕΝΦΙΑ (άρθρο 15 ΚΦΠ), προσωπικές προθεσμίες, τοπική υπενθύμιση στην εκκίνηση και εξαγωγή σε `.ics`.
- **Αναφορά πελάτη** (HTML/PDF, Ctrl+R), αντιγραφή/αποθήκευση/εκτύπωση αποτελεσμάτων, αυτόματη αποθήκευση με αντίγραφο, **αντίγραφο ασφαλείας δεδομένων (ZIP)** και επαναφορά.

### Νομική βάση εκτός σύνδεσης

- **~90 ενσωματωμένα έγγραφα** (ΦΕΚ, ΠΟΛ, εγκύκλιοι, αποφάσεις) με αναζήτηση και προβολή PDF· το ΦΕΚ Α΄130/2025 (ΚΦΠ) περιλαμβάνει το πρωτότυπο PDF για τους πίνακες.
- **Εισαγωγή PDF** (σύρσιμο στο παράθυρο), τοπική εξαγωγή κειμένου, **OCR** σκαναρισμένων ΦΕΚ (με τη γλώσσα «Ελληνικά» των Windows), έλεγχος/διόρθωση του κειμένου δίπλα στις σελίδες, σήμανση «ελεγμένο».
- **Έλεγχος τροποποιήσεων νομοθεσίας** (legalize-gr, Εθνικό Τυπογραφείο): αναλύει νέα ΦΕΚ («τροποποιεί ΚΦΠ άρθρο N → επηρεάζει …», ποσά, ισχύς) και δείχνει εκκρεμότητες. **Δεν αλλάζει ποτέ μόνος του τους κανόνες.**
- **Ενημέρωση κανόνων με Claude:** η εφαρμογή ετοιμάζει πακέτο ανάλυσης, το Claude προτείνει αλλαγές, **εσείς εγκρίνετε** (με αντίγραφο ασφαλείας).
- **Ενημέρωση βάσης κανόνων** από manifest (μόνο https, όριο 10 MB, έλεγχος έκδοσης, ατομική εγγραφή).

| Κληρονομιά | Μεταβίβαση / ΦΜΑ | Βάση κανόνων |
|---|---|---|
| ![](docs/img/inh-Dark.webp) | ![](docs/img/tx-Dark.webp) | ![](docs/img/rules-Dark.webp) |

Όλες οι σελίδες υπάρχουν σε φωτεινό και σκούρο θέμα (`docs/img/*-Light.png`, `*-Dark.png`).

### Εμφάνιση και προσβασιμότητα

- Θέματα: Φωτεινό, Σκούρο, Σύστημα, Sepia, Midnight, Forest· κουμπί εναλλαγής στο πλαϊνό μενού.
- Μενού, παλέτα εντολών (Ctrl+K), συντομεύσεις, σύμπτυξη πλευρικού μενού, μεγέθη γραμμάτων.
- Ονόματα για αναγνώστες οθόνης, τεστ αντίθεσης WCAG 4,5:1 σε όλα τα θέματα, σειρά Tab ίδια με την οπτική.
- Προαιρετικά στυλ της οικογένειας Opsis (Opsis.UI 6) στον φάκελο `Themes\`, χωρίς αλλαγή της τρέχουσας εμφάνισης.

### Βασικές αρχές
1. **Νόμος της ημερομηνίας:** νέος νόμος = νέα περίοδος ισχύος στο `rules.json`, ποτέ διόρθωση της παλιάς.
2. **Οι κανόνες είναι δεδομένα** (`Data/rules.json`), όχι κώδικας.
3. **Πρωτογενείς πηγές:** κάθε νόμος/ΠΟΛ που αναφέρεται υπάρχει ως εκτός σύνδεσης πηγή (έλεγχος από τεστ). Κάθε υπολογισμός έχει τεστ με χειροκίνητο υπολογισμό από την πηγή.
4. **Τοπικά δεδομένα:** κανένας κωδικός myAADE, τα δεδομένα μένουν στον υπολογιστή σας.

> ⚠️ Τα αποτελέσματα είναι **ενδεικτικά** και δεν αποτελούν φορολογική ή νομική συμβουλή. Το επίσημο ποσό καθορίζεται από την ΑΑΔΕ/αρμόδια αρχή.

### Δίκτυο και απόρρητο
Η εφαρμογή λειτουργεί πλήρως χωρίς σύνδεση. Συνδέεται στο διαδίκτυο μόνο όταν το ζητήσετε: χάρτης ζωνών ΑΑΔΕ, λήψη ΦΕΚ από το Εθνικό Τυπογραφείο, έλεγχος τροποποιήσεων, ενημέρωση κανόνων/εφαρμογής από πηγή που ορίζετε. Δεν υπάρχει τηλεμετρία και δεν αποθηκεύονται κωδικοί. Βλ. [`SECURITY.md`](SECURITY.md).

### Εγκατάσταση
1. Κατεβάστε το `EnfiaPro-Setup-<έκδοση>.exe` από τα [Releases](../../releases).
2. Επαληθεύστε το αρχείο (PowerShell):
   ```powershell
   Get-FileHash .\EnfiaPro-Setup-3.3.0.exe -Algorithm SHA256
   ```
   και συγκρίνετέ το με το `.sha256` της έκδοσης.
3. Εκτελέστε τον installer· κατεβάζει αυτόματα το Microsoft .NET 11 Desktop Runtime αν λείπει. Για OCR ΦΕΚ ενεργοποιήστε στα Windows τη γλώσσα «Ελληνικά» με την προαιρετική λειτουργία «Αναγνώριση κειμένου».

### Ενημέρωση της εφαρμογής
Ο χειροκίνητος έλεγχος ενημέρωσης χρησιμοποιεί από προεπιλογή τις εκδόσεις αυτού του αποθετηρίου στο GitHub. Ο αυτόματος έλεγχος μένει **ανενεργός μέχρι να ορίσετε πηγή** (Ρυθμίσεις → Ενημέρωση): η παραπάνω ή αρχείο `manifest.json` με `version`, `url`, `sha256`, `notes` σε διεύθυνση https, κοινόχρηστο φάκελο ή τοπικό αρχείο. Η εφαρμογή δεν περιέχει κανένα token· βλ. [`docs/UPDATE-HOSTING-OPTIONS.md`](docs/UPDATE-HOSTING-OPTIONS.md). Κάθε λήψη ελέγχεται με SHA-256 (και υπογραφή, αν υπάρχει) πριν εκτελεστεί· αν δεν ταιριάζει, δεν εκτελείται τίποτα.

### Δεδομένα χρήστη
`%APPDATA%\EnfiaPro` (ρυθμίσεις, cache ζωνών, σχέδια κανόνων, υπενθυμίσεις, αυτόματο αντίγραφο). Οι φάκελοι πελατών είναι αρχεία `.enfia` (JSON). Μεταφορά: Αρχείο → «Αντίγραφο ασφαλείας δεδομένων χρήστη (ZIP)» / «Επαναφορά δεδομένων από αντίγραφο…».

### Ανάπτυξη
```powershell
dotnet build -v q
dotnet test tests/EnfiaPro.Tests -m:1      # 1048 τεστ, ~15 s
dotnet run --project EnfiaPro.csproj
```
Απαιτείται .NET 11 SDK. Νέος installer: `installer\build.ps1` (Inno Setup, ελληνικό UI με `Greek.isl`). Το CI (GitHub Actions) τρέχει τα τεστ σε Windows σε κάθε push.

Έγγραφα έργου: [`HANDOFF.md`](HANDOFF.md) (μεταφορά/συνέχιση, παγίδες, κανόνες) · [`ROADMAP.md`](ROADMAP.md) (τι μένει) · [`ENFIA_PROJECT_CONTEXT.md`](ENFIA_PROJECT_CONTEXT.md) (νομικό/τεχνικό πλαίσιο) · [`Data/docs/changelog.md`](Data/docs/changelog.md) (ιστορικό εκδόσεων) · [`docs/OPEN-DECISIONS.md`](docs/OPEN-DECISIONS.md) · [`SECURITY.md`](SECURITY.md).

---

## English

**ENFIA Pro** is a Windows desktop app (WPF, **.NET 11**, Greek UI) that calculates Greek property-related taxes using the law in force on the date of each event. It works offline, keeps all data on your computer and backs every rule with its primary source.

**What it calculates**
- **ENFIA (annual property tax) 2014–today:** main and supplementary tax, zones, age, floor, co-ownership, vacant property, small settlements, use bans, disaster-area and listed-building exemptions, plots and fields, surcharges, fines, year comparison 2014–2026.
- **Inheritance and gifts / parental grants since 1 June 1979:** relationship categories, historical scales and allowances, first home, disability, agricultural allowances 1979–2010, usufruct, step-by-step wizard.
- **Transfer tax / auction tax since 1950**, with first-home and agricultural exemptions, and VAT instead of transfer tax on new buildings.

**Tools:** zone values from the AADE map or local files, topographic (EGSA87) estimation, cadastre (KAEK) lookup, E9 import/export/print (Excel, AADE layout), client report (HTML/PDF), deadlines and reminders (E9, ENFIA instalments, `.ics` export), backup/restore.

**Offline legal library:** ~90 official-gazette documents (PDF), PDF import with local text extraction and OCR, review and correction, automatic analysis of new gazettes (never changes rules by itself), **rules update with Claude** (you approve, with a backup).

**Principles:** the law of the date applies (new law = new era, never an edit of an old one); rules are data (`Data/rules.json`); every rule is traceable to an offline primary source and covered by a hand-computed test; everything stays local (no myAADE credentials, no telemetry).

> Results are **indicative** and not tax or legal advice.

**Install:** download `EnfiaPro-Setup-<version>.exe` from [Releases](../../releases), verify it with `Get-FileHash … -Algorithm SHA256` against the `.sha256` file, run it (it downloads the .NET 11 Desktop Runtime if missing). **Build:** `dotnet test tests/EnfiaPro.Tests -m:1` (1018 tests), `dotnet run --project EnfiaPro.csproj`.

**Updating the application itself:** disabled until you configure a source (Settings → Update): a `manifest.json` (`version`, `url`, `sha256`, `notes`) on an https URL, a shared folder or a local file. No token is embedded. Downloads are verified with SHA-256 (and Authenticode when signed) before anything runs; the installer is started by the app itself with UAC — no PowerShell, no execution-policy bypass. See [`docs/UPDATE-HOSTING-OPTIONS.md`](docs/UPDATE-HOSTING-OPTIONS.md).

**Security notes:** rules are never changed without explicit approval; a backup is kept; old eras are never edited; the automatic Claude analysis runs **without web tools** on the local package only, so web text cannot instruct it. See [`SECURITY.md`](SECURITY.md).

## Άδεια / License
All rights reserved (provisional text, see `Data/docs/license.txt`).
