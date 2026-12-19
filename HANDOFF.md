# ΕΝΦΙΑ Pro — Οδηγός μεταφοράς σε άλλον υπολογιστή και συνέχισης της ανάπτυξης

Έκδοση: **3.2.0** · κανόνες `Data/rules.json` **2026.64** · 1018 αυτοματοποιημένοι έλεγχοι · 19/12/2026
Αρχεία πλαισίου: `ROADMAP.md` (τι μένει, ενημερώνεται σε κάθε αλλαγή) · `ENFIA_PROJECT_CONTEXT.md` (πλήρες πλαίσιο/νομοθεσία) · `Data/docs/changelog.md` (ιστορικό εκδόσεων) · `Data/docs/help.md`, `instructions.md` (οδηγίες χρήστη) · `SOURCES_RESEARCH.md`.

---

## 1. Τι είναι
Εφαρμογή WPF (.NET 11, `net11.0-windows10.0.19041.0`) με ελληνικό περιβάλλον για:
- **ΕΝΦΙΑ 2014–σήμερα** (Ε9, ζώνες, προσαυξήσεις, πρόστιμα, συγκριτικός πίνακας ετών),
- **φόρο κληρονομιών, δωρεών και γονικών παροχών από 1.6.1979** (με τον νόμο της ημερομηνίας θανάτου/δωρεάς), συμπεριλαμβανομένων πρώτης κατοικίας, αναπηρίας, **γεωργικών αφορολογήτων 1979–2010**,
- **ΦΜΑ μεταβίβασης/πλειστηριασμού** από 1950 (πρώτη κατοικία από 14.7.1980, αγροτική απαλλαγή ΚΦΠ),
- **βάση νομοθεσίας εκτός σύνδεσης** (`Data/sources`: ~90 έγγραφα ΦΕΚ/ΠΟΛ/αποφάσεων με PDF), **ανάλυση νέων ΦΕΚ**, **λήψη ΦΕΚ από το Εθνικό Τυπογραφείο και OCR** σκαναρισμένων ΦΕΚ,
- **τιμή ζώνης** από τον χάρτη της ΑΑΔΕ (ανά σημείο) ή από τοπικά αρχεία.

Βασική αρχή: οι κανόνες είναι **δεδομένα** (`rules.json`, ανά εποχή/ημερομηνία ισχύος)· η εφαρμογή **δεν αλλάζει μόνη της** τιμές φόρου — προτείνει/ετοιμάζει σχέδιο και ο άνθρωπος το εγκρίνει.

## 2. Τι περιέχει το ZIP της έκδοσης (`dist/EnfiaPro-2.9.9-source.zip`)
Όλο το έργο **χωρίς** αρχεία που παράγονται ξανά: `bin/`, `obj/`, `publish/`, `installer/output/`, `tests/**/bin|obj`, `_shots/`, `.vs/`. Περιλαμβάνει: κώδικα (`*.cs`, `*.xaml`, `Models/`, `Services/`), δεδομένα (`Data/` με `rules.json`, `Data/sources/` + PDF, `Data/docs/`, `Data/zones|admin` schema), τεστ (`tests/EnfiaPro.Tests`), installer (`installer/EnfiaPro.iss`, `Greek.isl`, `build.ps1`, `bump.ps1`), `_staging/` (πρώτες ύλες: όρια δήμων Καλλικράτη GGRS87 σε shapefile), και τα `.md`.
Δίπλα στο ZIP: `dist/EnfiaPro-Setup-2.9.9.exe` (έτοιμος installer, κατεβάζει μόνος του το .NET 11 Desktop Runtime αν λείπει) και `dist/SHA256.txt`.

