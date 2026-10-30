; *** Inno Setup version 6.5.0+ Greek messages ***
; Πλήρης ελληνική μετάφραση για τον installer του ΕΝΦΙΑ Pro (βασισμένη στο Default.isl).
; Σημείωση: σε μηνύματα χωρίς τελεία δεν προστίθεται τελεία, γιατί την προσθέτει αυτόματα ο Inno Setup.

[LangOptions]
LanguageName=Ελληνικά
LanguageID=$0408
LanguageCodePage=1253

[Messages]

; *** Τίτλοι εφαρμογής
SetupAppTitle=Εγκατάσταση
SetupWindowTitle=Εγκατάσταση - %1
UninstallAppTitle=Απεγκατάσταση
UninstallAppFullTitle=Απεγκατάσταση του %1

; *** Γενικά
InformationTitle=Πληροφορίες
ConfirmTitle=Επιβεβαίωση
ErrorTitle=Σφάλμα

; *** Μηνύματα SetupLdr
SetupLdrStartupMessage=Θα εγκατασταθεί το %1. Θέλετε να συνεχίσετε;
LdrCannotCreateTemp=Δεν ήταν δυνατή η δημιουργία προσωρινού αρχείου. Η εγκατάσταση τερματίστηκε
LdrCannotExecTemp=Δεν ήταν δυνατή η εκτέλεση αρχείου στον προσωρινό φάκελο. Η εγκατάσταση τερματίστηκε
HelpTextNote=

; *** Σφάλματα εκκίνησης
LastErrorMessage=%1.%n%nΣφάλμα %2: %3
SetupFileMissing=Το αρχείο %1 λείπει από τον φάκελο εγκατάστασης. Διορθώστε το πρόβλημα ή αποκτήστε νέο αντίγραφο του προγράμματος.
SetupFileCorrupt=Τα αρχεία εγκατάστασης είναι κατεστραμμένα. Αποκτήστε νέο αντίγραφο του προγράμματος.
SetupFileCorruptOrWrongVer=Τα αρχεία εγκατάστασης είναι κατεστραμμένα ή δεν είναι συμβατά με αυτή την έκδοση του προγράμματος εγκατάστασης. Διορθώστε το πρόβλημα ή αποκτήστε νέο αντίγραφο του προγράμματος.
InvalidParameter=Στη γραμμή εντολών δόθηκε μη έγκυρη παράμετρος:%n%n%1
SetupAlreadyRunning=Η εγκατάσταση εκτελείται ήδη.
WindowsVersionNotSupported=Αυτό το πρόγραμμα δεν υποστηρίζει την έκδοση των Windows που εκτελείται στον υπολογιστή σας.
WindowsServicePackRequired=Αυτό το πρόγραμμα απαιτεί %1 Service Pack %2 ή νεότερο.
NotOnThisPlatform=Αυτό το πρόγραμμα δεν θα εκτελεστεί σε %1.
OnlyOnThisPlatform=Αυτό το πρόγραμμα πρέπει να εκτελεστεί σε %1.
OnlyOnTheseArchitectures=Αυτό το πρόγραμμα μπορεί να εγκατασταθεί μόνο σε εκδόσεις των Windows για τις εξής αρχιτεκτονικές επεξεργαστή:%n%n%1
WinVersionTooLowError=Αυτό το πρόγραμμα απαιτεί %1 έκδοση %2 ή νεότερη.
WinVersionTooHighError=Αυτό το πρόγραμμα δεν μπορεί να εγκατασταθεί σε %1 έκδοση %2 ή νεότερη.
AdminPrivilegesRequired=Πρέπει να έχετε συνδεθεί ως διαχειριστής για να εγκαταστήσετε αυτό το πρόγραμμα.
PowerUserPrivilegesRequired=Πρέπει να έχετε συνδεθεί ως διαχειριστής ή μέλος της ομάδας Power Users για να εγκαταστήσετε αυτό το πρόγραμμα.
SetupAppRunningError=Η εγκατάσταση εντόπισε ότι το %1 εκτελείται αυτή τη στιγμή.%n%nΚλείστε όλα τα παράθυρά του και πατήστε ΟΚ για να συνεχίσετε ή Άκυρο για έξοδο.
UninstallAppRunningError=Η απεγκατάσταση εντόπισε ότι το %1 εκτελείται αυτή τη στιγμή.%n%nΚλείστε όλα τα παράθυρά του και πατήστε ΟΚ για να συνεχίσετε ή Άκυρο για έξοδο.

