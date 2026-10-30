# ΕΝΦΙΑ Pro 2.9.9

## Ελληνικά
- **Ασφάλεια ενημέρωσης κανόνων με Claude:** η αυτόματη ανάλυση τρέχει χωρίς εργαλεία διαδικτύου (`WebFetch`/`WebSearch`), μόνο με τα αρχεία του πακέτου. Αφαιρέθηκε η εγκατάσταση με «λήψη και εκτέλεση script» (`irm | iex`)· ανοίγουν οι επίσημες οδηγίες.
- **Υπολογισμοί:** οι εποχές κανόνων (ΕΝΦΙΑ, κληρονομιές, δωρεές, ΦΜΑ, ΦΠΑ) καλύπτουν ολόκληρη την τελευταία ημέρα, ακόμη κι αν η ημερομηνία έχει ώρα.
- **Δεδομένα αντί για κώδικα:** τα έτη αδιάλειπτης αγροτικής χρήσης (12 ή 15) είναι πλέον στο `rules.json` (`useYears`) — ίδια αποτελέσματα με πριν.
- **Σφάλματα:** η αυτόματη αποθήκευση δείχνει μήνυμα όταν αποτυγχάνει.
- **Έργο:** νέο git αποθετήριο με CI (τεστ σε Windows σε κάθε push), SECURITY.md, πλήρες README με στιγμιότυπα.
- 797 αυτοματοποιημένοι έλεγχοι (3 νέοι). Δεν έχει δοκιμαστεί χειροκίνητα ο installer σε καθαρό σύστημα.

## English
- Safer rules update with Claude: no web tools in the automatic analysis, no download-and-run installer step.
- Rule eras now cover their whole last day even when the date has a time part.
- Years of continuous agricultural use moved from code into `rules.json` (`useYears`), results unchanged.
- Automatic-save failures are now shown instead of being silent.
- New git repository with CI, SECURITY.md and a full README with screenshots. 797 automated tests (3 new). The installer has not been tested by hand on a clean system.

## Αρχεία · Files
| Αρχείο | SHA-256 |
|---|---|
| `EnfiaPro-Setup-2.9.9.exe` | δες `SHA256.txt` |
| `EnfiaPro-2.9.9-source.zip` | δες `SHA256.txt` |

Επαλήθευση: `Get-FileHash .\EnfiaPro-Setup-2.9.9.exe -Algorithm SHA256`