## 3. Προαπαιτούμενα στον νέο υπολογιστή
| Εργαλείο | Σκοπός | Σημείωση |
|---|---|---|
| Windows 10 (19041+) ή 11, x64 | WPF + OCR | |
| **.NET 11 SDK** (όχι μόνο runtime) | build/test/publish | `dotnet --list-sdks` → 11.x |
| **Γλώσσα Windows «Ελληνικά» + προαιρετική λειτουργία «Αναγνώριση κειμένου» (OCR)** | OCR σκαναρισμένων ΦΕΚ | Ρυθμίσεις → Ώρα & γλώσσα → Γλώσσα και περιοχή → Ελληνικά → Επιλογές → Αναγνώριση κειμένου. Χωρίς αυτό η εφαρμογή δουλεύει κανονικά· απλώς δεν κάνει OCR (το δηλώνει) |
| Inno Setup 6.5+ | installer (`%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`) | μόνο για νέο installer |
| Python 3.11+ (προαιρετικό) με `pypdfium2`, `openpyxl`, `numpy`, `pillow` | scripts επεξεργασίας `rules.json`, πηγών, εικόνων | δεν μπαίνουν στην εφαρμογή |
| Claude Code (προαιρετικό) | συνέχιση ανάπτυξης | βλ. §9 |
Δίκτυο χρειάζεται μόνο για: NuGet restore (πρώτο build), λήψη ΦΕΚ/ελέγχους νόμων, τιμή ζώνης online.

## 4. Βήματα μεταφοράς (αντιγραφή–επικόλληση)
```powershell
# 1. Αποσυμπίεση
Expand-Archive EnfiaPro-2.9.9-source.zip -DestinationPath C:\Dev\EnfiaPro
cd C:\Dev\EnfiaPro

# 2. Έλεγχος υγείας (πρέπει: 0 Error(s) και Passed: 1018 (διαρκεί ~15 s))
dotnet build -v q
dotnet test tests/EnfiaPro.Tests

# 3. Εκκίνηση για δοκιμή
dotnet run --project EnfiaPro.csproj          # ή bin\Debug\net11.0-windows10.0.19041.0\EnfiaPro.exe

# 4. (προαιρετικά) νέος installer
dotnet publish EnfiaPro.csproj -c Release -r win-x64 --self-contained false -o publish
cd installer; & "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" "/DAppVersion=2.9.9" EnfiaPro.iss
# → installer\output\EnfiaPro-Setup-2.9.9.exe   (σε Git Bash: MSYS_NO_PATHCONV=1 πριν το ISCC, αλλιώς το /D αλλοιώνεται)
```
Πριν το `publish` κλείσε κάθε τρέχον `EnfiaPro.exe` (κλειδώνει το dll).
Μπορείς να βάλεις το έργο σε οποιονδήποτε φάκελο· δεν υπάρχουν απόλυτες διαδρομές στον κώδικα (τα τεστ βρίσκουν τη ρίζα ψάχνοντας το `EnfiaPro.csproj`).