; *** Ερωτήσεις εκκίνησης
PrivilegesRequiredOverrideTitle=Επιλογή τρόπου εγκατάστασης
PrivilegesRequiredOverrideInstruction=Επιλέξτε τρόπο εγκατάστασης
PrivilegesRequiredOverrideText1=Το %1 μπορεί να εγκατασταθεί για όλους τους χρήστες (απαιτεί δικαιώματα διαχειριστή) ή μόνο για εσάς.
PrivilegesRequiredOverrideText2=Το %1 μπορεί να εγκατασταθεί μόνο για εσάς ή για όλους τους χρήστες (απαιτεί δικαιώματα διαχειριστή).
PrivilegesRequiredOverrideAllUsers=Εγκατάσταση για &όλους τους χρήστες
PrivilegesRequiredOverrideAllUsersRecommended=Εγκατάσταση για &όλους τους χρήστες (συνιστάται)
PrivilegesRequiredOverrideCurrentUser=Εγκατάσταση μόνο για &εμένα
PrivilegesRequiredOverrideCurrentUserRecommended=Εγκατάσταση μόνο για &εμένα (συνιστάται)

; *** Σφάλματα
ErrorCreatingDir=Η εγκατάσταση δεν μπόρεσε να δημιουργήσει τον φάκελο "%1"
ErrorTooManyFilesInDir=Δεν ήταν δυνατή η δημιουργία αρχείου στον φάκελο "%1" επειδή περιέχει πάρα πολλά αρχεία

; *** Κοινά μηνύματα οδηγού
ExitSetupTitle=Έξοδος από την εγκατάσταση
ExitSetupMessage=Η εγκατάσταση δεν ολοκληρώθηκε. Αν βγείτε τώρα, το πρόγραμμα δεν θα εγκατασταθεί.%n%nΜπορείτε να εκτελέσετε ξανά την εγκατάσταση αργότερα για να την ολοκληρώσετε.%n%nΝα γίνει έξοδος;
AboutSetupMenuItem=&Σχετικά με την εγκατάσταση...
AboutSetupTitle=Σχετικά με την εγκατάσταση
AboutSetupMessage=%1 έκδοση %2%n%3%n%n%1 ιστοσελίδα:%n%4
AboutSetupNote=
TranslatorNote=

; *** Κουμπιά
ButtonBack=< &Πίσω
ButtonNext=&Επόμενο >
ButtonInstall=&Εγκατάσταση
ButtonOK=ΟΚ
ButtonCancel=Άκυρο
ButtonYes=&Ναι
ButtonYesToAll=Ναι σε &όλα
ButtonNo=&Όχι
ButtonNoToAll=Όχι &σε όλα
ButtonFinish=&Τέλος
ButtonBrowse=&Αναζήτηση...
ButtonWizardBrowse=Α&ναζήτηση...
ButtonNewFolder=&Δημιουργία νέου φακέλου

; *** Επιλογή γλώσσας
SelectLanguageTitle=Επιλογή γλώσσας εγκατάστασης
SelectLanguageLabel=Επιλέξτε τη γλώσσα που θα χρησιμοποιηθεί κατά την εγκατάσταση.

; *** Κοινό κείμενο οδηγού
ClickNext=Πατήστε Επόμενο για να συνεχίσετε ή Άκυρο για έξοδο από την εγκατάσταση.
BeveledLabel=
BrowseDialogTitle=Αναζήτηση φακέλου
BrowseDialogLabel=Επιλέξτε έναν φάκελο από την παρακάτω λίστα και πατήστε ΟΚ.
NewFolderName=Νέος φάκελος

; *** Σελίδα καλωσορίσματος
WelcomeLabel1=Καλώς ήρθατε στον οδηγό εγκατάστασης του [name]
WelcomeLabel2=Ο οδηγός θα εγκαταστήσει το [name/ver] στον υπολογιστή σας.%n%nΣυνιστάται να κλείσετε όλες τις άλλες εφαρμογές πριν συνεχίσετε.

; *** Σελίδα κωδικού
WizardPassword=Κωδικός πρόσβασης
PasswordLabel1=Αυτή η εγκατάσταση προστατεύεται με κωδικό πρόσβασης.
PasswordLabel3=Πληκτρολογήστε τον κωδικό και πατήστε Επόμενο για να συνεχίσετε. Οι κωδικοί διακρίνουν κεφαλαία και πεζά.
PasswordEditLabel=&Κωδικός:
IncorrectPassword=Ο κωδικός που πληκτρολογήσατε δεν είναι σωστός. Δοκιμάστε ξανά.

