# ΕΝΦΙΑ Pro 3.0.0

## Ελληνικά
- **Ενημέρωση της ίδιας της εφαρμογής** (Ρυθμίσεις → Ενημέρωση · Βοήθεια → «Έλεγχος ενημερώσεων της εφαρμογής…»). **Ανενεργή μέχρι να οριστεί πηγή** (manifest JSON: https, κοινόχρηστος φάκελος ή τοπικό αρχείο)· δεν υπάρχει token στην εφαρμογή. Επιλογές φιλοξενίας: `docs/UPDATE-HOSTING-OPTIONS.md`.
- Ασύγχρονος έλεγχος (δεν παγώνει το UI), αυτόματα μόνο αν ενεργοποιηθεί (≤1/24ώρες), παράθυρο Εγκατάσταση τώρα / Αργότερα / Παράλειψη έκδοσης.
- Λήψη σε προσωρινό φάκελο, SHA-256 (δύο φορές, κλειδωμένο αρχείο) + WinVerifyTrust αν υπάρχει υπογραφή· σε αναντιστοιχία δεν εκτελείται τίποτα. Εκτέλεση του installer με UAC από την ίδια την εφαρμογή (χωρίς PowerShell/Bypass), επανεκκίνηση από τον Inno Setup, `last-update.log`.
- Αρίθμηση: 2.9.9 → 3.0.0 (κανόνας minor/patch 0–9). 845 αυτοματοποιημένοι έλεγχοι (48 νέοι).

## English
- Self-update of the app (Settings → Update). Disabled until a source is configured (manifest JSON on https / shared folder / local file); no token is embedded. SHA-256 (twice, locked file) + Authenticode if signed; nothing runs on a mismatch; installer started with UAC by the app itself (no PowerShell), relaunch via Inno Setup, `last-update.log`.
- Not tested: a real end-to-end install on a clean system; the popup was not exercised against a live source.

| Αρχείο · File | SHA-256 |
|---|---|
| `EnfiaPro-Setup-3.0.0.exe` | `d30c3393f525bbf62e0ae4d628ef1c5b157fd88ada7de6dab30f5dee8fd5f397` |