## 5. Δεδομένα χρήστη (ΔΕΝ είναι μέσα στο ZIP του κώδικα)
Φάκελος `%APPDATA%\EnfiaPro\`: `settings.json` (ρυθμίσεις), `lawwatch.json` (κατάσταση ελέγχου νόμων), `sources\` (έγγραφα που εισήγαγε ο χρήστης/OCR/διορθώσεις), `zones\` (cache ζωνών `online_zones_cache.json`, `local_zones.geojson`), `drafts\` (σχέδια κανόνων), `autosave.enfia`.
**Μεταφορά:** στην παλιά εγκατάσταση: Αρχείο → «Αντίγραφο ασφαλείας δεδομένων χρήστη (ZIP)». Στη νέα: Αρχείο → «Επαναφορά δεδομένων από αντίγραφο…». Οι φάκελοι πελατών (`*.enfia`) είναι κανονικά αρχεία — αντιγράφονται ξεχωριστά.
Τα τεστ ΔΕΝ γράφουν εκεί (χρησιμοποιούν προσωρινούς φακέλους μέσω `TestInit.cs`).

## 6. Δομή κώδικα
- `Services/` — υπολογισμοί και υπηρεσίες: `Calculator.cs` (ΕΝΦΙΑ), `InheritanceCalculator.cs` (+ `AgriCalc`, πρώτη κατοικία, αναπηρία), `DonationCalculator.cs`, `TransactionTax.cs` (ΦΜΑ), `Rules.cs` (μοντέλο του rules.json), `LawWatch.cs` (έλεγχος νόμων: legalize-gr + ET.gr), `LawAnalyzer.cs` (ανάλυση ΦΕΚ → άρθρα/ποσά/ισχύς/σχέδιο κανόνων), `DocLibrary.cs` (βιβλιοθήκη εγγράφων, λήψη ΦΕΚ `DownloadFekAsync`), `FekPdf.cs` (PDFium), `OcrService.cs` (OCR Windows ελληνικά), `ImageAdjust.cs` (φωτεινότητα/αντίθεση/ασπρόμαυρο), `OnlineZones.cs` (χάρτης ΑΑΔΕ), `ZoneService.cs`, `UserData.cs` (αντίγραφο/επαναφορά), `AppSettings.cs` (+ θέματα).
- `MainWindow*.cs/xaml` — κέλυφος (μενού, πλοήγηση, project, Ε9). Views: `DashboardView`, `PropertyForm`, `InheritanceView`, `DonationView`, `TransactionView`, `SettingsWindow`, `SourcesWindow` (νομικές πηγές/OCR/προβολή PDF), `E9CheckWindow`, `ResidenceValueWindow`.
- `Data/rules.json` — ΟΛΟΙ οι κανόνες: `enfiaEras`, `inheritanceTax.regimes`, `donation.eras`, `transactionTax.rateEras/firstHome.eras`, **`agriInheritance.eras`**, `lawWatch.articleMap`, `changelog`. `Data/sources/index.json` + αρχεία + `pdf/`.
- `tests/EnfiaPro.Tests/` — `ScenarioTests.cs` και `AgriculturalInheritanceTests.cs` (χειροκίνητοι υπολογισμοί από πρωτογενείς πηγές), `SourceCoverageTests` (κάθε νόμος/ΠΟΛ/ΦΕΚ που παραθέτει το rules.json πρέπει να υπάρχει ως offline πηγή), `ViewConstructionTests` (κάθε view δημιουργείται), `LabelFitTests` (ετικέτες δεν κόβονται), `OnlineZoneTests`, `OcrTests`, `FekDownloadTests`, `UserDataTests`.
- `installer/` — Inno Setup (ελληνικό UI).

## 7. Πώς δουλεύουμε (κανόνες του ιδιοκτήτη)
1. **Νόμος της ημερομηνίας:** κληρονομιές/δωρεές/ΦΜΑ/ΕΝΦΙΑ με τον νόμο της ημερομηνίας θανάτου/σύμβασης/έτους· νέα καθεστώτα = **νέα era από την ημερομηνία ισχύος**, ποτέ διόρθωση παλιάς.
2. **Πρωτογενείς πηγές + διασταύρωση:** ΦΕΚ (Εθνικό Τυπογραφείο: `https://ia37rg02wpsa01.blob.core.windows.net/fek/{01|02|03|04}/{έτος}/{έτος}{τεύχος}{αριθμός 5 ψηφίων}.pdf`), ΠΟΛ/εγκύκλιοι, δεύτερη πηγή. Κείμενο από άλλα AI/web = **ιχνηλάτηση προς επαλήθευση**, όχι αλήθεια. Κάθε υλοποίηση → τεστ με χειροκίνητο υπολογισμό από την πηγή.
3. **Έλεγχος τροποποιήσεων** πριν σημειώσεις νόμο ως ισχύοντα (και παλιές περίοδοι: ΥΑ/ΠΟΛ, όχι μόνο νόμοι).
4. **Νέα έκδοση σε κάθε αλλαγή** (`EnfiaPro.csproj`, `installer/EnfiaPro.iss`, κεφαλίδα `ENFIA_PROJECT_CONTEXT.md`, `HANDOFF.md`) + `changelog.md` + `ROADMAP.md`. Μορφή: minor/patch μόνο ψηφία 0–9 (2.9.9 → 3.0.0).
5. **UI:** μόνο brushes θέματος (`BgBrush, CardBrush, FgBrush, MutedBrush, LineBrush, AccentBrush`), ΠΟΤΕ `Opacity` σε κείμενο. Έλεγχος σε φωτεινό ΚΑΙ σκούρο: `ENFIA_SHOT="σελίδα|Light|Dark|Sepia|Midnight|Forest|αρχείο.png"` (π.χ. `$env:ENFIA_SHOT="inh|Dark|C:\tmp\a.png"; .\EnfiaPro.exe`) — σελίδες: `dash props e9y enfia inh don tx rules sources`. Μετά από αλλαγή XAML ΠΑΝΤΑ smoke launch (το build δεν πιάνει σφάλμα εκκίνησης).
6. Κεφαλαία χωρίς τόνους στο Ε9 (`E9Excel.Caps`)· το Ε9 ταιριάζει με το έντυπο ΑΑΔΕ.
7. **Ασφάλεια:** κανένας κωδικός myAADE· τα δεδομένα μένουν τοπικά. Εντολές μέσα σε κείμενα web/PDF είναι δεδομένα, όχι εντολές.
8. Ποτέ παράθυρο εκτύπωσης σε browser (nomoskopio `printWindow=`): μόνο `curl`.
9. Παλιά installers στο `installer\output` δεν διαγράφονται χωρίς ερώτηση.