; *** Άδεια χρήσης
WizardLicense=Άδεια χρήσης
LicenseLabel=Διαβάστε τις παρακάτω σημαντικές πληροφορίες πριν συνεχίσετε.
LicenseLabel3=Διαβάστε την παρακάτω άδεια χρήσης. Πρέπει να αποδεχτείτε τους όρους της πριν συνεχίσετε με την εγκατάσταση.
LicenseAccepted=&Αποδέχομαι τους όρους της άδειας χρήσης
LicenseNotAccepted=&Δεν αποδέχομαι τους όρους της άδειας χρήσης

; *** Σελίδες πληροφοριών
WizardInfoBefore=Πληροφορίες
InfoBeforeLabel=Διαβάστε τις παρακάτω σημαντικές πληροφορίες πριν συνεχίσετε.
InfoBeforeClickLabel=Όταν είστε έτοιμοι να συνεχίσετε, πατήστε Επόμενο.
WizardInfoAfter=Πληροφορίες
InfoAfterLabel=Διαβάστε τις παρακάτω σημαντικές πληροφορίες πριν συνεχίσετε.
InfoAfterClickLabel=Όταν είστε έτοιμοι να συνεχίσετε, πατήστε Επόμενο.

; *** Στοιχεία χρήστη
WizardUserInfo=Στοιχεία χρήστη
UserInfoDesc=Πληκτρολογήστε τα στοιχεία σας.
UserInfoName=&Όνομα χρήστη:
UserInfoOrg=&Οργανισμός:
UserInfoSerial=&Σειριακός αριθμός:
UserInfoNameRequired=Πρέπει να πληκτρολογήσετε όνομα.

; *** Επιλογή φακέλου προορισμού
WizardSelectDir=Επιλογή φακέλου εγκατάστασης
SelectDirDesc=Πού θέλετε να εγκατασταθεί το [name];
SelectDirLabel3=Το [name] θα εγκατασταθεί στον παρακάτω φάκελο.
SelectDirBrowseLabel=Για να συνεχίσετε, πατήστε Επόμενο. Αν θέλετε να επιλέξετε διαφορετικό φάκελο, πατήστε Αναζήτηση.
DiskSpaceGBLabel=Απαιτούνται τουλάχιστον [gb] GB ελεύθερου χώρου στον δίσκο.
DiskSpaceMBLabel=Απαιτούνται τουλάχιστον [mb] MB ελεύθερου χώρου στον δίσκο.
CannotInstallToNetworkDrive=Η εγκατάσταση δεν μπορεί να γίνει σε δίσκο δικτύου.
CannotInstallToUNCPath=Η εγκατάσταση δεν μπορεί να γίνει σε διαδρομή UNC.
InvalidPath=Πρέπει να δώσετε πλήρη διαδρομή με γράμμα δίσκου, για παράδειγμα:%n%nC:\APP%n%nή διαδρομή UNC της μορφής:%n%n\\server\share
InvalidDrive=Ο δίσκος ή το κοινόχρηστο UNC που επιλέξατε δεν υπάρχει ή δεν είναι προσβάσιμο. Επιλέξτε άλλο.
DiskSpaceWarningTitle=Ανεπαρκής χώρος στον δίσκο
DiskSpaceWarning=Η εγκατάσταση απαιτεί τουλάχιστον %1 KB ελεύθερου χώρου, αλλά ο επιλεγμένος δίσκος διαθέτει μόνο %2 KB.%n%nΘέλετε να συνεχίσετε παρ' όλα αυτά;
DirNameTooLong=Το όνομα ή η διαδρομή του φακέλου είναι πολύ μεγάλη.
InvalidDirName=Το όνομα του φακέλου δεν είναι έγκυρο.
BadDirName32=Τα ονόματα φακέλων δεν μπορούν να περιέχουν κανέναν από τους παρακάτω χαρακτήρες:%n%n%1
DirExistsTitle=Ο φάκελος υπάρχει
DirExists=Ο φάκελος:%n%n%1%n%nυπάρχει ήδη. Θέλετε να γίνει εγκατάσταση σε αυτόν τον φάκελο;
DirDoesntExistTitle=Ο φάκελος δεν υπάρχει
DirDoesntExist=Ο φάκελος:%n%n%1%n%nδεν υπάρχει. Θέλετε να δημιουργηθεί;

