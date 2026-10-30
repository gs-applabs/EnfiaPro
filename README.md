# ΕΝΦΙΑ Pro (WPF, .NET 10)

Εφαρμογή για ΕΝΦΙΑ, κληρονομιές/δωρεές/γονικές παροχές (από 1979), ΦΜΑ, Ε9, νομική βάση εκτός σύνδεσης με OCR ΦΕΚ και τιμές ζώνης ΑΑΔΕ.

**Για μεταφορά/συνέχιση του έργου διάβασε το [`HANDOFF.md`](HANDOFF.md)** (προαπαιτούμενα, εντολές, δομή, παγίδες, checklist). Τι μένει: [`ROADMAP.md`](ROADMAP.md). Πλήρες νομικό/τεχνικό πλαίσιο: [`ENFIA_PROJECT_CONTEXT.md`](ENFIA_PROJECT_CONTEXT.md).

## Γρήγορη εκκίνηση
```powershell
dotnet build -v q
dotnet test tests/EnfiaPro.Tests      # 700 τεστ
dotnet run --project EnfiaPro.csproj
```
Απαιτεί Windows 10 (19041+)/11 και .NET 10 SDK. Για OCR: γλώσσα Windows «Ελληνικά» με «Αναγνώριση κειμένου».

## Δεδομένα
- Κανόνες: `Data/rules.json` (ανά εποχή, με `changelog`). Πηγές εκτός σύνδεσης: `Data/sources` (+ `pdf/`).
- Ζώνες: online ανά σημείο από τον χάρτη ΑΑΔΕ ή τοπικά `.geojson` στον φάκελο `Data/zones` (δες `schema.json`).
- Εμπορικές αξίες: `Data/commercial_values.csv`.
- Δεδομένα χρήστη: `%APPDATA%\EnfiaPro` (Αρχείο → Αντίγραφο/Επαναφορά δεδομένων).

## Installer
`installeruild.ps1` ή `EnfiaPro-Tools.bat installer` (Inno Setup 6) → `installer\output\EnfiaPro-Setup-<έκδοση>.exe`. Ο installer εγκαθιστά αυτόματα το .NET 10 Desktop Runtime αν λείπει.

## Φάκελος πελάτη
Αρχεία `.enfia` (JSON) με ακίνητα, έτος, ιδιοκτήτη/ΑΦΜ· αυτόματο αντίγραφο στο `%APPDATA%\EnfiaProutosave.enfia`.
