# Αναφορά ελέγχου — Opsis, OpsisNewsCrawler, waveframe (22/10/2026)

Μηχάνημα δοκιμών: Windows 11 build 26300 (26H2), 6 πυρήνες, WebView2 155. Patches: `patches/*.patch`.

## 1. Τι ελέγχθηκε και με ποιον τρόπο
| Έλεγχος | Αποτέλεσμα |
|---|---|
| Build Opsis / Crawler / waveframe | 0 σφάλματα |
| Unit tests | Opsis 39/39, Crawler 94/94, νέο plugin 22/22 |
| waveframe smoke test | OK (και μετά τις αλλαγές) |
| Πραγματικό wallpaper πάνω στο desktop (Waves, Weather, Video H.264) | Ορατό και στα 3 (σύγκριση pixels πριν/μετά, screenshots) |
| Καιρός | API Open-Meteo/wttr.in OK. Overlay ώρας/θερμοκρασίας/πόλης ορατό |
| Low-end προσομοίωση (2 πυρήνες ×0,5, 3 GB) | Αρχικός κώδικας: CPU 22,8 %, 653 MB. Νέος: 22 %, 615 MB. Καμία επιδείνωση |
| Plugin μέσω του πραγματικού PluginHost | Φορτώνει (σελίδα, tray, About) |

## 2. Προβλήματα που βρέθηκαν και διορθώθηκαν
**Opsis**
1. `SendToBack()` σε raised desktop (Win11 24H2+) έβαζε το wallpaper κάτω από το WorkerW των Windows. Τώρα `KeepBehindIcons` με σωστό z-order, όπως στον μηχανισμό του Lively (δική μου υλοποίηση, όχι αντιγραφή GPL κώδικα).
2. Το 0x052C στελνόταν σε κάθε attach/settle-recheck και ξαναδημιουργούσε το WorkerW. Τώρα μία φορά και μόνο αν λείπει.
3. **Flicker**: το wallpaper εξαφανιζόταν ~1 s ενώ έτρεχαν τα settle re-checks (SetParent/style κάθε 1,5 s). Το attach είναι πλέον idempotent. Επαληθεύτηκε: σταθερό 22 s χωρίς πτώση.
4. WebView2: αποτυχία εκκίνησης ήταν σιωπηλή και εμφανιζόταν μαύρο παράθυρο. Τώρα καταγράφεται, δεν αποκαλύπτεται μαύρο παράθυρο, γίνεται retry. Το αποτυχημένο environment δεν μένει cached. Reload σε crash GPU/renderer.
5. Flicker UI: κεντρικό `Flicker.Attach/BatchRedraw` (double buffering σε όλα τα windows/containers, χωρίς ενδιάμεσα repaints στις αλλαγές σελίδας/θέματος).
6. Νέο `Opsis.exe --diag [--show-desktop]`: αναφορά Windows/WebView2/δέντρο Progman/πραγματικό τεστ wallpaper/καιρός/plugins.
7. Πλήρης διαφάνεια widgets: το νέο System Monitor σέβεται το Transparent mode (μόνο πληροφορίες, χωρίς κουτί).
8. System Monitor ξανασχεδιασμένος: tiles με χρώμα ανά μέτρηση + sparkline ιστορικού (2 λεπτά), προσαρμογή σε μέγεθος.
9. Διακοσμητικά animations 3× πιο αραιά σε Low tier.

**OpsisNewsCrawler**: το Low tier του Opsis δεν έφτανε ποτέ στο plugin (το contract του repo δεν είχε `IPluginProfileAware`). Προστέθηκε· σε Low: scroll 33 ms αντί 15, taskbar poll 90 ms αντί 30 (ίδια ορατή ταχύτητα, time-based scroll).

**waveframe**: διαρροή AudioContext (δεν έκλειναν: το Chromium έχει όριο, το loudness normalization θα αποτύγχανε σιωπηλά), loop 60 fps για hue-rotate ολόκληρου canvas (τώρα ~15 fps και όχι όταν είναι κρυμμένο), χωρίς `render-process-gone`/`will-navigate`/permission handlers (προστέθηκαν· επιτρέπεται μόνο μικρόφωνο).

## 3. Νέο plugin: Opsis Appearance
Αλλάζει την εμφάνιση των ίδιων των Windows: αυτόματο Light/Dark με ανατολή/δύση (Αθήνα by default) ή σταθερές ώρες, accent (presets, custom, από wallpaper), στοίχιση taskbar, Search/Task View/Widgets, διαφάνειες, έτοιμες εμφανίσεις, αποθήκευση δικών σου, και πλήρης επαναφορά των αρχικών τιμών (αντίγραφο στην πρώτη αλλαγή). Μόνο HKCU. Εγκατάσταση: `plugins-src/OpsisAppearance/install.ps1`.

## 4. Όρια της επαλήθευσης (ειλικρινά)
- Οι εγγραφές registry του plugin δοκιμάστηκαν με ψεύτικο registry (22 τεστ). Στο πραγματικό registry επαληθεύτηκε μόνο η ανάγνωση: το sandbox των εργαλείων μου μπλοκάρει εγγραφές HKCU και δεν το παρέκαμψα για να μην αλλάξω τις ρυθμίσεις σου. Δοκίμασέ το πρώτα με «Επαναφορά» διαθέσιμη.
- Η αναφορά σου «δεν δουλεύει ο καιρός/τα wallpapers» **δεν αναπαράχθηκε** εδώ: τα 3 modes φαίνονται σωστά. Οι διορθώσεις z-order/idempotent/WebView2 είναι σκλήρυνση για άλλα Windows 11 25H2+ μηχανήματα. Αν συνεχίζει στο δικό σου, τρέξε `Opsis.exe --diag --show-desktop` και στείλε το `%AppData%\Opsis\diagnostics.txt`.
- Δεν δοκιμάστηκαν: πολλαπλές οθόνες, auto-hide taskbar, HEVC/AV1 video, πραγματικά low-end μηχανήματα.
- Τα accent χρώματα του Windows (`AccentPalette`) είναι best-effort: αν κάποιο build τα αναγεννά, η εφαρμογή θα φαίνεται μερικώς.

## 5. Προτάσεις (δεν υλοποιήθηκαν)
**Opsis**: (α) πιστοποιητικό code signing (το μόνο πραγματικό fix για false positives AV), (β) το GPU row του sysmon χρησιμοποιεί LibreHardwareMonitor: σε Low tier να είναι opt-in, (γ) `WallpaperSettings.Load()` διαβάζει δίσκο σε κάθε κλήση του bridge: cache με FileSystemWatcher, (δ) sidebar/σελίδες: virtualization για μεγάλες λίστες, (ε) per-pixel alpha (UpdateLayeredWindow) για widgets ώστε να υπάρχει ημιδιαφάνεια αντί color-key, (στ) ενοποίηση ~40 `catch {}` που καταπίνουν σφάλματα σε log, (ζ) CI με `dotnet test` + `--diag` smoke.
**Crawler**: κοινό `HttpClient` (σήμερα ~10 σημεία κάνουν `new HttpClient`), ETag/If-Modified-Since στα RSS για λιγότερη κίνηση, cap στο favicon cache.
**waveframe**: Web Worker για decode/loudness, `backgroundThrottling` έλεγχος όταν παίζει στο παρασκήνιο, auto-update με υπογραφή, μετάφραση των νέων strings στις υπόλοιπες γλώσσες.