; *** Επιλογή στοιχείων
WizardSelectComponents=Επιλογή στοιχείων
SelectComponentsDesc=Ποια στοιχεία θέλετε να εγκατασταθούν;
SelectComponentsLabel2=Επιλέξτε τα στοιχεία που θέλετε να εγκατασταθούν και αποεπιλέξτε όσα δεν θέλετε. Πατήστε Επόμενο όταν είστε έτοιμοι να συνεχίσετε.
FullInstallation=Πλήρης εγκατάσταση
CompactInstallation=Συμπαγής εγκατάσταση
CustomInstallation=Προσαρμοσμένη εγκατάσταση
NoUninstallWarningTitle=Τα στοιχεία υπάρχουν
NoUninstallWarning=Η εγκατάσταση εντόπισε ότι τα παρακάτω στοιχεία είναι ήδη εγκατεστημένα στον υπολογιστή σας:%n%n%1%n%nΗ αποεπιλογή τους δεν θα τα απεγκαταστήσει.%n%nΘέλετε να συνεχίσετε;
ComponentSize1=%1 KB
ComponentSize2=%1 MB
ComponentsDiskSpaceGBLabel=Η τρέχουσα επιλογή απαιτεί τουλάχιστον [gb] GB χώρου στον δίσκο.
ComponentsDiskSpaceMBLabel=Η τρέχουσα επιλογή απαιτεί τουλάχιστον [mb] MB χώρου στον δίσκο.

; *** Επιλογή πρόσθετων εργασιών
WizardSelectTasks=Επιλογή πρόσθετων εργασιών
SelectTasksDesc=Ποιες πρόσθετες εργασίες θέλετε να εκτελεστούν;
SelectTasksLabel2=Επιλέξτε τις πρόσθετες εργασίες που θέλετε να εκτελέσει η εγκατάσταση κατά την εγκατάσταση του [name] και πατήστε Επόμενο.

; *** Επιλογή φακέλου μενού Έναρξη
WizardSelectProgramGroup=Επιλογή φακέλου μενού Έναρξη
SelectStartMenuFolderDesc=Πού θέλετε να τοποθετηθούν οι συντομεύσεις του προγράμματος;
SelectStartMenuFolderLabel3=Οι συντομεύσεις του προγράμματος θα δημιουργηθούν στον παρακάτω φάκελο του μενού Έναρξη.
SelectStartMenuFolderBrowseLabel=Για να συνεχίσετε, πατήστε Επόμενο. Αν θέλετε να επιλέξετε διαφορετικό φάκελο, πατήστε Αναζήτηση.
MustEnterGroupName=Πρέπει να πληκτρολογήσετε όνομα φακέλου.
GroupNameTooLong=Το όνομα ή η διαδρομή του φακέλου είναι πολύ μεγάλη.
InvalidGroupName=Το όνομα του φακέλου δεν είναι έγκυρο.
BadGroupName=Το όνομα του φακέλου δεν μπορεί να περιέχει κανέναν από τους παρακάτω χαρακτήρες:%n%n%1
NoProgramGroupCheck2=&Να μη δημιουργηθεί φάκελος στο μενού Έναρξη

; *** Έτοιμο για εγκατάσταση
WizardReady=Έτοιμο για εγκατάσταση
ReadyLabel1=Η εγκατάσταση είναι έτοιμη να ξεκινήσει την εγκατάσταση του [name] στον υπολογιστή σας.
ReadyLabel2a=Πατήστε Εγκατάσταση για να συνεχίσετε ή Πίσω αν θέλετε να ελέγξετε ή να αλλάξετε κάποια ρύθμιση.
ReadyLabel2b=Πατήστε Εγκατάσταση για να συνεχίσετε.
ReadyMemoUserInfo=Στοιχεία χρήστη:
ReadyMemoDir=Φάκελος εγκατάστασης:
ReadyMemoType=Τύπος εγκατάστασης:
ReadyMemoComponents=Επιλεγμένα στοιχεία:
ReadyMemoGroup=Φάκελος μενού Έναρξη:
ReadyMemoTasks=Πρόσθετες εργασίες:

; *** Λήψη αρχείων
DownloadingLabel2=Λήψη αρχείων...
ButtonStopDownload=&Διακοπή λήψης
StopDownload=Είστε βέβαιοι ότι θέλετε να διακόψετε τη λήψη;
ErrorDownloadAborted=Η λήψη ακυρώθηκε
ErrorDownloadFailed=Η λήψη απέτυχε: %1 %2
ErrorDownloadSizeFailed=Η λήψη του μεγέθους απέτυχε: %1 %2
ErrorProgress=Μη έγκυρη πρόοδος: %1 από %2
ErrorFileSize=Μη έγκυρο μέγεθος αρχείου: αναμενόταν %1, βρέθηκε %2

