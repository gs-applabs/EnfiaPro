# ΕΝΦΙΑ Pro — Roadmap μέχρι την πλήρη εφαρμογή

Τελευταία ενημέρωση: 13/10/2026 · Απαιτεί .NET 11 (Desktop Runtime για χρήση, SDK 11 για build) · Έκδοση εφαρμογής 3.1.0 · Κανόνες 2026.64 · 863 τεστ
Κανόνας συντήρησης: ΚΑΘΕ αλλαγή (έκδοση, νόμος, λειτουργία) ενημερώνει αυτό το αρχείο (✅ ολοκληρώθηκε · 🔶 μερικώς · ⬜ εκκρεμεί · ⛔ αδύνατο χωρίς πηγή) και το «Ιστορικό» στο τέλος.

## Ορισμός «πλήρης εφαρμογή»
1. Σωστός φόρος με τον νόμο της ημερομηνίας για ΕΝΦΙΑ, κληρονομιά, δωρεά/γονική παροχή, ΦΜΑ από την αρχή κάθε καθεστώτος που έχει προσβάσιμη πρωτογενή πηγή.
2. Ε9: εισαγωγή/εξαγωγή/εκτύπωση ίδια με το έντυπο ΑΑΔΕ κάθε έτους.
3. Λειτουργία χωρίς διαδίκτυο, με τεκμηρίωση από τις ενσωματωμένες πηγές.
4. Αυτόματος έλεγχος νέων νόμων που ενημερώνει τους κανόνες.
5. Εύχρηστο UI (μενού, παλέτα, πλακίδια, θέματα), εγκατάσταση στα ελληνικά.

## Α. Νομοθεσία / υπολογισμοί
| # | Θέμα | Κατάσταση | Σημείωση / πηγή |
|---|------|-----------|-----------------|
| A1 | ΕΝΦΙΑ 2014–2025 ανά έτος | ✅ | rules `enfiaEras`, ν.4223/2013…ν.4916/2022 |
| A2 | ΕΝΦΙΑ 2026+ (ΚΦΠ ν.5219/2025) | ✅ | |
| A3 | ΕΝΦΙΑ: κενά 2014–15, μεταβατική ζώνη 2022–24 | ✅ | δηλώνονται στο ακίνητο |
| A4 | ΕΝΦΙΑ: απαλλαγές πυρόπληκτων/ειδικών περιοχών ανά έτος | ✅ (2.5.9) | rules `enfiaExemptions` 2014–2027 + καταστροφές από 1.7.2023· παρατάσεις 2024–26 Μάτι/Εύβοια ανεπαλήθευτες |
| A5 | ΕΝΦΙΑ: διατηρητέα/μνημεία | ✅ (2.5.9) | ν.4389/2016, ν.4916/2022, ν.5024/2023, ν.5162/2024 άρθρο 93 (μόνιμα) |
| A6 | Κληρονομιά 2.10.1995–σήμερα | ✅ | 1995–2001 «μη επαληθευμένο» (taxheaven) |
| A7 | Κληρονομιά πριν το 1992 | ✅ 1.6.1979–1991 (2.6.0)· πριν 1.6.1979 ⛔ | πίνακας 6 κατηγοριών ν.δ.118/1973 δεν υλοποιείται |
| A8 | Κληρονομιά/δωρεά: γεωργικά αφορολόγητα | ✅ 1.6.1979–22.4.2010 (2.9.0): Β΄ έκτασης, νέοι αγρότες, Γ΄ πολλαπλάσιο αφορολόγητου/διπλασιασμός tax credit, δωρεές (Β΄)· από 23.4.2010 καταργήθηκαν (ν.3842/2010) | ανεπαλήθευτες οι ενδιάμεσες τροποποιήσεις 1978–1987 του Β΄· η Δ΄ (επιστροφή φόρου συγκληρονόμων) ⬜ |
| A9 | Κληρονομιά: πρώτη κατοικία 2002 (14 εκατ. δρχ.) | ✅ | ν.2961/2001 άρθρο 26 |
| A10 | Κληρονομιά 2010: χρηματικά ποσά 10/20% | ✅ | νέο πεδίο εισόδου |
| A11 | Δωρεές/γονικές 2002–σήμερα | ✅ | μισός φόρος γονικής 2003–2007 |
| A12 | Δωρεές πριν το 2002 | ✅ 1.6.1979–2001 (2.6.0) | πριν 1.6.1979 ⛔ |
| A13 | ΦΜΑ ρυθμοί 1980–σήμερα | ✅ | |
| A14 | ΦΜΑ πρώτη κατοικία από 19.10.2001 | ✅ | |
| A15 | ΦΜΑ πρώτη κατοικία πριν το 2001 | ✅ 14.7.1980–2001: 1980 [ΠΟΛ.218], 5.4.1982 [ν.1249 αρ.40], 1.1.1984 [ν.1473 αρ.15], 24.4.1986 [ν.1591 αρ.14], 1989, 1995, 1998 [ΠΟΛ.1342/1997], 28.12.2000 [ν.2873/2000] | 2.7.3· δεν εντοπίστηκε άλλη τροποποίηση 1986–88 (υπόλοιπο: έλεγχος αν υπάρχει) |
| A16 | ΦΜΑ πριν το 1980 | ✅ 29.10.1950–1980 (2.5.9) | ΑΑΔΕ Ε.2082/2024 υποσημ.36–38: 9% / 11% (Πυροσβεστική) / 3% δήμοι από 1958 |
| A17 | ΦΠΑ αντί ΦΜΑ σε νεόδμητα | ✅ | συντελεστές 2006–σήμερα + αναστολή έως 31.12.2026 (2.5.7)· πηγές δευτερογενείς (stegasi.gov.gr) – επαλήθευση με ΦΕΚ |
| A18 | Έλεγχος ετήσιας ισχύος αντικειμενικών αξιών / τιμών ζώνης ανά έτος | ✅ | rules `objectiveValues` (πάγωμα έως 2026)· προειδοποίηση στον έλεγχο Ε9 |

