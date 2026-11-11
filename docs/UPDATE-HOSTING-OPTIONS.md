# Πού θα φιλοξενείται η ενημέρωση της εφαρμογής · Hosting options for app updates

Το αποθετήριο `giorstergiopoulos-design/EnfiaPro` είναι **ιδιωτικό**: ένας ανώνυμος έλεγχος του GitHub API/assets δεν δουλεύει και **δεν μπαίνει token μέσα στην εφαρμογή** (όποιος έχει το exe θα το έβγαζε). Γι' αυτό η εφαρμογή (3.0.0) διαβάζει ένα **manifest σε ρυθμιζόμενη πηγή**· μέχρι να οριστεί, ο μηχανισμός είναι **ανενεργός** («Δεν έχει ρυθμιστεί πηγή ενημερώσεων»). Τίποτα δεν έχει δημοσιευτεί και το αποθετήριο δεν άλλαξε.

## Μορφή manifest (`manifest.json`)
```json
{
  "version": "3.0.1",
  "url": "EnfiaPro-Setup-3.0.1.exe",
  "sha256": "<64 δεκαεξαδικά ψηφία του installer>",
  "notes": "Τι άλλαξε (ή πίνακας συμβολοσειρών, μία ανά γραμμή)"
}
```
- `url`: πλήρες `https://…` ή **σχετικό** με το manifest (ίδιος φάκελος). Σε πηγή https επιτρέπεται μόνο https· σε τοπική πηγή και τοπική διαδρομή.
- `sha256`: υποχρεωτικό, εκτός αν υπάρχει αρχείο `<url>.sha256` δίπλα στον installer (το `release\<έκδοση>-assets\` το περιέχει). Χωρίς κανένα από τα δύο η ενημέρωση **δεν γίνεται**.
- Η έκδοση είναι `major.minor.patch` (minor/patch 0–9).
- Ο installer πρέπει να λέγεται όπως παράγεται (`EnfiaPro-Setup-<έκδοση>.exe`)· κατεβαίνει σε `%LOCALAPPDATA%\EnfiaPro\update`, ελέγχεται (SHA-256 + υπογραφή αν υπάρχει) και τρέχει με UAC.

## Επιλογές

| # | Επιλογή | Πλεονεκτήματα | Μειονεκτήματα / κίνδυνοι | Ρύθμιση στην εφαρμογή |
|---|---------|---------------|--------------------------|------------------------|
| 1 | **Δημόσιο repo μόνο για releases** (π.χ. `EnfiaPro-releases`, χωρίς κώδικα· manifest ως asset ή GitHub Pages) | Δωρεάν, HTTPS, CDN, καμία συντήρηση server, ιστορικό εκδόσεων | Οι installers (άρα και το πακέτο κανόνων/δεδομένων που περιέχουν) γίνονται δημόσιοι· το «ιδιωτικό προϊόν» δεν ισχύει για το exe. Το ιδιωτικό repo μένει ιδιωτικό. | `https://raw.githubusercontent.com/<χρήστης>/EnfiaPro-releases/main/manifest.json` ή το Pages URL |
| 2 | **Δικός server / hosting** (nginx, Caddy, στατικός χώρος με HTTPS) | Πλήρης έλεγχος, μπορεί να έχει προστασία πρόσβασης στο επίπεδο δικτύου | Κόστος/συντήρηση· η εφαρμογή **δεν στέλνει credentials** — χρειάζεται δημόσια διεύθυνση ή VPN/IP-allow-list. Όποιος γράφει στον server μπορεί να δημοσιεύσει installer. | `https://updates.example.gr/enfiapro/manifest.json` |
| 3 | **Κοινόχρηστος φάκελος / δίκτυο γραφείου** (`\\server\EnfiaPro\manifest.json`) | Χωρίς διαδίκτυο και χωρίς δημοσίευση· πρόσβαση με δικαιώματα Windows | Μόνο στο τοπικό δίκτυο· πρέπει να περιοριστεί η εγγραφή στον φάκελο (ο κίνδυνος είναι όποιος γράφει εκεί) | `\\server\EnfiaPro\manifest.json` (ή τοπικός φάκελος/USB) |
| 4 | Ιδιωτικό repo με token στην εφαρμογή | — | **Απορρίπτεται:** το token θα ήταν αναγνώσιμο από κάθε αντίγραφο της εφαρμογής | — |

**Σύσταση:** για προσωπική/γραφειακή χρήση η επιλογή 3 (ή 2 πίσω από VPN) κρατά τα πάντα ιδιωτικά· η επιλογή 1 είναι η πιο εύκολη αν είναι αποδεκτό να είναι δημόσιοι οι installers. Η απόφαση ανήκει στον χρήστη — μέχρι τότε η ρύθμιση μένει κενή.

## Δημοσίευση μιας έκδοσης (χειροκίνητα, χωρίς token)
1. Φτιάξτε τον installer (`installer\build.ps1`, Inno Setup 7) → `release\<έκδοση>-assets\EnfiaPro-Setup-<έκδοση>.exe` + `.sha256`.
2. Βάλτε το `.exe` (και το `.sha256`) στον χώρο φιλοξενίας και ενημερώστε το `manifest.json` (`version`, `url`, `sha256`, `notes`). **Το manifest ενημερώνεται τελευταίο** — όταν ο installer είναι ήδη διαθέσιμος.
3. Ποτέ rebuild δημοσιευμένης έκδοσης: κάθε αλλαγή = νέα έκδοση.

## Ασφάλεια
- Η εμπιστοσύνη βασίζεται στον χώρο φιλοξενίας: το SHA-256 του manifest προστατεύει από αλλοίωση της λήψης, **όχι** από κάποιον που ελέγχει και το manifest. Για ισχυρότερη προστασία: ψηφιακή υπογραφή του installer (η εφαρμογή την ελέγχει με WinVerifyTrust όταν υπάρχει· υπογεγραμμένο αλλά άκυρο = απόρριψη).
- Δεν εκτελείται PowerShell, δεν χρησιμοποιείται `-ExecutionPolicy Bypass`, ο installer ξεκινά με UAC (ο χρήστης βλέπει τον εκδότη).

---

## English summary
The repository is private, so anonymous GitHub API/asset checks do not work and **no token is embedded**. The app reads a `manifest.json` (`version`, `url`, `sha256`, `notes`) from a **user-configured source** (https URL, shared folder/UNC or local file); with no source configured the feature is **disabled**. Options: (1) a public releases-only repo (free, but installers become public), (2) your own https server (full control, upkeep), (3) a shared folder on the office network (nothing public; restrict write access). Option 4 (token in the app) is rejected. Downloads are verified (SHA-256, plus Authenticode if signed) before the installer is started by the app itself with UAC.