; *** Αποσυμπίεση
ExtractingLabel=Αποσυμπίεση αρχείων...
ButtonStopExtraction=&Διακοπή αποσυμπίεσης
StopExtraction=Είστε βέβαιοι ότι θέλετε να διακόψετε την αποσυμπίεση;
ErrorExtractionAborted=Η αποσυμπίεση ακυρώθηκε
ErrorExtractionFailed=Η αποσυμπίεση απέτυχε: %1

; *** Λεπτομέρειες σφαλμάτων αρχείου
ArchiveIncorrectPassword=Ο κωδικός δεν είναι σωστός
ArchiveIsCorrupted=Το αρχείο είναι κατεστραμμένο
ArchiveUnsupportedFormat=Η μορφή του αρχείου δεν υποστηρίζεται

; *** Προετοιμασία εγκατάστασης
WizardPreparing=Προετοιμασία εγκατάστασης
PreparingDesc=Η εγκατάσταση προετοιμάζεται για να εγκαταστήσει το [name] στον υπολογιστή σας.
PreviousInstallNotCompleted=Η εγκατάσταση ή η αφαίρεση ενός προηγούμενου προγράμματος δεν ολοκληρώθηκε. Πρέπει να κάνετε επανεκκίνηση του υπολογιστή για να ολοκληρωθεί.%n%nΜετά την επανεκκίνηση, εκτελέστε ξανά την εγκατάσταση για να ολοκληρωθεί η εγκατάσταση του [name].
CannotContinue=Η εγκατάσταση δεν μπορεί να συνεχιστεί. Πατήστε Άκυρο για έξοδο.
ApplicationsFound=Οι παρακάτω εφαρμογές χρησιμοποιούν αρχεία που πρέπει να ενημερωθούν. Συνιστάται να επιτρέψετε στην εγκατάσταση να τις κλείσει αυτόματα.
ApplicationsFound2=Οι παρακάτω εφαρμογές χρησιμοποιούν αρχεία που πρέπει να ενημερωθούν. Συνιστάται να επιτρέψετε στην εγκατάσταση να τις κλείσει αυτόματα. Μετά την ολοκλήρωση, η εγκατάσταση θα προσπαθήσει να τις επανεκκινήσει.
CloseApplications=&Αυτόματο κλείσιμο των εφαρμογών
DontCloseApplications=&Να μην κλείσουν οι εφαρμογές
ErrorCloseApplications=Η εγκατάσταση δεν μπόρεσε να κλείσει αυτόματα όλες τις εφαρμογές. Συνιστάται να κλείσετε όλες τις εφαρμογές που χρησιμοποιούν αρχεία προς ενημέρωση πριν συνεχίσετε.
PrepareToInstallNeedsRestart=Η εγκατάσταση πρέπει να κάνει επανεκκίνηση του υπολογιστή. Μετά την επανεκκίνηση, εκτελέστε ξανά την εγκατάσταση για να ολοκληρωθεί η εγκατάσταση του [name].%n%nΘέλετε να γίνει επανεκκίνηση τώρα;

; *** Εγκατάσταση
WizardInstalling=Εγκατάσταση
InstallingLabel=Περιμένετε όσο γίνεται η εγκατάσταση του [name] στον υπολογιστή σας.

; *** Ολοκλήρωση
FinishedHeadingLabel=Ολοκλήρωση του οδηγού εγκατάστασης του [name]
FinishedLabelNoIcons=Η εγκατάσταση του [name] στον υπολογιστή σας ολοκληρώθηκε.
FinishedLabel=Η εγκατάσταση του [name] στον υπολογιστή σας ολοκληρώθηκε. Μπορείτε να εκκινήσετε την εφαρμογή από τις συντομεύσεις που δημιουργήθηκαν.
ClickFinish=Πατήστε Τέλος για έξοδο από την εγκατάσταση.
FinishedRestartLabel=Για να ολοκληρωθεί η εγκατάσταση του [name], πρέπει να γίνει επανεκκίνηση του υπολογιστή. Θέλετε να γίνει τώρα;
FinishedRestartMessage=Για να ολοκληρωθεί η εγκατάσταση του [name], πρέπει να γίνει επανεκκίνηση του υπολογιστή.%n%nΘέλετε να γίνει τώρα;
ShowReadmeCheck=Ναι, θέλω να δω το αρχείο README
YesRadio=&Ναι, επανεκκίνηση του υπολογιστή τώρα
NoRadio=&Όχι, θα κάνω επανεκκίνηση αργότερα
RunEntryExec=Εκτέλεση του %1
RunEntryShellExec=Προβολή του %1