## Β. Ε9 και δεδομένα
| # | Θέμα | Κατάσταση |
|---|------|-----------|
| B1 | Εισαγωγή/εξαγωγή Excel στη διάταξη Α.1035/2023 | ✅ |
| B2 | Εκτύπωση Ε9 (Α4 σελ.1, Α3 πίνακες) | ✅ |
| B3 | Έντυπα Ε9 ετών ≤2022 (παλαιότερη διάταξη) | 🔶 | προειδοποίηση για κωδικούς που δεν υπάρχουν ≤2022· πλήρης παλαιά διάταξη στηλών ⬜ (χρειάζεται το έντυπο κάθε έτους) |
| B4 | Έλεγχος πληρότητας Ε9 (κοινά λάθη: βοηθητικοί, υπόγεια, όροφος) | ✅ | επεκτάθηκε (ΑΤΑΚ 11 ψηφίων, διπλοί ΑΤΑΚ, κύρια κατοικία, ισχύς ζωνών) |
| B5 | Ε9 ανά έτος: σύγκριση/κωδικοί μεταβολής | ✅ |
| B6 | Βάσεις ζωνών/διοικητικής υπαγωγής/εμπορικών αξιών | 🔶 ζώνες: ΛΥΘΗΚΕ (2.8.0) με ανάκτηση ανά σημείο από τον χάρτη ΑΑΔΕ (maps.gsis.gr/valuemaps) + τοπική cache· διοικητική υπαγωγή και εμπορικότητα ⬜ (το αρχείο ζωνών δεν κατεβαίνει μαζικά) |
| B7 | Αυτόματη εκτίμηση αξιών από τοπογραφικό (κέντρο ΕΓΣΑ87 → ζώνη → αξία → ΕΝΦΙΑ) | ✅ λογική έτοιμη (2.4.5)· εξαρτάται από B6 |
| B8 | Εκτίμηση βάσει ΚΑΕΚ | 🔶 γεωμετρία/εμβαδόν από ανοιχτά δεδομένα Κτηματολογίου (2.5.8)· αξία όχι από ΚΑΕΚ | δεν υπάρχει API· shapefile Περιφέρειας από data.gov.gr |

## Γ. Λειτουργικότητα και UX
| # | Θέμα | Κατάσταση |
|---|------|-----------|
| C1 | Μενού, παλέτα Ctrl+K, συντομεύσεις, πλακίδια | ✅ |
| C2 | Θέματα φωτεινό/σκούρο/sepia/midnight/forest, καθαρά γράμματα | ✅ (sepia/midnight/forest δεν ελέγχθηκαν οπτικά) |
| C3 | Παράθυρα μηνυμάτων με το θέμα της εφαρμογής | ✅ |
| C4 | Αντιγραφή/αποθήκευση/εκτύπωση αποτελεσμάτων | ✅ (ΕΝΦΙΑ, κληρονομιά, δωρεά, ΦΜΑ) |
| C5 | Αυτόματη αποθήκευση στο αρχείο (προαιρετική) + backup | ✅ (να δοκιμαστεί σε πραγματική χρήση) |
| C6 | Αναφορά πελάτη (HTML/PDF) | ✅ | Ctrl+R |
| C7 | Οδηγός «βήμα προς βήμα» για κληρονομιά (κληρονόμοι → μερίδες → φόρος → Ε9) | ✅ | οδηγός 3 βημάτων + «Ακίνητα στον φάκελο (Ε9)» (2.5.7) |
| C8 | Έλεγχος ορθογραφίας/μηνυμάτων σε όλα τα παράθυρα, κομμένες ετικέτες | ✅ κομμένες ετικέτες (τεστ πλάτους, 2.5.8)· ορθογραφία ⬜ χειροκίνητος έλεγχος |
| C9 | Προσβασιμότητα (Tab order, μεγέθη, αντίθεση) | ✅ | ονόματα αναγνώστη οθόνης, τεστ αντίθεσης WCAG 4,5:1 σε όλα τα θέματα, σειρά Tab = οπτική σειρά |
| C10 | Δοκιμές με πραγματικά εκκαθαριστικά ΕΝΦΙΑ (αντιπαραβολή αποτελεσμάτων) | 🔶 (2.6.2) | 9 πραγματικοί προσδιορισμοί ΔΕΔ 2016–2025 + παραδείγματα 2021–22 έγιναν τεστ· ΕΝΦΙΑ οικονομικού έτους με δικά σας εκκαθαριστικά ⬜ |

