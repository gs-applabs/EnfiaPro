# ΕΝΦΙΑ Pro 3.1.0

## Ελληνικά
- **Μετάβαση σε .NET 11.** Η εφαρμογή απαιτεί Microsoft .NET 11 Desktop Runtime (ο installer το κατεβάζει αυτόματα αν λείπει).
- Δεν αλλάζει κανένας κανόνας ή υπολογισμός. Εσωτερικά: ρητή στρογγυλοποίηση double→decimal (το .NET 11 άλλαξε τη μετατροπή) ώστε τα ποσά να βγαίνουν όπως πριν· 863 αυτοματοποιημένοι έλεγχοι.
- Περιλαμβάνει τα 3.0.0–3.0.2 (ενημέρωση της εφαρμογής με ρυθμιζόμενη πηγή, ασφάλεια ενημέρωσης κανόνων, προθεσμίες και υπενθυμίσεις).
- Προαιρετικά στυλ Opsis.UI 6 (WPF, χωρίς DLL), χωρίς αλλαγή της εμφάνισης· νέο README με πλήρη παρουσίαση.
- Ο installer ακολουθεί το σκούρο/φωτεινό θέμα των Windows (νέα έκδοση του αρχείου εγκατάστασης, ίδιος αριθμός έκδοσης).
- Δεν δοκιμάστηκε: πλήρης εγκατάσταση σε καθαρά Windows.

## English
- **Moved to .NET 11.** Requires the Microsoft .NET 11 Desktop Runtime (the installer downloads it if missing).
- No rule or calculation changed. Internally: explicit double→decimal rounding (.NET 11 changed the conversion) so amounts are identical; 863 automated tests.
- Includes 3.0.0–3.0.2 (self-update with a configurable source, safer rules update, deadlines and reminders).
- Optional Opsis.UI 6 styles (WPF, no DLL), no visual change; new README.
- The installer follows the Windows dark/light theme (rebuilt installer, same version number).
- Not tested: a full install on a clean Windows system.