; *** Επόμενος δίσκος
ChangeDiskTitle=Η εγκατάσταση χρειάζεται τον επόμενο δίσκο
SelectDiskLabel2=Εισαγάγετε τον δίσκο %1 και πατήστε ΟΚ.%n%nΑν τα αρχεία αυτού του δίσκου βρίσκονται σε διαφορετικό φάκελο από τον εμφανιζόμενο, πληκτρολογήστε τη σωστή διαδρομή ή πατήστε Αναζήτηση.
PathLabel=&Διαδρομή:
FileNotInDir2=Το αρχείο "%1" δεν βρέθηκε στο "%2". Εισαγάγετε τον σωστό δίσκο ή επιλέξτε άλλον φάκελο.
SelectDirectoryLabel=Καθορίστε τη θέση του επόμενου δίσκου.

; *** Μηνύματα φάσης εγκατάστασης
SetupAborted=Η εγκατάσταση δεν ολοκληρώθηκε.%n%nΔιορθώστε το πρόβλημα και εκτελέστε ξανά την εγκατάσταση.
AbortRetryIgnoreSelectAction=Επιλογή ενέργειας
AbortRetryIgnoreRetry=&Δοκιμή ξανά
AbortRetryIgnoreIgnore=&Παράβλεψη του σφάλματος και συνέχεια
AbortRetryIgnoreCancel=Ακύρωση εγκατάστασης
RetryCancelSelectAction=Επιλογή ενέργειας
RetryCancelRetry=&Δοκιμή ξανά
RetryCancelCancel=Άκυρο

; *** Μηνύματα κατάστασης
StatusClosingApplications=Κλείσιμο εφαρμογών...
StatusCreateDirs=Δημιουργία φακέλων...
StatusExtractFiles=Αποσυμπίεση αρχείων...
StatusDownloadFiles=Λήψη αρχείων...
StatusCreateIcons=Δημιουργία συντομεύσεων...
StatusCreateIniEntries=Δημιουργία εγγραφών INI...
StatusCreateRegistryEntries=Δημιουργία εγγραφών μητρώου...
StatusRegisterFiles=Καταχώριση αρχείων...
StatusSavingUninstall=Αποθήκευση πληροφοριών απεγκατάστασης...
StatusRunProgram=Ολοκλήρωση εγκατάστασης...
StatusRestartingApplications=Επανεκκίνηση εφαρμογών...
StatusRollback=Αναίρεση αλλαγών...

; *** Σφάλματα
ErrorInternal2=Εσωτερικό σφάλμα: %1
ErrorFunctionFailedNoCode=Η λειτουργία %1 απέτυχε
ErrorFunctionFailed=Η λειτουργία %1 απέτυχε· κωδικός %2
ErrorFunctionFailedWithMessage=Η λειτουργία %1 απέτυχε· κωδικός %2.%n%3
ErrorExecutingProgram=Δεν ήταν δυνατή η εκτέλεση του αρχείου:%n%1

; *** Σφάλματα μητρώου
ErrorRegOpenKey=Σφάλμα ανοίγματος κλειδιού μητρώου:%n%1\%2
ErrorRegCreateKey=Σφάλμα δημιουργίας κλειδιού μητρώου:%n%1\%2
ErrorRegWriteKey=Σφάλμα εγγραφής στο κλειδί μητρώου:%n%1\%2

; *** Σφάλματα INI
ErrorIniEntry=Σφάλμα δημιουργίας εγγραφής INI στο αρχείο "%1".