## Δ. Αυτοματοποίηση νομοθεσίας
| # | Θέμα | Κατάσταση |
|---|------|-----------|
| D1 | Έλεγχος τροποποιήσεων (legalize-gr, ET.gr, Διαύγεια) | ✅ |
| D2 | Εκτός σύνδεσης: παράλειψη ελέγχου, τοπικές πηγές | ✅ |
| D3 | Τοπικές νομικές πηγές (76 έγγραφα: ΦΕΚ, ΠΟΛ, αποφάσεις) με αναζήτηση, προβολή PDF και τεστ κάλυψης | ✅ (2.7.2) |
| D4 | Αυτόματη πρόταση αλλαγής κανόνων από νέο ΦΕΚ (draft rules.json) | 🔶 | δημιουργείται σχέδιο με ενότητες προς έλεγχο· οι νέες τιμές συμπληρώνονται από άνθρωπο |
| D6 | Αυτόματη ανάλυση νέων ΦΕΚ (άρθρο κώδικα, ενέργεια, ποσά, ισχύς, ενότητα κανόνων) | ✅ (2.7.0) | Services/LawAnalyzer.cs, lawWatch.articleMap |
| D7 | Βιβλιοθήκη εγγράφων offline: εισαγωγή PDF, οπτικός έλεγχος, διόρθωση, ελεγμένο, ανάλυση, σχέδιο κανόνων | ✅ (2.7.0) | Services/DocLibrary.cs, SourcesWindow |
| D5 | Δημοσίευση νέας βάσης κανόνων (manifest URL) | 🔶 μηχανισμός υπάρχει, χωρίς server |

## Ε. Ποιότητα / διανομή
| # | Θέμα | Κατάσταση |
|---|------|-----------|
| E1 | Τεστ σεναρίων με χειροκίνητους υπολογισμούς (362) | ✅ |
| E2 | Τεστ δημιουργίας σελίδων (STA) για κάθε view | ✅ |
| E3 | Installer στα ελληνικά + αυτόματη εγκατάσταση .NET 10 | ✅ |
| E4 | Smoke εκκίνηση + screenshots φωτεινό/σκούρο σε κάθε αλλαγή UI | ✅ (πρακτική) |
| E5 | Υπογραφή installer / αυτόματη ενημέρωση εφαρμογής | ⬜ |

Ευρήματα B6 (08/10/2026): (α) όρια δήμων Καλλικράτη: δεν επαληθεύτηκε δωρεάν αρχείο σε ΕΓΣΑ87 (HELIX/data.gov.gr)· υποψήφια πηγή η ΕΛΣΤΑΤ «Ψηφιακά Χαρτογραφικά Υπόβαθρα» – χρειάζεται όνομα/μέγεθος αρχείου και ρητή έγκριση χρήστη πριν από λήψη· (β) ζώνες ΑΑΔΕ: δεν βρέθηκε δημόσιο WMS/WFS/ArcGIS endpoint του valuemaps.gov.gr· προτείνεται έλεγχος από τον χρήστη μέσω F12 → Network ή επίσημο αίτημα προς ΓΓΠΣΨΔ. Τα αρχεία μπαίνουν στους φακέλους Data\zones και Datadmin (ΕΓΣΑ87, όχι WGS84).

## Σειρά προτεραιότητας (επόμενα βήματα)
1. A10 (χρηματικά ποσά 2008–2010) και A8 (μείωση ανηλίκων 1995–2002) — μικρές, με πηγή.
2. A7 (κληρονομιές 1979–1995) — υπάρχει πηγή, μεγάλος όγκος δεδομένων· ανάγνωση με προγραμματικό parser + επαλήθευση αθροιστικής στήλης.
3. C6/C7 (αναφορά πελάτη, οδηγός κληρονομιάς) — μεγαλύτερη αξία για τον τελικό χρήστη.
4. A4/A5 (απαλλαγές ΕΝΦΙΑ), A17 (ΦΠΑ νεόδμητων).
5. C10 (πραγματικά εκκαθαριστικά), B3 (Ε9 ≤2022), E2/E5.
6. ⛔ θέματα: μόνο αν βρεθεί πρωτογενής πηγή ή τη δώσει ο χρήστης.

## Εκτίμηση
- Πλήρης κάλυψη όλων των περιπτώσεων από το 2002 και μετά: ~2–3 εβδομαδιαία όρια.
- Προ-2002 (A7, A8, A9): ~1 όριο για όσα έχουν πηγή· τα ⛔ δεν έχουν ημερομηνία.
- «Τελειωμένη» εφαρμογή δεν υπάρχει (οι νόμοι αλλάζουν)· μετά το πέρας των παραπάνω μένει μόνο συντήρηση μέσω του αυτόματου ελέγχου νομοθεσίας (D1).