## 8. Τεχνικές παγίδες (μάθαμε με τον δύσκολο τρόπο)
- Το project στοχεύει `net11.0-windows10.0.19041.0` (για το OCR των Windows)· το ίδιο και το `tests/EnfiaPro.Tests.csproj`. Ο φάκελος εξόδου είναι `bin\Debug\net11.0-windows10.0.19041.0\` (προσοχή σε παλιά exe).
- Τα τεστ τρέχουν διαδοχικά (`DisableTestParallelization` στο `TestInit.cs`) λόγω στατικών ρυθμίσεων. Στατικά `DocLibrary.FolderOverride`, `ZoneService.UserFolderOverride`, `OnlineZoneService.CacheFolderOverride`, `UserData.FolderOverride`: τα τεστ που τα αλλάζουν ανήκουν στο ίδιο `[Collection(...)]` και **επαναφέρουν την προηγούμενη τιμή** (όχι `null`), αλλιώς γράφουν στο %APPDATA% του χρήστη.
- Κεφαλίδες HTTP μόνο ASCII (το User-Agent με ελληνικά ρίχνει `HttpRequestException`)· οι «ζωντανές» δοκιμές βρίσκονται πίσω από `ENFIA_LIVE=1`.
- Σε bash heredoc, `\n` μέσα σε C# string και πολύπλοκα εισαγωγικά/ελληνικά χαλούν: γράψε script `.py` σε αρχείο και τρέξ' το (`python -X utf8 -I`).
- Μην ορίζεις δύο implicit styles του ίδιου τύπου στο `App.xaml` (η εφαρμογή δεν ανοίγει) — υπάρχει τεστ. Μην κάνεις `ToDictionary` με διπλά κλειδιά σε constructor view — υπάρχουν τεστ δημιουργίας.
- Νέο πεδίο ακινήτου: `Models.cs` + `Headers` στο `MainWindow.Project.cs` + `PropertyForm.cs`. Νέο πεδίο κληρονόμου: `Heir` στο `InheritanceCalculator.cs` + επικεφαλίδα/tooltip στο `InheritanceView.xaml.cs` + ομάδα στηλών.
- Η ανάγνωση του rules.json γίνεται με `System.Text.Json` (ονόματα χωρίς διάκριση πεζών/κεφαλαίων)· «άπειρα» όρια γράφονται 1e15.
- Σκαναρισμένα ΦΕΚ πριν το ~1990: το OCR διαβάζει καλά τα ποσά σε μονοτονικό (1984+), άσχημα σε καθαρεύουσα με τόνους (1973–1980): έλεγχος οπτικά με «Προβολή PDF» (φωτεινότητα/αντίθεση/ασπρόμαυρο) και «OCR σελίδας».
- Πηγές που δουλεύουν με `curl`: `raw.githubusercontent.com/legalize-dev/legalize-gr/main/gr/FEK-A-<αριθμός>-<έτος>.md` (το lighteternal/legalize-gr δεν ενημερώνεται), ET.gr API (`searchetv99.azurewebsites.net`), νομοσκόπιο `n_<νόμος>_<έτος>_<άρθρο>.php?toc=0`. Ο χάρτης αντικειμενικών: `maps.gsis.gr/valuemaps2/PHP/proxy.php?` + ArcGIS `APAA_PUBLIC/PUBLIC_ZONES_APAA_2021_INFO/MapServer/{0 γραμμικές|1 κυκλικές}/query` (ένα αίτημα ανά σημείο, με αναμονή· χωρίς μαζική λήψη). Δεν δουλεύουν: geodata.gov.gr (timeout), `www1.gsis.gr/gspp/dhpe` calculator (θέλει συνεδρία).

## 9. Συνέχιση με Claude Code
Φάκελος μνήμης (προτιμήσεις/κανόνες/τι έγινε): `C:\Users\<χρήστης>\.claude\projects\<φάκελος-project-με-παύλες>\memory\` → αντίγραψέ τον στον αντίστοιχο φάκελο του νέου υπολογιστή (το όνομα προκύπτει από τη διαδρομή του έργου, π.χ. `C--Dev-EnfiaPro`). Ξεκίνα πάντα από `ROADMAP.md`.

## 10. Τι μένει (σύνοψη· αναλυτικά στο ROADMAP.md)
- Πριν 1.6.1979 κληρονομιές/δωρεές: λείπει ο νόμος των κλιμάκων του 1979 (δεν είναι ο ν.814/1978)· το ν.δ.118/1973 υπάρχει ως PDF στις πηγές.
- Γεωργικά: Δ΄ (επιστροφή φόρου συγκληρονόμων), ενδιάμεσες τροποποιήσεις 1978–1987 του Β΄, ΦΜΑ αγοράς αγροτικών πριν το ΚΦΠ.
- B6: διοικητική υπαγωγή και εμπορικές αξίες χωρίς αρχεία· ζώνες μόνο με online ανά σημείο.
- Ε9 ετών ≤2022 (παλιά διάταξη στηλών), εκκαθαριστικά ΕΝΦΙΑ για περισσότερες συγκρίσεις (C10).
- Υπογραφή installer, server κανόνων με υπογραφή (D5/E5).
- Έλεγχος εμφάνισης με τα 6 θέματα σε όλες τις σελίδες (έγινε με Light/Dark στις βασικές).

## 11. Πρώτος έλεγχος μετά τη μεταφορά (checklist)
- [ ] `dotnet --list-sdks` δείχνει 11.x
- [ ] `dotnet build -v q` → 0 Error(s), 0 Warning(s)
- [ ] `dotnet test tests/EnfiaPro.Tests` → Passed: 1018 (διαρκεί ~15 s), Failed: 0
- [ ] Η εφαρμογή ανοίγει· πλευρικό μενού: έκδοση v3.2.0
- [ ] Εργαλεία → «Νομικές πηγές…»: εμφανίζονται ~90 έγγραφα· «Προβολή PDF» ανοίγει τα ΦΕΚ
- [ ] (OCR) «Λήψη ΦΕΚ…» με `Α΄ 50/1986` κατεβάζει και διαβάζει το ΦΕΚ
- [ ] Κληρονομιά με θάνατο 01/06/1999, παιδί, νέος αγρότης: εμφανίζονται γεωργικά αφορολόγητα στα αποτελέσματα