; *** Σφάλματα αντιγραφής αρχείων
FileAbortRetryIgnoreSkipNotRecommended=&Παράλειψη αυτού του αρχείου (δεν συνιστάται)
FileAbortRetryIgnoreIgnoreNotRecommended=&Παράβλεψη του σφάλματος και συνέχεια (δεν συνιστάται)
SourceIsCorrupted=Το αρχείο προέλευσης είναι κατεστραμμένο
SourceDoesntExist=Το αρχείο προέλευσης "%1" δεν υπάρχει
SourceVerificationFailed=Ο έλεγχος του αρχείου προέλευσης απέτυχε: %1
VerificationSignatureDoesntExist=Το αρχείο υπογραφής "%1" δεν υπάρχει
VerificationSignatureInvalid=Το αρχείο υπογραφής "%1" δεν είναι έγκυρο
VerificationKeyNotFound=Το αρχείο υπογραφής "%1" χρησιμοποιεί άγνωστο κλειδί
VerificationFileNameIncorrect=Το όνομα του αρχείου είναι εσφαλμένο
VerificationFileTagIncorrect=Η ετικέτα του αρχείου είναι εσφαλμένη
VerificationFileSizeIncorrect=Το μέγεθος του αρχείου είναι εσφαλμένο
VerificationFileHashIncorrect=Το hash του αρχείου είναι εσφαλμένο
ExistingFileReadOnly2=Το υπάρχον αρχείο δεν μπόρεσε να αντικατασταθεί επειδή είναι μόνο για ανάγνωση.
ExistingFileReadOnlyRetry=&Αφαίρεση του χαρακτηριστικού «μόνο για ανάγνωση» και δοκιμή ξανά
ExistingFileReadOnlyKeepExisting=&Διατήρηση του υπάρχοντος αρχείου
ErrorReadingExistingDest=Παρουσιάστηκε σφάλμα κατά την ανάγνωση του υπάρχοντος αρχείου:
FileExistsSelectAction=Επιλογή ενέργειας
FileExists2=Το αρχείο υπάρχει ήδη.
FileExistsOverwriteExisting=&Αντικατάσταση του υπάρχοντος αρχείου
FileExistsKeepExisting=&Διατήρηση του υπάρχοντος αρχείου
FileExistsOverwriteOrKeepAll=&Να γίνει το ίδιο στις επόμενες συγκρούσεις
ExistingFileNewerSelectAction=Επιλογή ενέργειας
ExistingFileNewer2=Το υπάρχον αρχείο είναι νεότερο από αυτό που προσπαθεί να εγκαταστήσει η εγκατάσταση.
ExistingFileNewerOverwriteExisting=&Αντικατάσταση του υπάρχοντος αρχείου
ExistingFileNewerKeepExisting=&Διατήρηση του υπάρχοντος αρχείου (συνιστάται)
ExistingFileNewerOverwriteOrKeepAll=&Να γίνει το ίδιο στις επόμενες συγκρούσεις
ErrorChangingAttr=Παρουσιάστηκε σφάλμα κατά την αλλαγή των χαρακτηριστικών του υπάρχοντος αρχείου:
ErrorCreatingTemp=Παρουσιάστηκε σφάλμα κατά τη δημιουργία αρχείου στον φάκελο προορισμού:
ErrorReadingSource=Παρουσιάστηκε σφάλμα κατά την ανάγνωση του αρχείου προέλευσης:
ErrorCopying=Παρουσιάστηκε σφάλμα κατά την αντιγραφή αρχείου:
ErrorDownloading=Παρουσιάστηκε σφάλμα κατά τη λήψη αρχείου:
ErrorExtracting=Παρουσιάστηκε σφάλμα κατά την αποσυμπίεση αρχείου:
ErrorReplacingExistingFile=Παρουσιάστηκε σφάλμα κατά την αντικατάσταση του υπάρχοντος αρχείου:
ErrorRestartReplace=Το RestartReplace απέτυχε:
ErrorRenamingTemp=Παρουσιάστηκε σφάλμα κατά τη μετονομασία αρχείου στον φάκελο προορισμού:
ErrorRegisterServer=Δεν ήταν δυνατή η καταχώριση του DLL/OCX: %1
ErrorRegSvr32Failed=Το RegSvr32 απέτυχε με κωδικό εξόδου %1
ErrorRegisterTypeLib=Δεν ήταν δυνατή η καταχώριση της βιβλιοθήκης τύπων: %1

; *** Ονόματα απεγκατάστασης
UninstallDisplayNameMark=%1 (%2)
UninstallDisplayNameMarks=%1 (%2, %3)
UninstallDisplayNameMark32Bit=32-bit
UninstallDisplayNameMark64Bit=64-bit
UninstallDisplayNameMarkAllUsers=Όλοι οι χρήστες
UninstallDisplayNameMarkCurrentUser=Τρέχων χρήστης

; *** Σφάλματα μετά την εγκατάσταση
ErrorOpeningReadme=Παρουσιάστηκε σφάλμα κατά το άνοιγμα του αρχείου README.
ErrorRestartingComputer=Η εγκατάσταση δεν μπόρεσε να κάνει επανεκκίνηση του υπολογιστή. Κάντε το χειροκίνητα.