## Ιστορικό
- 29/11/2026 · κλάδος opsis-intro (χωρίς αλλαγή έκδοσης, χωρίς release): προαιρετική εισαγωγή μετά την εγκατάσταση (--installer-intro, WebView2, παραλείπεται, όριο 22″) με το δικό της video (Spectrum V2 R5, ψημένες λεζάντες)· αφαίρεση StartupUri.
- 18/12/2026 · R4.1 Closure 09B: άρνηση υπολογισμού ΕΝΦΙΑ για έτη πριν από την αρχή εφαρμογής ή εκτός ημερολογιακού ορίου, σαφής προειδοποίηση ενδεικτικής προβολής πέρα από την κάλυψη αντικειμενικών αξιών, αποφυγή πλασματικού μηδενικού φόρου στον έλεγχο Ε9 μετά από αποτυχία. Διορθώθηκε παρωχημένο μήνυμα ΦΜΑ. Χωρίς αλλαγή συντελεστών.
- 18/12/2026 · R4.1 Closure 09: 971/971 στο 08C. Δοκιμή μετάβασης έκδοσης 3.0.99 (συνθετικό test-only build παλαιού source) → πραγματική έκδοση υποψηφίου → ρητή επανεγκατάσταση, έλεγχος όλων των αναμενόμενων αρχείων, έκδοσης assembly/registry και δεδομένων χρήστη. Νέο CI οπτικών τεκμηρίων πέντε θεμάτων χωρίς εγγραφή στο main.
- 18/12/2026 · R4.1 Closure 08C: σωστή ανάγνωση WGS84 τοπικής cache ανεξάρτητα από εξωτερικό schema ΕΓΣΑ87, ασφαλής ανάγνωση δεκαδικών τιμών, επιβεβαίωση επικαλυπτόμενων ζωνών και προσόψεων. Πέντε νέα test cases.
- 18/12/2026 · R4.1 Closure 08B: προειδοποίηση έτους και πρόσοψης για μη ιστορικό χάρτη, απόρριψη καθυστερημένου αποτελέσματος αν αλλάξει ακίνητο/σημείο/έτος, αποφυγή αυθαίρετης διοικητικής υπαγωγής σε επικαλύψεις ή ελλιπή κάλυψη. Τέσσερα νέα τεστ, χωρίς αλλαγή επίσημων δεδομένων.
- 18/12/2026 · R4.1 Closure 08: 957/957 στο 07B. Cache ζωνών με ακρίβεια ερωτήματος F6, λήξη θετικών/αρνητικών αποτελεσμάτων, σήμανση παλαιών τιμών και επιβεβαίωση, ατομικές εγγραφές, αποφυγή τεχνητών πολυγώνων και ατεκμηρίωτης ελάχιστης τιμής. Δεν άλλαξαν φορολογικοί κανόνες ή επίσημα γεωδεδομένα.
- 18/12/2026 · R4.1 Closure 07B: εντοπίστηκαν επτά επιπλέον αποφάσεις για τα Ε9 2005–2011, περιλαμβανομένου κρατικού αντιγράφου ΦΕΚ Β΄380/2007 (παράρτημα Ε΄). Ενσωματώθηκαν ως ερευνητικές παραπομπές, όχι πιστοποιημένα έντυπα· η οπτική ανάγνωση του παραρτήματος εκκρεμεί.
- 18/12/2026 · R4.1 Closure 07: 955/955 στο 06, οι ερευνητικές παραπομπές διατηρούν τύπο/URL στην αντιγραφή, αποκλείονται από σήμανση πρωτοτύπου και σχέδια κανόνων, δεν προσμετρώνται στην κάλυψη υπολογιστικών πηγών. Ατομική εγγραφή καταλόγου βιβλιοθήκης. Χωρίς αλλαγή φορολογικών κανόνων.
- 18/12/2026 · R4.1 Closure 05–06: 954/954 στο 05B, δοκιμή εγκατάστασης/επιστροφής πακέτου ίδιας έκδοσης και διατήρησης δοκιμαστικού αρχείου. Β3: τέσσερις ιστορικές παραπομπές Ε9 στη βιβλιοθήκη, με σαφή σήμανση μη πιστοποιημένου πρωτοτύπου. Δεν ενεργοποιείται ιστορική διάταξη ούτε αλλάζουν φορολογικοί κανόνες.
- 19/12/2026 · 3.2.0: διόρθωση ανάγνωσης ελληνικών αριθμών (85,5 → 855, 12.000 → 12), διορθώσεις σταθερότητας και απόδοσης· εγκατάσταση/αναβάθμιση/απεγκατάσταση δοκιμασμένες στο Windows Sandbox.
- 26/11/2026 · 3.1.0: η εφαρμογή περνά σε .NET 11 (απαιτεί .NET 11 Desktop Runtime)· προαιρετικά στυλ Opsis.UI 6 (WPF, χωρίς DLL)· νέο README. Χωρίς αλλαγή κανόνων/υπολογισμών· 863 τεστ.
- 19/11/2026 · κλάδος net11: μετάβαση σε .NET 11 (TargetFramework net11.0-windows10.0.19041.0, CI, installer RuntimeMajor 11)· διόρθωση Money.D (στο .NET 11 το (decimal)double δεν στρογγυλεύει πια σε 15 ψηφία)· 863 τεστ ΟΚ· χωρίς αλλαγή έκδοσης.
- 18/11/2026 · 3.0.2: προθεσμίες και υπενθυμίσεις (Ε9 από τους κανόνες, δόσεις ΕΝΦΙΑ, προσωπικές, .ics). Δεν έγιναν A8(Δ΄)/B3/C10: λείπουν επαληθευμένες πηγές.
- 18/11/2026 · 3.0.1: ασφάλεια ενημέρωσης κανόνων (μόνο https, όριο 10 MB, έλεγχος έκδοσης, ατομική εγγραφή), CI permissions: contents: read.
- 11/11/2026 · 3.0.0: ενημέρωση της ίδιας της εφαρμογής (manifest + SHA-256 + Authenticode + UAC, relaunch από Inno Setup) — ΑΝΕΝΕΡΓΗ μέχρι να οριστεί πηγή φιλοξενίας (docs/UPDATE-HOSTING-OPTIONS.md)· 47 τεστ.
- 13/10/2026 · 2.5.3: ΔΙΟΡΘΩΣΗ κλιμάκων 2002 (ευρώ ν.2948/2001), πρώτη κατοικία 2002, αναζήτηση/σύνοψη πίνακα.
- 30/10/2026 · 2.9.9: ασφάλεια ενημέρωσης κανόνων (χωρίς εργαλεία web, χωρίς irm|iex), εποχές κανόνων με ολόκληρη την τελευταία ημέρα, useYears στο rules.json, ορατά σφάλματα αυτόματης αποθήκευσης, 797 τεστ.
- 30/10/2026 · 2.9.8: διόρθωση παγώματος UI στην ανάκτηση ζώνης από ΑΑΔΕ, ταχύτερη πλοήγηση, περιορισμός πακέτων/αντιγράφων, ENFIA_BENCH.
- 30/10/2026 · 2.9.7: ΦΕΚ χωρίς αλλαγή βγαίνουν από τις εκκρεμότητες (σήμανση ειδοποιήσεων + εγγράφων), νέο πλήρες εγχειρίδιο χρήσης.
- 30/10/2026 · 2.9.6: το κουμπί «Εφαρμογή αλλαγών» σταθερά ορατό στο παράθυρο ενημέρωσης κανόνων.
- 30/10/2026 · 2.9.5: ενημέρωση κανόνων με Claude (πακέτο ανάλυσης, patch, έλεγχος, έγκριση, αντίγραφο), EnfiaPro-AI-Update.bat, --ai-package/--ai-import, κανόνες χρήστη vs ενσωματωμένοι, 782 τεστ.
- 21/10/2026 · 2.9.1: 5 νέα χρώματα έμφασης, λίστες πηγών/ιστορικού κανόνων με στήλες, φίλτρο, ενότητες.
- 21/10/2026 · 2.9.0: γεωργικά αφορολόγητα 1979–2010 (κληρονομιές + δωρεές), στήλες ομάδων/tooltips, ρύθμιση online ζώνης, πίνακες ζώνης PDF, αντίγραφο/επαναφορά δεδομένων χρήστη, ENFIA_SHOT, τα τεστ δεν γράφουν στο %APPDATA%· 700 τεστ.
- 20/10/2026 · 2.8.0: γεωργικά αφορολόγητα κληρονομιών 1992–2004 (ν.2065/1992, ν.2520/1997, ν.2873/2000, ν.2961/2001)· τιμή ζώνης online από τον χάρτη ΑΑΔΕ· πηγές ν.2873/2000, ν.2065/1992 άρθ.28/35, πίνακας αποφάσεων ΑΠΑΑ· 685 τεστ.
- 20/10/2026 · 2.7.5: ν.2520/1997 (νέοι αγρότες) στις πηγές μέσω λήψης ΕΤ + OCR της εφαρμογής· ΦΕΚ Α΄52/1979 (που δόθηκε) είναι π.δ. υδρογονανθράκων, όχι φορολογικό· σάρωση όλων των ΦΕΚ Α΄ 1979 δεν βρήκε τον νόμο κλιμάκων 1.6.1979· 83→84 πηγές.
- 20/10/2026 · 2.7.4: OCR ελληνικών (Windows) για σκαναρισμένα ΦΕΚ, ρυθμίσεις εικόνας (φωτεινότητα/αντίθεση/ασπρόμαυρο), «OCR σελίδας», ν.δ.118/1973 (απόσπασμα)· 83 πηγές, 664 τεστ.
- 20/10/2026 · 2.7.3: ΦΜΑ πρώτη κατοικία 14.7.1980–2.1.1989 (4 νέες περίοδοι από ΦΕΚ Α΄127/1984, Α΄50/1986, ν.1249/1982, ΠΟΛ.218/1980)· λήψη ΦΕΚ από ΕΤ στην εφαρμογή· αναπηρία 1984–90 (ΦΕΚ Α΄127/1984, Α΄2/1989)· γονική παροχή από 18.2.1983· 82 πηγές, 651 τεστ.
- 20/10/2026 · 2.7.2: όλες οι πηγές των κανόνων offline (76 έγγραφα: ΚΦΔ, ν.5246/2025, ν.5259/2025, ν.5162/2024, ν.5301/2026, ν.5313/2026, ΠΟΛ 1980–2003, ΔΕΔ, Β΄ ΑΑΔΕ, PDF ΚΦΠ) + τεστ κάλυψης πηγών.
- 20/10/2026 · 2.7.1: τελικός έλεγχος, διόρθωση προειδοποίησης κώδικα, C10 🔶.
- 20/10/2026 · 2.7.0: αυτόματη ανάλυση νέων ΦΕΚ μέσα στην εφαρμογή (D6), βιβλιοθήκη εγγράφων PDF offline με διόρθωση και ανάλυση (D7), έλεγχος 20/10 (Α΄165–168), ΦΠΑ νεόδμητων επιβεβαιωμένο.
- 13/10/2026 · 2.6.5: συμπλήρωση Ιστορικού (ταξινόμηση, νέες εγγραφές), Βοήθειας (κάλυψη ετών, συνιδιοκτησία, έλεγχος νόμων) και Οδηγιών (σειρά 2.6).
- 13/10/2026 · 2.6.4: πλήρης αναλυτική καταγραφή ευρημάτων 2.6.1–2.6.3 στο ιστορικό της εφαρμογής.
- 13/10/2026 · 2.6.3: πλήρης έλεγχος ΚΦΠ με το ΦΕΚ Α΄130/2025, διόρθωση συνιδιοκτησίας ΕΝΦΙΑ (Σ.0,9, Ενότητα Γ΄ στο 100%), ΦΜΑ πρώτη κατοικία 1998–2000 (ΑΥΟ 1997 / ΠΟΛ.1342).
- 13/10/2026 · 2.6.2: ΦΜΑ πρώτη κατοικία 28.12.2000–8.3.2001 (ν.2873/2000), τεστ σύγκρισης με πράξεις ΔΕΔ (ΕΝΦΙΑ 2016/2017/2025), έλεγχος επικολλημένου κειμένου για 1980–2000.
- 13/10/2026 · 2.6.1: μηχανισμός legalize-gr (νέο αποθετήριο legalize-dev, ανίχνευση με λίστα αρχείων, συμπλήρωμα από PDF ET.gr με PDFium όπως το pipeline), ν.5301/2026 άρθρο 33 (προσαύξηση ΕΝΦΙΑ – πλήρης απαγόρευση χρήσης), προειδοποίηση ΕΝΦΙΑ 2027 (ν.5313/2026 άρθρο 128).
- 13/10/2026 · 2.6.0: έλεγχος τροπολογιών (ν.3091/2002 άρθρο 10, Α΄47/2026, ν.1828/1989), κλίμακες 1979–84, ΦΜΑ 1989, πρώτη κατοικία κληρονομιάς 1986–91.
- 13/10/2026 · 2.5.9: A4, A5, A12 (πρωτογενή), A16, A15 (μερικά), γονική παροχή 1998–2001, πρώτη κατοικία κληρονομιάς 1992–2001, τεστ σάρωσης.
- 13/10/2026 · 2.5.8: έρευνα πηγών → κληρονομιές 1984–91, δωρεές 1984–2001, ΦΜΑ πρώτη κατοικία 1990–2001, ΚΑΕΚ→γεωτεμάχιο, C8.
- 13/10/2026 · 2.5.7: A17 ΦΠΑ νεόδμητων, A18 ισχύς ζωνών, B3 (μερικώς), B4, C7 (Ε9), C9, D4 (σχέδιο κανόνων).
- 13/10/2026 · 2.5.6: προσβασιμότητα (ονόματα κουμπιών), έλεγχοι φακέλου Ε9 (B4, C9 🔶).
- 13/10/2026 · 2.5.5: οδηγός κληρονομιάς (C7).
- 13/10/2026 · 2.5.4: τοπογραφικό από DXF/GeoJSON/KML (WGS84→ΕΓΣΑ87 με αντίστροφη Newton), ρυθμίσεις μενού/αυτόματης αποθήκευσης, 390 τεστ.
- 13/10/2026 · 2.5.2: στήλες πίνακα, Ctrl+D, πρόσφατοι φάκελοι, νέοι έλεγχοι Ε9 (B4 🔶→βελτιωμένο), οδηγίες χωρίς ακίνητα.
- 13/10/2026 · 2.5.1: διόρθωση κρασαρίσματος Ctrl+M (NaN στις ρυθμίσεις), γενικός χειριστής σφαλμάτων.
- 13/10/2026 · 2.5.0: Ctrl+M μενού, αναφορά πελάτη, κληρονομιές 1992–2010 (ανήλικοι, χρηματικά, ν.2065/1992), Enter=υπολογισμός, μνήμη παραθύρου.
- 13/10/2026 · 2.4.7: lazy cache ζωνών (local_zones.geojson στο %APPDATA%), δοκιμή. Όρια δήμων ΥΠΕΝ (data.gov.gr dataset gis-ypen-wfd-wms-kallikratikoi_dimoi) κατέβηκαν (Shapefile 6,6 MB, ΕΓΣΑ87 / EPSG:2100) αλλά τα ονόματα (lektiko) είναι αλλοιωμένα στον διακομιστή (�)· υπάρχει μόνο ο κωδικός kalcode → ΔΕΝ ενσωματώθηκαν. Αρχείο στο _staging\. Απαιτείται πίνακας kalcode→όνομα (π.χ. ΕΛΣΤΑΤ).
- 08/10/2026 · 2.4.6: αυτόματη εκτίμηση από τοπογραφικό, διόρθωση εργαλείων (επιλογή ακινήτου/οδηγίες), καταγράφηκε ότι λείπουν τα αρχεία ζωνών/ορίων (B6).
- 08/10/2026 · 2.4.5: Ε9 ανά έτος χωρίς κενή αριστερή στήλη (επιλογέας δήλωσης στην επάνω γραμμή), νέο installer.
- 08/10/2026 · 2.4.5 (κανόνες 2026.45): ΕΝΦΙΑ ανά έτος, διορθώσεις ιστορικών καθεστώτων 2006–2010, κληρονομιές 1995–2001, γονική παροχή, UI (μενού/παλέτα/πλακίδια/θέμα παραθύρων), offline πηγές, αυτόματη αποθήκευση.
- 07/10/2026 · 2.3.6: δωρεές 2002–2008, Ε9 ανά έτος, φόρμα ακινήτου, εκτύπωση Ε9.

### 2026-12-18 — R4.1 focused application closure
- C6/C10: HTML annual comparison explicitly identifies the same-input scenario, retains unavailable-year rows and exposes per-year calculation warnings. Existing tax rules unchanged; Windows CI pending.

- 18/12/2026 · R4.1 C1/C9: exact local gesture admission, no AltGr/Windows/undeclared modifier interception; editor keeps its own shortcuts except explicit save/save-as; repeat protection; command palette accessible keyboard/list interaction. CI pending.

- 18/12/2026 · R4.1 C5: reset customer household/E9 metadata and stale output on new/open; validate malformed project structure before UI changes; unique temporary and flushed atomic project/settings/autosave writes; metadata-only recovery; tests pending.

- 18/12/2026 · R4.1 C5: atomic ZIP export without silent omission, preflight all restore paths (including case-insensitive collisions, traversal and reparse points), per-file atomic restore. Existing overwrite confirmation retained. Three regression tests; whole-archive rollback is not claimed.

- 18/12/2026 · R4.1 ULTRA GIGA ENFIA: updater validates direct manifest inputs and isolates concurrent download attempts; numeric rule-version ordering; ZIP restore stages payloads and originals and rolls back applied files on failure, preserving recovery staging if rollback fails. No tax coefficients changed or distribution enabled; CI pending.