; *** Μηνύματα απεγκατάστασης
UninstallNotFound=Το αρχείο "%1" δεν υπάρχει. Η απεγκατάσταση δεν είναι δυνατή.
UninstallOpenError=Το αρχείο "%1" δεν ήταν δυνατό να ανοιχτεί. Η απεγκατάσταση δεν είναι δυνατή
UninstallUnsupportedVer=Το αρχείο καταγραφής απεγκατάστασης "%1" έχει μορφή που δεν αναγνωρίζεται από αυτή την έκδοση. Η απεγκατάσταση δεν είναι δυνατή
UninstallUnknownEntry=Στο αρχείο καταγραφής απεγκατάστασης βρέθηκε άγνωστη εγγραφή (%1)
ConfirmUninstall=Είστε βέβαιοι ότι θέλετε να αφαιρέσετε πλήρως το %1 και όλα τα στοιχεία του;
UninstallOnlyOnWin64=Αυτή η εγκατάσταση μπορεί να απεγκατασταθεί μόνο σε 64-bit Windows.
OnlyAdminCanUninstall=Αυτή η εγκατάσταση μπορεί να απεγκατασταθεί μόνο από χρήστη με δικαιώματα διαχειριστή.
UninstallStatusLabel=Περιμένετε όσο αφαιρείται το %1 από τον υπολογιστή σας.
UninstalledAll=Το %1 αφαιρέθηκε επιτυχώς από τον υπολογιστή σας.
UninstalledMost=Η απεγκατάσταση του %1 ολοκληρώθηκε.%n%nΜερικά στοιχεία δεν ήταν δυνατό να αφαιρεθούν. Μπορείτε να τα αφαιρέσετε χειροκίνητα.
UninstalledAndNeedsRestart=Για να ολοκληρωθεί η απεγκατάσταση του %1, πρέπει να γίνει επανεκκίνηση του υπολογιστή.%n%nΘέλετε να γίνει τώρα;
UninstallDataCorrupted=Το αρχείο "%1" είναι κατεστραμμένο. Η απεγκατάσταση δεν είναι δυνατή

; *** Φάση απεγκατάστασης
ConfirmDeleteSharedFileTitle=Αφαίρεση κοινόχρηστου αρχείου;
ConfirmDeleteSharedFile2=Το σύστημα υποδεικνύει ότι το παρακάτω κοινόχρηστο αρχείο δεν χρησιμοποιείται πλέον από κανένα πρόγραμμα. Θέλετε η απεγκατάσταση να το αφαιρέσει;%n%nΑν κάποιο πρόγραμμα το χρησιμοποιεί ακόμα και αφαιρεθεί, μπορεί να μη λειτουργεί σωστά. Αν δεν είστε βέβαιοι, επιλέξτε Όχι. Η παραμονή του αρχείου στο σύστημα δεν προκαλεί βλάβη.
SharedFileNameLabel=Όνομα αρχείου:
SharedFileLocationLabel=Θέση:
WizardUninstalling=Κατάσταση απεγκατάστασης
StatusUninstalling=Απεγκατάσταση του %1...

; *** Λόγοι αποτροπής τερματισμού
ShutdownBlockReasonInstallingApp=Εγκατάσταση του %1.
ShutdownBlockReasonUninstallingApp=Απεγκατάσταση του %1.

[CustomMessages]

NameAndVersion=%1 έκδοση %2
AdditionalIcons=Πρόσθετες συντομεύσεις:
CreateDesktopIcon=Δημιουργία συντόμευσης στην &επιφάνεια εργασίας
CreateQuickLaunchIcon=Δημιουργία συντόμευσης &Γρήγορης εκκίνησης
ProgramOnTheWeb=%1 στο διαδίκτυο
UninstallProgram=Απεγκατάσταση του %1
LaunchProgram=Εκκίνηση του %1
AssocFileExtension=&Συσχέτιση του %1 με την επέκταση αρχείων %2
AssocingFileExtension=Συσχέτιση του %1 με την επέκταση αρχείων %2...
AutoStartProgramGroupDescription=Εκκίνηση:
AutoStartProgram=Αυτόματη εκκίνηση του %1
AddonHostProgramNotFound=Το %1 δεν βρέθηκε στον φάκελο που επιλέξατε.%n%nΘέλετε να συνεχίσετε παρ' όλα αυτά;