- 18/12/2026 · R4.1 B3/B5: shared current and archived E9 export disclosure for unsupported or unknown form years, validates year, and derives historical header only from stored declaration. Historical layout remains unverified until official specimens are obtained; no new tax rules.

- 18/12/2026 · R4.1 ULTRA GIGA: AI rule installation uses shared update lease, rejects stale reviewed input for active installs and writes backup and rules atomically. Windows lock failure test accepts both documented filesystem exception families while checking restored content. No rule coefficient changes.

<!-- R5-CONTINUITY {"id":"R5-GOV-CONTINUITY-V2-DEV","baseline":"0e51c1524ac07c311c438c4ae94c191705ceca75","requirements":["R45-GOV-01","R45-GOV-04"],"existing":"V1 reusable check 9ea53a9ea823db4dfe0fdef574ff30402bc99c8e; validated V2 c29935ac59491fa303cf9ad36843440a22bdcaed, central run 50835892359 (30 regression cases, both jobs PASS).","delta":"Change only the existing reusable workflow pin to V2; record this exact governance delta in the existing journal.","paths":[".github/workflows/r5-continuity.yml"],"preserve":["Existing application source and branch history","All prior approved requirements, assets and local journals","Native CI, editorial, design and release gates"],"design":"Nonvisual governance-only change; no application or artwork modifications.","tests":"Central V2 30/30 PASS; exact repository invocation pending.","limitations":"Structural validation only; no branch protection or application certification."} -->

<!-- R5-CONTINUITY {"id": "R5-ENFIA-INPUT-VALIDATION-20261223", "baseline": "11d99faecb1e6a34ad2d1679f9b47763750e780a", "requirements": ["EnfiaPro-E01", "EnfiaPro-E02"], "existing": "GreekNumber parser from 3.2.0 (8281d9c); invalid or negative calculator input was silently used as 0.", "delta": "Calculators name the invalid field and do not compute; low-income reduction is not applied while household input is missing or unreadable; residence value is recomputed before it is written to a property.", "paths": ["DonationView.xaml.cs", "E9CheckWindow.cs", "InheritanceView.xaml.cs", "MainWindow.Project.cs", "ResidenceValueWindow.cs", "Services/GreekNumber.cs", "TransactionView.xaml", "TransactionView.xaml.cs", "Ui.cs", "tests/EnfiaPro.Tests/InvalidInputTests.cs"], "preserve": ["Tax rules and coefficients unchanged", "Greek number formats accepted by 3.2.0", "Existing .enfia files and approved assets"], "design": "Red border and tooltip on household fields; plain text message in existing result boxes; no visual redesign.", "tests": "Local Windows: tests/EnfiaPro.Tests 1035/1035, Release build 0 errors.", "limitations": "Not visually reviewed, not installed or certified; no legal validation."} -->

<!-- R5-CONTINUITY {"id": "R5-ENFIA-SAFETY-AUDIT-20261223", "baseline": "9d3709d67cb9f98d749cfca61ffddd26f6eace54", "requirements": ["EnfiaPro-E01", "EnfiaPro-E04"], "existing": "Scheme check existed only for law-alert links; numeric grid converter accepted negative values; library documents were written in place.", "delta": "Zone-table links open only if http(s); negative numbers are rejected in property and heir grids and forms; library documents are written atomically; downloads are capped at 200 MB.", "paths": ["MainWindow.Menu.cs", "MainWindow.xaml.cs", "Services/DocLibrary.cs", "Services/GreekNumber.cs", "Services/LawWatch.cs", "Ui.cs", "tests/EnfiaPro.Tests/GreekNumberTests.cs", "tests/EnfiaPro.Tests/InvalidInputTests.cs"], "preserve": ["Tax rules and coefficients unchanged", "Existing library files and index format"], "design": "Nonvisual except one warning message for a non-web link.", "tests": "Local Windows: tests/EnfiaPro.Tests 1041/1041.", "limitations": "No legal validation; not certification."} -->

<!-- R5-CONTINUITY {"id": "R5-ENFIA-LAWCARD-WORDING-20261223", "baseline": "8b01e13efe33f78dcb8d92cd06feaa7f09e78928", "requirements": ["EnfiaPro-E04"], "existing": "Law card showed an adjective meaning uncontrollable when no law check had run.", "delta": "Card now says the check has not been run.", "paths": ["DashboardView.cs", "tests/EnfiaPro.Tests/ViewConstructionTests.cs"], "preserve": ["Tax rules and coefficients unchanged", "Existing library files and index format"], "design": "Text only.", "tests": "Local Windows: tests/EnfiaPro.Tests 1041/1041; wording found in Sandbox screenshots of 8b01e13.", "limitations": "No legal validation; not certification."} -->

<!-- R5-CONTINUITY {"id": "R5-ENFIA-LAW-A184-A188-20261223", "baseline": "92d99e706420f44a1a3f3aacd09ba0dc7dca85f4", "requirements": ["EnfiaPro-E01", "EnfiaPro-E04"], "existing": "28 pending law alerts: FEK up to 21/12/2026 not yet reflected in rules 2026.64.", "delta": "Rules 2026.65: small-village limits 2000/2200 from 2027 (second property flag), 15% transfer tax for non-EU home buyers from 1/7/2027, VAT suspension to 31/12/2027, E9 amnesty note, crypto note from 2027, offline excerpts of A184 and A188, reviewed markers.", "paths": ["Data/rules.json", "Data/sources/FEK-A-184-2026-sel.md", "Data/sources/FEK-A-188-2026-sel.md", "Data/sources/index.json", "MainWindow.Project.cs", "Models/Models.cs", "PropertyForm.cs", "Services/Calculator.cs", "Services/DonationCalculator.cs", "Services/E9Audit.cs", "Services/InheritanceCalculator.cs", "Services/Rules.cs", "Services/TransactionTax.cs", "TransactionView.xaml", "TransactionView.xaml.cs", "tests/EnfiaPro.Tests/CalculationTests.cs", "tests/EnfiaPro.Tests/Law2026Tests.cs", "tests/EnfiaPro.Tests/ScenarioTests.cs"], "preserve": ["Earlier years unchanged", "Jurisdiction and year specific calculations", "Uncertainty stated where the MIDA deadline is unknown"], "design": "One checkbox in the property form and one in the transfer view.", "tests": "Local Windows 1048/1048; law check with new rules returns 0 pending.", "limitations": "Sources read from the official FEK PDFs by the assistant; no independent legal review."} -->

<!-- R5-CONTINUITY {"id": "R5-ENFIA-RELEASE-330-20261223", "baseline": "351d50a8ea8f89ac033d681efaa86316c9c2b8ae", "requirements": ["EnfiaPro-E01"], "existing": "Version 3.2.0 released; rules 2026.65 and fixes not released.", "delta": "Version 3.3.0, release notes and documentation; release requested by the owner.", "paths": ["Data/docs/changelog.md", "ENFIA_PROJECT_CONTEXT.md", "EnfiaPro.csproj", "HANDOFF.md", "README.md", "docs/RELEASE-3.3.0.md", "installer/EnfiaPro.iss"], "preserve": ["Existing releases untouched", "Unsigned installer by owner decision"], "design": "Version text only.", "tests": "Local Windows 1048/1048; installer build; Sandbox and CI reported separately.", "limitations": "Sources read from the official FEK PDFs by the assistant; no independent legal review."} -->

<!-- R5-CONTINUITY {"id": "R5-ENFIA-ANALYSIS-20261224", "baseline": "f3671ba9e24acbbf256edf55042e59cdf36b0e3f", "requirements": ["ENF-01", "ENF-02", "ENF-03", "EnfiaPro-E07"], "existing": "E9 comparisons, one calculator, yearly snapshots, legal document library.", "delta": "Year-to-year tax reconciliation, scenarios, multi-year consistency, property-to-document links, evidence pack, optional project password, multi-file E9 import review, coverage table.", "paths": ["AnalysisWindow.cs", "CHANGELOG.md", "E9YearsView.cs", "MainWindow.Menu.cs", "MainWindow.Project.cs", "MainWindow.xaml", "Models/Models.cs", "Services/Analysis.cs", "Services/Dossier.cs", "Services/ProjectFile.cs", "docs/R5-COVERAGE-ENFIA.md", "tests/EnfiaPro.Tests/AnalysisTests.cs", "tests/EnfiaPro.Tests/ProjectSafetyTests.cs"], "preserve": ["No second tax engine", "Calculator and rules unchanged", "E9 export layout unchanged"], "design": "New window with existing theme brushes and controls; no new graphics.", "tests": "Local Windows 1059/1059; Sandbox UI run reported separately.", "limitations": "No legal acceptance, no real assessment comparison, no independent security review; Linux port not started; scenario map comparison and in-document redaction missing."} -->

<!-- R5-CONTINUITY {"id": "R5-ENFIA-WINDOW-THEME-20261224", "baseline": "4b49aa909953a64790f17942cfc1a9916ec939bf", "requirements": ["EnfiaPro-E07"], "existing": "Windows without a per-window theme showed combo boxes without a frame (also in released 3.3.0).", "delta": "Every window takes the application theme on load; the settings save button keeps its accent emphasis.", "paths": ["App.xaml.cs", "SettingsWindow.xaml", "CHANGELOG.md", "docs/R5-COVERAGE-ENFIA.md"], "preserve": ["Theme choice and colours unchanged", "No new graphics"], "design": "One class handler in the existing application startup; standard Fluent accent button style.", "tests": "Local Windows 1059/1059; Sandbox light and dark: settings tabs and command palette.", "limitations": "About and other secondary windows not inspected visually after the change; no release."} -->

### 29/12/2026 — Συμφιλίωση R5 / Release 3.3.0 / OPSIS.UI Stable
Ο κλάδος `r5/enfia-pro` περιέχει τις αλλαγές της δημοσιευμένης 3.3.0 και τις μεταγενέστερες αλλαγές ανάλυσης, φακέλου και Fluent UI. Διατηρούνται αυτούσιες. Μεταφέρεται μόνο η ήδη πιστοποιημένη εξάρτηση WPF 0.7.0 από `82512cf`, με SHA-256 2361d9aa10c08faa7d6854e59b11920e846f85728e69803839940984b201fa51 και αμετάβλητο ABI 0.6.1.0. Η προηγούμενη πιστοποίηση 52061137700 αφορά το παλαιότερο commit, όχι τον παρόντα συνδυασμό. Η νέα μεταγλώττιση, οι δοκιμές και η εγκατάσταση εκκρεμούν. Καμία αλλαγή φορολογικών κανόνων, έκδοσης διανομής ή δημοσίευσης.
<!-- R5-CONTINUITY {"id":"R5-ENF-UI070-RECONCILE-20261229","baseline":"3a2c43403e858c62d48d109c0a6880a2c3d8115b","requirements":["CORE-04","ENF-01","ENF-02","ENF-03"],"paths":["EnfiaPro.csproj","libs/Opsis.UI.Wpf.dll","libs/Opsis.UI.Wpf.manifest.json"],"existing":"R5 lane contains release 3.3.0 and newer source; stable UI adoption exists on divergent older lane 82512cf","delta":"Transfer exact stable WPF blobs and hash guard to R5 lane only","design":"Preserve all newer UI and tax source; ABI unchanged; no new feature engine","tests":"Exact source diff and blob identity check; new normal build and tests pending","preserve":["Release tag 3.3.0","All R5 analysis and project source","Law rules and installer","Existing rollback and candidate gates"],"limitations":"No new CI, installation, legal or physical visual acceptance"} -->
