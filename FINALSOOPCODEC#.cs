using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
class Program
{
    // [OOP - POLYMORPHISM: subtype polymorphism] A List<User> can hold Admin and StandardUser objects.
    // Both derived types can be accessed through the same base type.
    public static List<User> users = new List<User>();
    public static List<DocumentType> documentTypes = new List<DocumentType>();
    public static List<PrerequisiteRule> rules = new List<PrerequisiteRule>();
    public static List<GoalChecklist> presets = new List<GoalChecklist>();
    public static List<SystemLog> systemLogs = new List<SystemLog>();
    static void Main()
    {
        string exitMessage = "Thanks for using InOrder.";
        try
        {
            ConsoleUi.beginSession();
            ConsoleUi.loading();
            loadStartingData();
            runMainMenu();
        }
        catch (EndOfStreamException)
        {
            exitMessage = "Input ended. Exiting InOrder.";
        }
        finally
        {
            ConsoleUi.endSession();
        }
        Console.WriteLine(exitMessage);
    }
    static void runMainMenu()
    {
        while (true)
        {
            ConsoleUi.heading("Main menu");
            int choice = Input.showMenu("Exit", "Log in", "Sign up (standard account)");
            if (choice == 0)
            {
                return;
            }
            else if (choice == 1)
            {
                // [OOP - POLYMORPHISM: base-class reference] logIn() returns a User that may be either derived type.
                User user = logIn();
                if (user != null)
                {
                    // [OOP NOTE] This role check and explicit casting select the menu manually; this is not method overriding.
                    if (user.getIsAdmin())
                    {
                        Admin admin = (Admin)user;
                        admin.displayAdminMenu();      // flowchart Z
                    }
                    else
                    {
                        StandardUser standardUser = (StandardUser)user;
                        standardUser.displayMenu();    // flowchart A
                    }
                }
            }
            else if (choice == 2)
            {
                signUp();
            }
        }
    }
    static void signUp()
    {
        StandardUser newUser = new StandardUser();
        newUser.register();
        // register() leaves the user ID at 0 if the person said no or the input was invalid.
        if (newUser.getUserID() != 0)
        {
            users.Add(newUser);
        }
    }
    static User logIn()
    {
        ConsoleUi.heading("Log in");
        string loginName = Input.readRequired("Username or admin ID: ");
        User foundUser = null;
        // [OOP - POLYMORPHISM: subtype polymorphism] The same User reference type handles both account types.
        foreach (User user in users)
        {
            if (user.matchesLogin(loginName))
            {
                foundUser = user;
                break;
            }
        }
        string password = Input.readSecret("Password: ");
        ConsoleUi.loading();
        if (foundUser != null && foundUser.login(password))
        {
            return foundUser;
        }
        SystemLog failedLog = new SystemLog("Error", "Sign-in attempt failed.", "Authentication");
        failedLog.saveLog();
        ConsoleUi.heading("Log in");
        ConsoleUi.error("Unable to sign in.");
        // Flowchart: Forgot password? -> input backup key
        if (Input.confirm("Reset your password using a backup key?"))
        {
            if (foundUser != null)
            {
                foundUser.resetPassword();
            }
            else
            {
                ConsoleUi.heading("Password recovery");
                Input.readSecret("Backup key: ");
                SystemLog recoveryLog = new SystemLog("Error", "Password recovery attempt failed.", "Authentication");
                recoveryLog.saveLog();
                ConsoleUi.error("Unable to reset the password with that key.");
            }
        }
        return null;
    }
    // Finds a document type by name. If it is new, it is added to the list.
    public static DocumentType getDocumentType(string name)
    {
        foreach (DocumentType type in documentTypes)
        {
            if (Input.sameText(type.getDocumentTypeName(), name))
            {
                return type;
            }
        }
        DocumentType newType = new DocumentType(documentTypes.Count + 1, name, "", 5);
        documentTypes.Add(newType);
        return newType;
    }
    // Finds a document type by name. If it is new, makes one but does NOT add it to the list.
    public static DocumentType findDocumentType(string name)
    {
        foreach (DocumentType type in documentTypes)
        {
            if (Input.sameText(type.getDocumentTypeName(), name))
            {
                return type;
            }
        }
        return new DocumentType(0, name, "", 5);
    }
    // Starting presets, one sample rule, and demo accounts for both roles.
    static void loadStartingData()
    {
        DocumentType postalId = getDocumentType("Postal ID");
        DocumentType birthCertificate = getDocumentType("PSA Birth Certificate");
        rules.Add(new PrerequisiteRule(1, postalId, birthCertificate, "Sample Postal ID prerequisite."));
        GoalChecklist passport = new GoalChecklist(1, "Passport", "Prepare a passport application.");
        passport.updateChecklist(new string[] { "PSA Birth Certificate", "Valid ID", "Application Form / Appointment" });
        presets.Add(passport);
        GoalChecklist license = new GoalChecklist(2, "Driver's License", "Prepare a driver's license application.");
        license.updateChecklist(new string[] { "PSA Birth Certificate / Valid ID", "Medical Certificate", "Practical Driving Course Certificate" });
        presets.Add(license);
        GoalChecklist nbi = new GoalChecklist(3, "NBI Clearance", "Prepare an NBI clearance application.");
        nbi.updateChecklist(new string[] { "2 Valid IDs", "Online Application Reference", "Clearance Fee" });
        presets.Add(nbi);
        // [OOP - POLYMORPHISM: subtype polymorphism] Different derived objects are added to the same List<User>.
        users.Add(new Admin(900000001, "admin", "admin123", "123456"));
        users.Add(new StandardUser(100000001, "demo1", "demo123", "987654"));
        users.Add(new StandardUser(100000002, "demo2", "demo143", "765431"));
        users.Add(new StandardUser(100000003, "demo3", "demo345", "765432"));
    }
}
// [OOP - ABSTRACTION] Abstract base class: represents shared account data and behavior.
// User cannot be instantiated directly; concrete subclasses represent specific account roles.
abstract class User
{
    // [OOP - ENCAPSULATION] Private account fields cannot be accessed directly by other classes.
    // Credentials are stored internally as hashes and are managed through account methods.
    private int userID;
    private string username;
    private string password;      // saved as "salt:hash", never the real password
    private bool hasConsent;
    private bool isAdmin;
    private const int BackupKeyLength = 6;
    private string backupKey;     // saved as a hash
    private bool isActive;
    private DateTime creationDate;
    // Empty user. register() fills it in.
    // [OOP - POLYMORPHISM: constructor overloading] Parameterless User constructor.
    protected User()
    {
        isActive = true;
        creationDate = DateTime.Today;
    }
    // Ready-made user (used for the demo accounts).
    // [OOP - POLYMORPHISM: constructor overloading] Same constructor name, different parameter list.
    protected User(int userID, string username, string password, string backupKey, bool isAdmin)
    {
        this.userID = userID;
        this.username = username;
        this.hasConsent = true;
        this.isAdmin = isAdmin;
        this.isActive = true;
        this.creationDate = DateTime.Today;
        saveCredentials(password, backupKey);
    }
    // ----- getters -----
    // [OOP - ENCAPSULATION] Public getters provide access to selected private account fields.
    public int getUserID() { return userID; }
    public string getUsername() { return username; }
    public bool getIsAdmin() { return isAdmin; }
    public bool getIsActive() { return isActive; }
    public DateTime getCreationDate() { return creationDate; }
    public void register()
    {
        ConsoleUi.heading("Sign up / Data privacy consent");
        ConsoleUi.line("Data Privacy Act of 2012 (Republic Act No. 10173)");
        ConsoleUi.line();
        ConsoleUi.line("InOrder uses your account details, vault entries, and goal checklists");
        ConsoleUi.line("to run your account. It keeps these in memory until the program closes.");
        ConsoleUi.line("Your password and backup key are stored as hashes.");
        ConsoleUi.line("Administrators can view system events and anonymous usage totals.");
        if (!Input.confirm("Do you consent to this use of your data?"))
        {
            return;
        }
        ConsoleUi.heading("Sign up / Account details");
        string newUsername = Input.readRequired("Choose a username: ");
        foreach (User existing in Program.users)
        {
            if (existing.matchesLogin(newUsername))
            {
                ConsoleUi.error("That username is unavailable.");
                return;
            }
        }
        string newPassword = readNewPassword();
        string newBackupKey = generateBackupKey();
        username = newUsername;
        userID = generateUserID();
        hasConsent = true;
        ConsoleUi.loading();
        saveCredentials(newPassword, newBackupKey);
        ConsoleUi.heading("Sign up / Backup key");
        ConsoleUi.success("Account created. User ID: " + userID);
        ConsoleUi.line("Save this single-use backup key: " + newBackupKey);
    }
    public bool matchesLogin(string loginName)
    {
        return Input.sameText(username, loginName) ||
            (isAdmin && loginName == userID.ToString(CultureInfo.InvariantCulture));
    }
    // Flowchart: Input user details -> Valid?
    // [OOP - ABSTRACTION] Callers use login() without needing to know how credentials are verified.
    public bool login(string enteredPassword)
    {
        if (isActive && hasConsent && validateCredentials(enteredPassword))
        {
            return true;
        }
        return false;
    }
    public void logout()
    {
        ConsoleUi.heading("Log out");
        ConsoleUi.success("Signed out of " + username + ".");
    }
    public void changePassword()
    {
        ConsoleUi.heading("Change password");
        string current = Input.readSecret("Current password: ");
        if (!validateCredentials(current))
        {
            ConsoleUi.error("Unable to verify your current password.");
            return;
        }
        updatePassword();
    }
    // Flowchart: Forgot Password? -> Input Backup Key -> Correct Key? -> Insert new Password
    public void resetPassword()
    {
        ConsoleUi.heading("Password recovery");
        string enteredKey = Input.readSecret("Backup key: ").Trim();
        if (!isActive || !hasConsent || !verifyBackupKey(enteredKey))
        {
            SystemLog log = new SystemLog("Error", "Password recovery attempt failed.", "Authentication");
            log.saveLog();
            ConsoleUi.error("Unable to reset the password with that key.");
            return;
        }
        updatePassword();
    }
    protected void deactivate()
    {
        isActive = false;
    }
    // ----- private helpers -----
    // [OOP - ENCAPSULATION / ABSTRACTION] Private helper hides internal password verification.
    private bool validateCredentials(string enteredPassword)
    {
        string[] parts = password.Split(':');
        byte[] salt = Convert.FromBase64String(parts[0]);
        string enteredHash = hashPassword(enteredPassword, salt);
        return enteredHash == parts[1];
    }
    private bool verifyBackupKey(string enteredKey)
    {
        return enteredKey.Length == BackupKeyLength && hashBackupKey(enteredKey) == backupKey;
    }
    private int generateUserID()
    {
        int newID = 100000001;
        bool idUsed = true;
        while (idUsed)
        {
            idUsed = false;
            foreach (User existing in Program.users)
            {
                if (existing.getUserID() == newID)
                {
                    idUsed = true;
                }
            }
            if (idUsed)
            {
                newID++;
            }
        }
        return newID;
    }
    private string generateBackupKey()
    {
        // Each of the 32 symbols has an equal chance for a random byte.
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        byte[] bytes = makeRandomBytes(BackupKeyLength);
        char[] key = new char[BackupKeyLength];
        for (int i = 0; i < key.Length; i++)
        {
            key[i] = alphabet[bytes[i] % alphabet.Length];
        }
        return new string(key);
    }
    private bool validateNewPassword(string newPassword)
    {
        return !string.IsNullOrWhiteSpace(newPassword);
    }
    private string readNewPassword()
    {
        string errorMessage = null;
        while (true)
        {
            // Redraw the password step before showing the reason for a retry.
            ConsoleUi.heading("Create a password");
            if (errorMessage != null)
            {
                ConsoleUi.error(errorMessage);
            }
            else
            {
                ConsoleUi.line("Enter a non-empty password.");
            }
            string newPassword = Input.readSecret("New password: ");
            if (!validateNewPassword(newPassword))
            {
                errorMessage = "Password cannot be empty.";
                continue;
            }
            string confirmation = Input.readSecret("Confirm password: ", ConsoleColor.Green);
            if (newPassword == confirmation)
            {
                return newPassword;
            }
            errorMessage = "The passwords did not match.";
        }
    }
    // Used by changePassword() and resetPassword(): new password and a new backup key.
    private void updatePassword()
    {
        string newPassword = readNewPassword();
        string newBackupKey;
        do
        {
            newBackupKey = generateBackupKey();
        } while (verifyBackupKey(newBackupKey));
        ConsoleUi.loading();
        saveCredentials(newPassword, newBackupKey);
        ConsoleUi.heading("Password recovery / Backup key");
        ConsoleUi.success("Password updated.");
        ConsoleUi.line("Save this single-use backup key: " + newBackupKey);
    }
    // The real password and key are never stored. Only a salted hash is.
    // [OOP - ENCAPSULATION / ABSTRACTION] Credential storage and hashing are internal implementation details.
    private void saveCredentials(string newPassword, string newBackupKey)
    {
        byte[] salt = makeRandomBytes(16);
        password = Convert.ToBase64String(salt) + ":" + hashPassword(newPassword, salt);
        backupKey = hashBackupKey(newBackupKey);
    }
    private string hashPassword(string text, byte[] salt)
    {
        Rfc2898DeriveBytes hasher = new Rfc2898DeriveBytes(text, salt, 600000, HashAlgorithmName.SHA256);
        return Convert.ToBase64String(hasher.GetBytes(32));
    }
    private string hashBackupKey(string text)
    {
        SHA256 sha = SHA256.Create();
        byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
        return Convert.ToBase64String(hash);
    }
    private byte[] makeRandomBytes(int length)
    {
        byte[] bytes = new byte[length];
        using (RandomNumberGenerator random = RandomNumberGenerator.Create())
        {
            random.GetBytes(bytes);
        }
        return bytes;
    }
}
// [OOP - INHERITANCE] StandardUser derives from User and reuses login(), logout(), and other accessible members.
class StandardUser : User
{
    // Each standard account has its own vault, goals, and goal requirements.
    // [OOP - ENCAPSULATION] Each standard user stores its vault and goals in private fields.
    private Vault vault = new Vault();
    private List<Goal> goals = new List<Goal>();
    // [OOP - POLYMORPHISM: constructor overloading] StandardUser has a parameterless constructor.
    public StandardUser() { }
    // [OOP - POLYMORPHISM: constructor overloading] StandardUser also accepts account details.
    // [OOP - INHERITANCE] base(...) calls the parent User constructor to initialize shared account state.
    public StandardUser(int userID, string username, string password, string backupKey)
        : base(userID, username, password, backupKey, false) { }
    public Vault getVault() { return vault; }
    public List<Goal> getGoals() { return goals; }
    // Flowchart A: the standard menu.
    public void displayMenu()
    {
        while (getIsActive())
        {
            ConsoleUi.heading("Standard user menu");
            ConsoleUi.success("Signed in as " + getUsername());
            int choice = Input.showMenu("Log out", "Vault", "Goals");
            if (choice == 0)
            {
                // [OOP - INHERITANCE] logout() is inherited from User, not reimplemented here.
                logout();
                return;
            }
            else if (choice == 1) manageDocuments();
            else if (choice == 2) manageGoals();
        }
        logout();   // only reached when the account was deactivated
    }
    // Flowchart: View, Create, or Update Doc?
    public void manageDocuments()
    {
        // [OOP - ABSTRACTION] The user delegates document management to Vault rather than handling its internals.
        vault.displayVaultMenu();
    }
    public void manageGoals()
    {
        while (true)
        {
            ConsoleUi.heading("Goals");
            showGoalSummary();
            int choice = Input.showMenu("Back", "Select a preset goal", "Add a custom goal",
                "Edit a deadline", "View a saved goal and check its deadline", "Compare goals");
            if (choice == 0) return;
            else if (choice == 1) addGoal(pickPreset());
            else if (choice == 2) addGoal(createCustomChecklist());
            else if (choice == 3) editDeadline();
            else if (choice == 4) monitorGoals();
            else if (choice == 5) crosscheckDocuments();
        }
    }
    private void showGoalSummary()
    {
        ConsoleUi.line("Goals for " + getUsername());
        if (goals.Count == 0)
        {
            ConsoleUi.line("You have no saved goals.");
        }
        foreach (Goal goal in goals)
        {
            List<DocumentType> actions = goal.makeActionPlan(vault);
            int buffer = goal.calculateDaysLeft() - goal.calculateProcessingDays(actions);
            goal.updateGoalStatus(buffer, actions.Count);
            ConsoleUi.text($"\"{goal.getGoalName()}\" | {goal.getProgress():P0} ready | due {Input.formatDate(goal.getDeadline())} | ");
            ConsoleUi.status(goal.getGoalStatus());
        }
    }
    private void addGoal(GoalChecklist checklist)
    {
        if (checklist == null)
        {
            return;
        }
        foreach (Goal goal in goals)
        {
            if (Input.sameText(goal.getGoalName(), checklist.getGoalName()))
            {
                ConsoleUi.error("That goal is already on your roadmap.");
                return;
            }
        }
        goals.Add(new Goal(goals.Count + 1, checklist, readDeadline(checklist.getGoalName())));
        ConsoleUi.success("Goal saved.");
    }
    public void monitorGoals()
    {
        ConsoleUi.heading("Goals / View a saved goal");
        Goal goal = selectGoal();
        if (goal == null)
        {
            return;
        }
        ConsoleUi.heading("Goals / Deadline check");
        ConsoleUi.loading();
        List<DocumentType> actions = goal.makeActionPlan(vault);
        int waitingDays = goal.calculateProcessingDays(actions);
        int daysLeft = goal.calculateDaysLeft();
        int bufferDays = daysLeft - waitingDays;
        goal.updateGoalStatus(bufferDays, actions.Count);
        ConsoleUi.line($"\"{goal.getGoalName()}\" | Deadline: {Input.formatDate(goal.getDeadline())}");
        foreach (GoalRequirement requirement in goal.getRequirements())
        {
            ConsoleUi.text("- " + requirement.getRequirementName() + ": ");
            ConsoleUi.status(requirement.getStatus(), (". " + requirement.getAction()).TrimEnd());
        }
        ConsoleUi.line($"Progress: {goal.getProgress():P0}");
        ConsoleUi.line("\n\nPreparation order:");
        if (actions.Count == 0)
        {
            ConsoleUi.line("  No outstanding documents.");
        }
        foreach (DocumentType action in actions)
        {
            // If the vault already has this type, the copy must be expired, so it needs renewing.
            string instruction = "Prepare";
            if (vault.ownsDocumentType(action.getDocumentTypeName()))
            {
                instruction = "Renew";
            }
            ConsoleUi.line("- " + instruction + " " + action.getDocumentTypeName() + " (" + action.getProcessingDays() + " estimated days)");
        }
        ConsoleUi.line("Days left: " + daysLeft + " | Preparation days: " + waitingDays + " | Buffer: " + bufferDays);
        ConsoleUi.text("Status: ");
        ConsoleUi.status(goal.getGoalStatus());
        ConsoleUi.line("Estimates are for document preparation in the classroom example.");
    }
    // Flowchart: Crosscheck Documents? -> compare goals, shared across 2+ goals? -> rank shared papers
    public void crosscheckDocuments()
    {
        ConsoleUi.heading("Goals / Comparison");
        if (goals.Count == 0)
        {
            ConsoleUi.notice("Add a goal first.");
            return;
        }
        // Put the goals in deadline order (bubble sort on a copy of the list).
        List<Goal> sortedGoals = new List<Goal>(goals);
        for (int i = 0; i < sortedGoals.Count - 1; i++)
        {
            for (int j = 0; j < sortedGoals.Count - 1 - i; j++)
            {
                if (sortedGoals[j].getDeadline() > sortedGoals[j + 1].getDeadline())
                {
                    Goal temp = sortedGoals[j];
                    sortedGoals[j] = sortedGoals[j + 1];
                    sortedGoals[j + 1] = temp;
                }
            }
        }
        // combinedActions holds each missing document once.
        // counts[i] is how many goals need combinedActions[i].
        List<DocumentType> combinedActions = new List<DocumentType>();
        List<int> counts = new List<int>();
        ConsoleUi.loading();
        foreach (Goal goal in sortedGoals)
        {
            List<DocumentType> actions = goal.makeActionPlan(vault);
            int buffer = goal.calculateDaysLeft() - goal.calculateProcessingDays(actions);
            goal.updateGoalStatus(buffer, actions.Count);
            ConsoleUi.text($"\"{goal.getGoalName()}\": {goal.getProgress():P0} ready | ");
            ConsoleUi.status(goal.getGoalStatus());
            foreach (DocumentType action in actions)
            {
                int position = -1;
                for (int i = 0; i < combinedActions.Count; i++)
                {
                    if (combinedActions[i].isSame(action))
                    {
                        position = i;
                    }
                }
                if (position == -1)
                {
                    combinedActions.Add(action);
                    counts.Add(1);
                }
                else
                {
                    counts[position] = counts[position] + 1;
                }
            }
        }
        // A document needed by several goals is counted only once.
        int totalDays = 0;
        foreach (DocumentType action in combinedActions)
        {
            totalDays = totalDays + action.getProcessingDays();
        }
        ConsoleUi.notice("\nCombined preparation estimate: " + totalDays + " days");
        if (combinedActions.Count > 0)
        {
            List<string> names = new List<string>();
            foreach (DocumentType action in combinedActions)
            {
                names.Add(action.getDocumentTypeName());
            }
            names.Sort();
            ConsoleUi.line("Outstanding document types:");
            foreach (string name in names)
            {
                ConsoleUi.line("- " + name);
            }
        }
        rankSharedDocuments(combinedActions, counts);
        Goal closest = findClosestGoal(sortedGoals);
        ConsoleUi.success($"Closest goal to finishing: \"{closest.getGoalName()}\"");
    }
    private void rankSharedDocuments(List<DocumentType> combinedActions, List<int> counts)
    {
        bool[] alreadyShown = new bool[combinedActions.Count];
        bool printedHeading = false;
        for (int round = 0; round < combinedActions.Count; round++)
        {
            int best = -1;
            for (int i = 0; i < combinedActions.Count; i++)
            {
                if (!alreadyShown[i] && counts[i] > 1 && (best == -1 || counts[i] > counts[best]))
                {
                    best = i;
                }
            }
            if (best == -1)
            {
                break;
            }
            if (!printedHeading)
            {
                ConsoleUi.line("Shared documents (most goals first):");
                printedHeading = true;
            }
            ConsoleUi.line("- " + combinedActions[best].getDocumentTypeName() + " (needed by " + counts[best] + " goals)");
            alreadyShown[best] = true;
        }
    }
    private Goal findClosestGoal(List<Goal> goalList)
    {
        Goal closest = goalList[0];
        foreach (Goal goal in goalList)
        {
            if (goal.getProgress() > closest.getProgress())
            {
                closest = goal;
            }
        }
        return closest;
    }
    private Goal selectGoal()
    {
        if (goals.Count == 0)
        {
            ConsoleUi.notice("Add a goal first.");
            return null;
        }
        List<string> labels = new List<string>();
        foreach (Goal goal in goals)
        {
            labels.Add("\"" + goal.getGoalName() + "\"");
        }
        int index = Input.selectFromList(labels);
        if (index < 0)
        {
            return null;
        }
        return goals[index];
    }
    private GoalChecklist pickPreset()
    {
        ConsoleUi.heading("Goals / Select a preset goal");
        List<string> labels = new List<string>();
        foreach (GoalChecklist preset in Program.presets)
        {
            labels.Add("\"" + preset.getGoalName() + "\"");
        }
        int index = Input.selectFromList(labels);
        if (index < 0)
        {
            return null;
        }
        return Program.presets[index];
    }
    private GoalChecklist createCustomChecklist()
    {
        ConsoleUi.heading("Goals / Add a custom goal");
        string name = Input.readRequired("Goal name: ");
        foreach (GoalChecklist preset in Program.presets)
        {
            if (Input.sameText(preset.getGoalName(), name))
            {
                ConsoleUi.error("That name is already available as a preset.");
                return null;
            }
        }
        string description = Input.readInput("Description (optional): ");
        GoalChecklist checklist = new GoalChecklist(0, name, description);
        checklist.manageRequirements();
        return checklist;
    }
    private void editDeadline()
    {
        ConsoleUi.heading("Goals / Edit a deadline");
        Goal goal = selectGoal();
        if (goal == null)
        {
            return;
        }
        goal.setDeadline(readDeadline(goal.getGoalName()));
        ConsoleUi.success("Deadline updated to " + Input.formatDate(goal.getDeadline()) + ".");
    }
    private DateTime readDeadline(string goalName)
    {
        ConsoleUi.heading("Goals / Set deadline");
        ConsoleUi.line("Goal: " + goalName);
        DateTime today = DateTime.Today;
        DateTime? typed = Input.readOptionalDate("Deadline (YYYY-MM-DD)\n(If blank, default 30 days from today): ", today, DateTime.MaxValue);
        if (typed == null)
        {
            return today.AddDays(30);
        }
        return typed.Value;
    }
}
// [OOP - INHERITANCE] Admin derives from User and reuses shared account behavior.
class Admin : User
{
    public Admin(int userID, string username, string password, string backupKey)
        // [OOP - INHERITANCE] base(...) initializes the inherited account state with the admin flag.
        : base(userID, username, password, backupKey, true) { }
    public void displayAdminMenu()
    {
        while (true)
        {
            ConsoleUi.heading("Administrator menu", ConsoleColor.Magenta);
            ConsoleUi.success("Signed in as " + getUsername());
            int choice = Input.showMenu("Log out", "Edit preset checklists",
                "View anonymous statistics", "View system logs");
            if (choice == 0)
            {
                logout();
                return;
            }
            else if (choice == 1) editPresetChecklists();
            else if (choice == 2) viewAnonymousStats();
            else if (choice == 3) accessErrorLogs();
        }
    }
    private void editPresetChecklists()
    {
        ConsoleUi.heading("Edit preset checklists", ConsoleColor.Magenta);
        List<string> labels = new List<string>();
        foreach (GoalChecklist preset in Program.presets)
        {
            labels.Add(preset.getGoalName());
        }
        int index = Input.selectFromList(labels);
        if (index < 0)
        {
            return;
        }
        GoalChecklist checklist = Program.presets[index];
        ConsoleUi.heading("Edit preset / " + checklist.getGoalName(), ConsoleColor.Magenta);
        List<string> currentNames = new List<string>();
        foreach (RequirementChecklist requirement in checklist.getRequirements())
        {
            currentNames.Add(requirement.getRequirementName());
        }
        ConsoleUi.line("Current requirements: " + string.Join(", ", currentNames));
        checklist.manageRequirements();
        ConsoleUi.success("Preset updated. Existing goals keep their saved requirements.");
    }
    public void viewAnonymousStats()
    {
        ConsoleUi.heading("Anonymous statistics", ConsoleColor.Magenta);
        ConsoleUi.line("Active standard users: " + countActiveUsers());
        ConsoleUi.notice("Most selected preset: " + findMostSelectedGoal());
    }
    private int countActiveUsers()
    {
        int total = 0;
        foreach (User user in Program.users)
        {
            if (user.getIsActive() && !user.getIsAdmin())
            {
                total++;
            }
        }
        return total;
    }
    public string findMostSelectedGoal()
    {
        List<string> names = new List<string>();
        List<int> counts = new List<int>();
        foreach (User user in Program.users)
        {
            if (user.getIsAdmin() || !user.getIsActive())
            {
                continue;
            }
            StandardUser standardUser = (StandardUser)user;
            foreach (Goal goal in standardUser.getGoals())
            {
                if (goal.getGoalChecklist().getChecklistID() == 0)
                {
                    continue;
                }
                int position = -1;
                for (int i = 0; i < names.Count; i++)
                {
                    if (Input.sameText(names[i], goal.getGoalName()))
                    {
                        position = i;
                    }
                }
                if (position == -1)
                {
                    names.Add(goal.getGoalName());
                    counts.Add(1);
                }
                else
                {
                    counts[position] = counts[position] + 1;
                }
            }
        }
        if (names.Count == 0)
        {
            return "None yet";
        }
        int best = 0;
        for (int i = 1; i < names.Count; i++)
        {
            bool moreSelected = counts[i] > counts[best];
            bool sameButEarlierName = counts[i] == counts[best] && string.Compare(names[i], names[best], StringComparison.OrdinalIgnoreCase) < 0;
            if (moreSelected || sameButEarlierName)
            {
                best = i;
            }
        }
        return names[best];
    }
    // Flowchart: Show Full System Log
    private void accessErrorLogs()
    {
        SystemLog.viewLogs();
    }
}
// [OOP - ENCAPSULATION] Log details are private; log methods manage and present the stored state.
class SystemLog
{
    private int logID;
    private DateTime logDate;
    private string logType;
    private string logDetails;
    private string affectedFeature;
    public SystemLog(string logType, string logDetails, string affectedFeature)
    {
        this.logID = Program.systemLogs.Count + 1;
        this.logDate = DateTime.Now;
        this.logType = logType;
        this.logDetails = logDetails;
        this.affectedFeature = affectedFeature;
    }
    public void saveLog()
    {
        Program.systemLogs.Add(this);
    }
    public string getLogDetails()
    {
        return logDate.ToString("g") + " | " + logType + " | " + affectedFeature + " | " + logDetails;
    }
    public static void viewLogs()
    {
        ConsoleUi.heading("System logs", ConsoleColor.Magenta);
        int errorCount = 0;
        foreach (SystemLog log in Program.systemLogs)
        {
            if (log.logType == "Error")
            {
                errorCount++;
            }
        }
        ConsoleUi.line("Total errors: " + errorCount);
        if (Program.systemLogs.Count == 0)
        {
            ConsoleUi.line("No log entries yet.");
        }
        foreach (SystemLog log in Program.systemLogs)
        {
            ConsoleUi.line("- " + log.getLogDetails());
        }
        Input.showMenu("Back");
    }
}
// [OOP - ENCAPSULATION] Private document-type attributes are exposed through public getters.
class DocumentType
{
    private int documentTypeID;
    private string documentTypeName;
    private string description;
    private int estimatedProcessingDays;
    public DocumentType(int documentTypeID, string documentTypeName, string description, int estimatedProcessingDays)
    {
        this.documentTypeID = documentTypeID;
        this.documentTypeName = documentTypeName;
        this.description = description;
        this.estimatedProcessingDays = estimatedProcessingDays;
    }
    public int getDocumentTypeID() { return documentTypeID; }
    // [OOP - ENCAPSULATION] Getters expose document attributes without direct field access.
    public string getDocumentTypeName() { return documentTypeName; }
    public string getDescription() { return description; }
    public int getProcessingDays() { return estimatedProcessingDays; }
    // Two types are the same if their names match (capital letters do not matter).
    public bool isSame(DocumentType other)
    {
        return Input.sameText(documentTypeName, other.getDocumentTypeName());
    }
}
// [OOP - ENCAPSULATION] Document attributes and the warning threshold are hidden inside the class.
class Document
{
    private const int warningDays = 30;     // "At-Risk" means expiring within 30 days
    private int documentID;
    private DocumentType documentType;
    private string documentName;            // the paper type or format, e.g. "Plastic card"
    private DateTime issueDate;
    private DateTime? expiryDate;           // null means it never expires
    public Document(int documentID, DocumentType documentType, string documentName, DateTime issueDate, DateTime? expiryDate)
    {
        this.documentID = documentID;
        this.documentType = documentType;
        this.documentName = documentName;
        this.issueDate = issueDate;
        this.expiryDate = expiryDate;
    }
    public int getDocumentID() { return documentID; }
    public DocumentType getDocumentType() { return documentType; }
    public string getDocumentName() { return documentName; }
    public DateTime getIssueDate() { return issueDate; }
    public DateTime? getExpiryDate() { return expiryDate; }
    public bool validateDetails()
    {
        if (expiryDate.HasValue && expiryDate.Value < issueDate)
        {
            return false;
        }
        return true;
    }
    // [OOP - ENCAPSULATION] Document changes are performed through a public method rather than direct field assignment.
    public void updateDetails(DocumentType newType, string newName, DateTime newIssueDate, DateTime? newExpiryDate)
    {
        documentType = newType;
        documentName = newName;
        issueDate = newIssueDate;
        expiryDate = newExpiryDate;
    }
    // Days until it expires. null if it never expires.
    public int? getDaysRemaining()
    {
        if (!expiryDate.HasValue)
        {
            return null;
        }
        return (expiryDate.Value - DateTime.Today).Days;
    }
    public bool checkExpiry()
    {
        if (expiryDate.HasValue && expiryDate.Value < DateTime.Today)
        {
            return true;
        }
        return false;
    }
    public bool checkValidity()
    {
        return isUsableOn(DateTime.Today);
    }
    // Is this document issued and not expired on the given date? (Used for goal deadlines.)
    public bool isUsableOn(DateTime date)
    {
        if (issueDate > date)
        {
            return false;
        }
        if (expiryDate.HasValue && expiryDate.Value < date)
        {
            return false;
        }
        return true;
    }
    // [OOP - ABSTRACTION] determineStatus() exposes the result (Valid, At-Risk, or Expired) and hides the checks.
    public string determineStatus()
    {
        if (!checkValidity())
        {
            return "Expired";
        }
        int? daysLeft = getDaysRemaining();
        if (daysLeft != null && daysLeft.Value <= warningDays)
        {
            return "At-Risk";
        }
        return "Valid";
    }
}
// [OOP - ENCAPSULATION] The vault stores its documents in a private list.
class Vault
{
    // [OOP - ENCAPSULATION] saveDocument() provides a method for adding a document to the internal list.
    private List<Document> documents = new List<Document>();
    public List<Document> getDocuments() { return documents; }
    // Flowchart: View, Create, or Update Doc?
    public void displayVaultMenu()
    {
        while (true)
        {
            ConsoleUi.heading("Vault");
            int choice = Input.showMenu("Back", "View documents", "Add a document", "Update a document");
            if (choice == 0) return;
            else if (choice == 1) viewDocuments();
            else if (choice == 2) createDocument();
            else if (choice == 3) updateDocument();
        }
    }
    public void saveDocument(Document document)
    {
        documents.Add(document);
    }
    // Flowchart: Existing Document List & Details
    public void viewDocuments()
    {
        ConsoleUi.heading("Vault / View documents");
        if (documents.Count == 0)
        {
            ConsoleUi.notice("The vault is empty.");
            return;
        }
        ConsoleUi.options("Back", "Valid only", "At-Risk only", "Expired only", "All documents");
        int statusChoice = Input.readChoice("Status: ", 4);
        if (statusChoice == 0)
        {
            return;
        }
        string[] statusNames = { "", "Valid", "At-Risk", "Expired" };
        ConsoleUi.heading("Vault / Filter by paper type");
        // Keep only the documents with the chosen status.
        List<Document> visibleDocuments = new List<Document>();
        foreach (Document document in documents)
        {
            if (statusChoice == 4 || document.determineStatus() == statusNames[statusChoice])
            {
                visibleDocuments.Add(document);
            }
        }
        if (visibleDocuments.Count == 0)
        {
            ConsoleUi.notice("No documents match that status.");
            return;
        }
        // Make a sorted list of the paper types that appear.
        List<string> paperTypes = new List<string>();
        foreach (Document document in visibleDocuments)
        {
            if (!Input.listContains(paperTypes, document.getDocumentName()))
            {
                paperTypes.Add(document.getDocumentName());
            }
        }
        paperTypes.Sort();
        for (int i = 0; i < paperTypes.Count; i++)
        {
            ConsoleUi.option(i + 1, paperTypes[i]);
        }
        int paperChoice = Input.readChoice("Paper type (0 for all): ", paperTypes.Count);
        ConsoleUi.heading("Vault / Document details");
        foreach (Document document in visibleDocuments)
        {
            if (paperChoice > 0 && !Input.sameText(document.getDocumentName(), paperTypes[paperChoice - 1]))
            {
                continue;
            }
            string expiry = "No expiry";
            if (document.getExpiryDate().HasValue)
            {
                expiry = Input.formatDate(document.getExpiryDate().Value);
            }
            ConsoleUi.text(document.getDocumentType().getDocumentTypeName() + " | " + document.getDocumentName() + " | " +
                "Issued " + Input.formatDate(document.getIssueDate()) + " | " + expiry + " | ");
            ConsoleUi.status(document.determineStatus());
        }
    }
    // Flowchart: Add new document? -> Enter document details -> Document saved
    public void createDocument()
    {
        Document document = readDocument(documents.Count + 1, "Vault / Add document");
        if (document == null)
        {
            return;
        }
        if (!document.validateDetails())
        {
            ConsoleUi.error("The expiry date cannot be before the issue date.");
            return;
        }
        saveDocument(document);
        ConsoleUi.success("Document saved.");
    }
    // Flowchart: Update existing document? -> Select & edit document details
    public void updateDocument()
    {
        ConsoleUi.heading("Vault / Update document");
        Document chosen = selectDocument();
        if (chosen == null)
        {
            return;
        }
        Document fresh = readDocument(chosen.getDocumentID(), "Vault / Update document");
        if (fresh == null)
        {
            return;
        }
        chosen.updateDetails(fresh.getDocumentType(), fresh.getDocumentName(), fresh.getIssueDate(), fresh.getExpiryDate());
        ConsoleUi.success("Document updated.");
    }
    private Document selectDocument()
    {
        List<string> labels = new List<string>();
        foreach (Document document in documents)
        {
            labels.Add(document.getDocumentType().getDocumentTypeName() + " (" + document.getDocumentName() + ")");
        }
        int index = Input.selectFromList(labels);
        if (index < 0)
        {
            return null;
        }
        return documents[index];
    }
    // Returns a document that is issued and not expired on the given date, or null if there is none.
    public Document findDocument(string typeName, DateTime date)
    {
        foreach (Document document in documents)
        {
            if (Input.sameText(document.getDocumentType().getDocumentTypeName(), typeName) && document.isUsableOn(date))
            {
                return document;
            }
        }
        return null;
    }
    // True if the vault has any document of this type, even an expired one.
    public bool ownsDocumentType(string typeName)
    {
        foreach (Document document in documents)
        {
            if (Input.sameText(document.getDocumentType().getDocumentTypeName(), typeName))
            {
                return true;
            }
        }
        return false;
    }
    // Asks for the type, paper type and dates. Returns null if the user picks Back.
    private Document readDocument(int documentID, string title)
    {
        List<string> documentOptions = new List<string>(new string[]
        {
            "PSA Birth Certificate", "National ID", "Passport", "Driver's License", "Postal ID",
            "UMID", "PRC ID", "Voter's ID", "Medical Certificate", "Practical Driving Course Certificate",
            "Application Form", "Appointment", "Online Application Reference", "Clearance Fee", "Other"
        });
        string typeName = readOption(title, "Document type", documentOptions);
        if (typeName == null)
        {
            return null;
        }
        List<string> paperOptions = new List<string>(new string[]
        {
            "Security paper", "Plain paper", "Plastic card", "Booklet", "Digital copy", "Other"
        });
        string paperType = readOption(title, "Paper type or format", paperOptions);
        if (paperType == null)
        {
            return null;
        }
        ConsoleUi.heading(title + " / Dates");
        ConsoleUi.line(typeName + " | " + paperType);
        DateTime issued = Input.readOptionalDate("Issue date (YYYY-MM-DD): ", DateTime.MinValue, DateTime.Today, false).Value;
        DateTime? expiry = Input.readOptionalDate("Expiry date (YYYY-MM-DD, blank for no expiry): ", issued, DateTime.MaxValue);
        DocumentType type = Program.findDocumentType(typeName);
        return new Document(documentID, type, paperType, issued, expiry);
    }
    private string readOption(string title, string label, List<string> options)
    {
        ConsoleUi.heading(title + " / " + label);
        int index = Input.selectFromList(options);
        if (index < 0)
        {
            return null;
        }
        if (options[index] == "Other")
        {
            ConsoleUi.heading(title + " / Other");
            return Input.readRequired("Enter your own " + label.ToLower() + ": ");
        }
        return options[index];
    }
}
// [OOP - ENCAPSULATION] Requirement details and accepted alternatives are private fields.
class RequirementChecklist
{
    private int requirementID;
    private string requirementName;
    private string instructions;
    private int requiredCount;                      // "2 Valid IDs" needs 2, everything else needs 1
    private List<string> options = new List<string>();   // the document names that are accepted
    public RequirementChecklist(int requirementID, string requirementName)
    {
        this.requirementID = requirementID;
        this.requirementName = requirementName;
        this.instructions = "";
        if (Input.sameText(requirementName, "2 Valid IDs"))
        {
            requiredCount = 2;
        }
        else
        {
            requiredCount = 1;
        }
        string[] parts = requirementName.Split('/');
        foreach (string part in parts)
        {
            string option = part.Trim();
            if (Input.sameText(option, "Valid ID") || Input.sameText(option, "2 Valid IDs"))
            {
                addOption("National ID");
                addOption("Passport");
                addOption("Driver's License");
                addOption("Postal ID");
                addOption("UMID");
                addOption("PRC ID");
                addOption("Voter's ID");
            }
            else
            {
                addOption(option);
            }
        }
    }
    public int getRequirementID() { return requirementID; }
    public string getRequirementName() { return requirementName; }
    public string getInstructions() { return instructions; }
    public int getRequiredCount() { return requiredCount; }
    public List<string> getOptions() { return options; }
    private void addOption(string option)
    {
        if (!Input.listContains(options, option))
        {
            options.Add(option);
        }
    }
}
// [OOP - ENCAPSULATION] Checklist data is held in private fields and managed through methods.
class GoalChecklist
{
    private int checklistID;       // 0 means a user's own custom goal
    private string goalName;
    private string goalDescription;
    private List<RequirementChecklist> requirements = new List<RequirementChecklist>();
    public GoalChecklist(int checklistID, string goalName, string goalDescription)
    {
        this.checklistID = checklistID;
        this.goalName = goalName;
        this.goalDescription = goalDescription;
    }
    public int getChecklistID() { return checklistID; }
    public string getGoalName() { return goalName; }
    public string getGoalDescription() { return goalDescription; }
    public List<RequirementChecklist> getRequirements() { return requirements; }
    // Asks for a comma-separated list until at least one valid requirement is typed.
    public void manageRequirements()
    {
        while (true)
        {
            string input = Input.readInput("Requirements (comma-separated; use / for alternatives): ");
            if (updateChecklist(input.Split(',')))
            {
                return;
            }
            ConsoleUi.error("Enter at least one requirement. List '2 Valid IDs' on its own.");
        }
    }
    // Replaces the requirements. Returns false (and changes nothing) if none were valid.
    // [OOP - ENCAPSULATION / ABSTRACTION] updateChecklist() manages changes and restores the old list if validation fails.
    public bool updateChecklist(string[] names)
    {
        List<RequirementChecklist> oldRequirements = requirements;
        requirements = new List<RequirementChecklist>();
        foreach (string name in names)
        {
            addRequirement(name);
        }
        if (!validateChecklist())
        {
            requirements = oldRequirements;
            return false;
        }
        return true;
    }
    // Skips blank entries, duplicates, and "2 Valid IDs" mixed with other choices.
    private void addRequirement(string name)
    {
        string label = name.Trim();
        string[] parts = label.Split('/');
        foreach (string part in parts)
        {
            if (part.Trim().Length == 0)
            {
                return;
            }
        }
        if (parts.Length > 1)
        {
            foreach (string part in parts)
            {
                if (Input.sameText(part.Trim(), "2 Valid IDs"))
                {
                    return;
                }
            }
        }
        foreach (RequirementChecklist existing in requirements)
        {
            if (Input.sameText(existing.getRequirementName(), label))
            {
                return;
            }
        }
        requirements.Add(new RequirementChecklist(requirements.Count + 1, label));
    }
    private bool validateChecklist()
    {
        return requirements.Count > 0;
    }
}
// A goal's own copy of one requirement. It remembers whether it is Ready or Pending.
// [OOP - ENCAPSULATION] Requirement status and action are stored privately and accessed through methods.
class GoalRequirement
{
    private int goalRequirementID;
    private RequirementChecklist requirementChecklist;
    private string status;
    private string action;
    public GoalRequirement(int goalRequirementID, RequirementChecklist requirementChecklist)
    {
        this.goalRequirementID = goalRequirementID;
        this.requirementChecklist = requirementChecklist;
        this.status = "Pending";
        this.action = "";
    }
    public RequirementChecklist getRequirementChecklist() { return requirementChecklist; }
    public string getRequirementName() { return requirementChecklist.getRequirementName(); }
    public string getStatus() { return status; }
    public string getAction() { return action; }
    // The accepted documents that the vault has and that are still valid on the deadline.
    public List<string> getReadyOptions(Vault vault, DateTime deadline)
    {
        List<string> ready = new List<string>();
        foreach (string option in requirementChecklist.getOptions())
        {
            if (vault.findDocument(option, deadline) != null)
            {
                ready.Add(option);
            }
        }
        return ready;
    }
    // True if the vault already has enough valid documents for this requirement.
    public bool checkAvailability(Vault vault, DateTime deadline)
    {
        int readyCount = getReadyOptions(vault, deadline).Count;
        return readyCount >= requirementChecklist.getRequiredCount();
    }
    // [OOP - ABSTRACTION] updateStatus() hides the logic used to determine readiness and required action.
    public void updateStatus(Vault vault, DateTime deadline)
    {
        int readyCount = getReadyOptions(vault, deadline).Count;
        int missing = requirementChecklist.getRequiredCount() - readyCount;
        if (missing <= 0)
        {
            status = "Ready";
            action = "";
        }
        else
        {
            status = "Pending";
            action = "Prepare " + missing + " more acceptable item(s).";
        }
    }
}
// [OOP - ENCAPSULATION] Goal state, deadline, progress, and requirements are private fields.
class Goal
{
    private int goalID;
    private GoalChecklist goalChecklist;
    private DateTime deadline;
    private DateTime dateCreated;
    private double progress;
    private string goalStatus;
    private List<GoalRequirement> requirements = new List<GoalRequirement>();
    public Goal(int goalID, GoalChecklist goalChecklist, DateTime deadline)
    {
        this.goalID = goalID;
        this.goalChecklist = goalChecklist;
        this.deadline = deadline;
        this.dateCreated = DateTime.Today;
        this.progress = 0;
        this.goalStatus = "Active";
        // The goal copies the checklist, so later changes to a preset only affect new goals.
        foreach (RequirementChecklist item in goalChecklist.getRequirements())
        {
            requirements.Add(new GoalRequirement(requirements.Count + 1, item));
        }
    }
    public GoalChecklist getGoalChecklist() { return goalChecklist; }
    public string getGoalName() { return goalChecklist.getGoalName(); }
    public DateTime getDeadline() { return deadline; }
    public double getProgress() { return progress; }
    public string getGoalStatus() { return goalStatus; }
    public List<GoalRequirement> getRequirements() { return requirements; }
    public void setDeadline(DateTime newDeadline)
    {
        deadline = newDeadline;
    }
    // Progress = ready requirements divided by all requirements.
    // [OOP - ABSTRACTION] calculateProgress() hides the requirement-checking logic behind a single method.
    public double calculateProgress(Vault vault)
    {
        int readyCount = 0;
        foreach (GoalRequirement requirement in requirements)
        {
            requirement.updateStatus(vault, deadline);
            if (requirement.getStatus() == "Ready")
            {
                readyCount++;
            }
        }
        progress = (double)readyCount / requirements.Count;
        return progress;
    }
    public bool checkRequirements(Vault vault)
    {
        foreach (GoalRequirement requirement in requirements)
        {
            if (!requirement.checkAvailability(vault, deadline))
            {
                return false;
            }
        }
        return true;
    }
    public int calculateDaysLeft()
    {
        return (deadline - DateTime.Today).Days;
    }
    public int calculateProcessingDays(List<DocumentType> actions)
    {
        int total = 0;
        foreach (DocumentType action in actions)
        {
            total = total + action.getProcessingDays();
        }
        return total;
    }
    // Is there enough time (a buffer of 0 days or more)?
    public bool checkFeasibility(int bufferDays)
    {
        return bufferDays >= 0;
    }
    public void updateGoalStatus(int bufferDays, int actionCount)
    {
        if (!checkFeasibility(bufferDays))
        {
            goalStatus = "Delayed";
        }
        else if (actionCount > 0)
        {
            goalStatus = "On Track (Action Needed)";
        }
        else
        {
            goalStatus = "On Track";
        }
    }
    // Works out which documents still have to be prepared, in the order to do them.
    // [OOP - ABSTRACTION] makeActionPlan() hides the details of identifying and ordering outstanding documents.
    public List<DocumentType> makeActionPlan(Vault vault)
    {
        List<DocumentType> actions = new List<DocumentType>();
        calculateProgress(vault);
        foreach (GoalRequirement requirement in requirements)
        {
            if (requirement.checkAvailability(vault, deadline))
            {
                continue;   // already satisfied
            }
            RequirementChecklist checklistLine = requirement.getRequirementChecklist();
            List<string> ready = requirement.getReadyOptions(vault, deadline);
            // The accepted documents we do not have in usable form.
            // Ones already in the vault (expired) go first, because renewing is easier.
            List<DocumentType> options = new List<DocumentType>();
            foreach (string name in checklistLine.getOptions())
            {
                if (!Input.listContains(ready, name) && vault.ownsDocumentType(name))
                {
                    options.Add(Program.findDocumentType(name));
                }
            }
            foreach (string name in checklistLine.getOptions())
            {
                if (!Input.listContains(ready, name) && !vault.ownsDocumentType(name))
                {
                    options.Add(Program.findDocumentType(name));
                }
            }
            foreach (DocumentType type in options)
            {
                // How many of these options are already in the plan?
                int planned = 0;
                foreach (DocumentType option in options)
                {
                    if (isInList(actions, option))
                    {
                        planned++;
                    }
                }
                if (ready.Count + planned >= checklistLine.getRequiredCount())
                {
                    break;   // enough documents are already ready or planned
                }
                addAction(type, vault, actions);
            }
        }
        return actions;
    }
    // Adds a document to the plan. Anything it depends on is added before it.
    private void addAction(DocumentType type, Vault vault, List<DocumentType> actions)
    {
        if (isInList(actions, type) || vault.findDocument(type.getDocumentTypeName(), deadline) != null)
        {
            return;
        }
        foreach (PrerequisiteRule rule in Program.rules)
        {
            if (rule.getTargetDocument().isSame(type))
            {
                addAction(rule.getRequiredDocument(), vault, actions);
            }
        }
        actions.Add(type);
    }
    private bool isInList(List<DocumentType> list, DocumentType type)
    {
        foreach (DocumentType item in list)
        {
            if (item.isSame(type))
            {
                return true;
            }
        }
        return false;
    }
}
// "documentType needs requiredDocumentType first."
// [OOP - ENCAPSULATION] Prerequisite-rule attributes are private and read through getters.
class PrerequisiteRule
{
    private int prerequisiteID;
    private DocumentType documentType;
    private DocumentType requiredDocumentType;
    private string prerequisiteDescription;
    public PrerequisiteRule(int prerequisiteID, DocumentType documentType, DocumentType requiredDocumentType, string prerequisiteDescription)
    {
        this.prerequisiteID = prerequisiteID;
        this.documentType = documentType;
        this.requiredDocumentType = requiredDocumentType;
        this.prerequisiteDescription = prerequisiteDescription;
    }
    public int getPrerequisiteID() { return prerequisiteID; }
    public DocumentType getTargetDocument() { return documentType; }
    public DocumentType getRequiredDocument() { return requiredDocumentType; }
    public string getPrerequisiteDescription() { return prerequisiteDescription; }
    // True if "start" needs "target" (directly, or through other rules), or if they are the same.
    // The method calls itself to follow a chain such as A needs B, B needs C.
    public static bool checkPrerequisite(DocumentType start, DocumentType target)
    {
        if (start.isSame(target))
        {
            return true;
        }
        foreach (PrerequisiteRule rule in Program.rules)
        {
            if (rule.documentType.isSame(start))
            {
                if (checkPrerequisite(rule.requiredDocumentType, target))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
static class Input
{
    public static string readInput(string prompt, ConsoleColor color = ConsoleColor.Yellow)
    {
        ConsoleUi.prompt(prompt, color);
        string text = Console.ReadLine();
        if (text == null)
        {
            throw new EndOfStreamException();
        }
        return text.Trim();
    }
    public static string readRequired(string prompt)
    {
        while (true)
        {
            string value = readInput(prompt);
            if (value.Length > 0)
            {
                return value;
            }
            ConsoleUi.error("Please enter a value.");
        }
    }
    // [OOP - ABSTRACTION] readChoice() hides input parsing and validation from callers.
    public static int readChoice(string prompt, int maximum)
    {
        while (true)
        {
            int choice;
            if (int.TryParse(readInput(prompt), out choice) && choice >= 0 && choice <= maximum)
            {
                return choice;
            }
            ConsoleUi.error(maximum == 0 ? "Enter 0 to go back." : "Enter a number from 0 to " + maximum + ".");
        }
    }
    // Prints options 1, 2, 3... then 0 for the exit label. Returns the number chosen.
    public static int showMenu(string exitLabel, params string[] labels)
    {
        ConsoleUi.options(exitLabel, labels);
        return readChoice("Choice: ", labels.Length);
    }
    // Prints a numbered list plus "Back". Returns the position in the list, or -1 for Back.
    public static int selectFromList(List<string> labels)
    {
        for (int i = 0; i < labels.Count; i++)
        {
            ConsoleUi.option(i + 1, labels[i]);
        }
        ConsoleUi.option(0, "Back");
        return readChoice("Choose an item: ", labels.Count) - 1;
    }
    public static bool confirm(string prompt)
    {
        while (true)
        {
            string answer = readInput(prompt + " (Y/N): ", ConsoleColor.Green).ToUpperInvariant();
            if (answer == "Y") return true;
            if (answer == "N") return false;
            ConsoleUi.error("Enter Y or N.");
        }
    }
    // Reads a date like 2026-12-31. Returns null only when a blank is allowed.
    // [OOP - ABSTRACTION] readOptionalDate() hides date parsing and range validation.
    public static DateTime? readOptionalDate(string prompt, DateTime minimum, DateTime maximum, bool allowBlank = true)
    {
        while (true)
        {
            string text = readInput(prompt);
            if (text.Length == 0 && allowBlank)
            {
                return null;
            }
            DateTime date;
            if (DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                if (date >= minimum && date <= maximum)
                {
                    return date;
                }
            }
            ConsoleUi.error("Enter a date in YYYY-MM-DD format within the allowed range.");
        }
    }
    // Reads visible credentials for classroom debugging, using normal console input.
    public static string readSecret(string prompt, ConsoleColor color = ConsoleColor.Yellow)
    {
        ConsoleUi.prompt(prompt, color);
        string line = Console.ReadLine();
        if (line == null)
        {
            throw new EndOfStreamException();
        }
        return line;
    }
    public static string formatDate(DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
    // Compares two texts and ignores capital letters.
    public static bool sameText(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
    public static bool listContains(List<string> list, string text)
    {
        foreach (string item in list)
        {
            if (sameText(item, text))
            {
                return true;
            }
        }
        return false;
    }
}
static class ConsoleUi
{
    // After a message is shown, the next heading waits for Enter so the message is not wiped away.
    private static bool keepScreenVisible = false;
    private static bool alternateScreen;
    private static int rowsUsed;
    private static int column;
    private static int menuTop;
    private static int screenWidth;
    private static int screenHeight;
    // Windows needs virtual terminal processing enabled before it accepts screen commands.
    private static IntPtr outputHandle;
    private static uint originalMode;
    [DllImport("kernel32.dll")]
    private static extern IntPtr GetStdHandle(int handle);
    [DllImport("kernel32.dll")]
    private static extern bool GetConsoleMode(IntPtr handle, out uint mode);
    [DllImport("kernel32.dll")]
    private static extern bool SetConsoleMode(IntPtr handle, uint mode);
    private static bool canClearScreen()
    {
        return !Console.IsInputRedirected && !Console.IsOutputRedirected &&
            Environment.GetEnvironmentVariable("TERM") != "dumb";
    }
    public static void beginSession()
    {
        if (!canClearScreen())
        {
            showBanner();
            return;
        }
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            const int standardOutput = -11;
            const uint processedOutput = 0x0001;
            const uint virtualTerminal = 0x0004;
            outputHandle = GetStdHandle(standardOutput);
            if (!GetConsoleMode(outputHandle, out originalMode) ||
                !SetConsoleMode(outputHandle, originalMode | processedOutput | virtualTerminal))
            {
                return; // The legacy console can still use Console.Clear().
            }
        }
        else if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TERM")))
        {
            return;
        }
        // The app gets a temporary screen, separate from the shell's scrollback.
        alternateScreen = true;
        Console.CancelKeyPress += onCancel;
        Console.Write("\x1b[?1049h");
        clearMenu();
    }
    private static void onCancel(object sender, ConsoleCancelEventArgs args)
    {
        endSession();
    }
    public static void endSession()
    {
        if (!alternateScreen) return;
        alternateScreen = false;
        Console.CancelKeyPress -= onCancel;
        try
        {
            // Restore full-screen scrolling before returning to the shell.
            Console.Write("\x1b[r\x1b[?1049l");
        }
        finally
        {
            if (outputHandle != IntPtr.Zero) SetConsoleMode(outputHandle, originalMode);
        }
    }
    // Keep the banner in place. Only the rows below it belong to the current menu.
    private static void clearMenu()
    {
        int width = Console.WindowWidth;
        int height = Console.WindowHeight;
        if (alternateScreen && width == screenWidth && height == screenHeight && height > 0)
        {
            Console.Write($"\x1b[{menuTop + 1};1H\x1b[J");
            rowsUsed = menuTop;
            column = 0;
            return;
        }
        // Draw the header on startup, after a resize, or on a legacy Windows console.
        if (alternateScreen)
        {
            Console.Write("\x1b[r\x1b[H\x1b[2J");
        }
        else
        {
            Console.Clear();
        }
        screenWidth = width;
        screenHeight = height;
        rowsUsed = 0;
        column = 0;
        menuTop = 0;
        if (width >= 52 && height >= 21)
        {
            showBanner();
            line();
        }
        else if (width >= 8 && height >= 10)
        {
            write("InOrder", ConsoleColor.Cyan, true);
        }
        if (alternateScreen && rowsUsed > 0)
        {
            // Restrict scrolling to the menu so long lists and input cannot move the logo.
            menuTop = rowsUsed;
            Console.Write($"\x1b[{menuTop + 1};{height}r\x1b[{menuTop + 1};1H");
        }
    }
    private static void showBanner()
    {
        string[] bannerLines = new string[]
        {
            @" \_\_\_\_\_                                       \_\_\_\_\_ ",
            @"( \_\_\_ )-------------------------------------( \_\_\_ )",
            @" |   |                                       |   | ",
            @" |   |  \_\_\_        \_\_\_          \_            |   | ",
            @" |   | |\_ \_|\_ \_\_  / \_ \ \_ \_\_ \_\_| | \_\_\_ \_ \_\_  |   | ",
            @" |   |  | || '\_ \\| | | | '\_\_/ \_\` |/ \_ \ '\_\_| |   | ",
            @" |   |  | || | | | |\_| | | | (\_| |  \_\_/ |    |   | ",
            @" |   | |\_\_\_|\_| |\_|\\\_\_\_/|\_|  \\\_\_,\_|\\\_\_\_|\_|    |   | ",
            @" |\_\_\_|                                       |\_\_\_| ",
            @"(\_\_\_\_\_)-------------------------------------(\_\_\_\_\_)"
        };
        foreach (string line in bannerLines)
        {
            write(line, ConsoleColor.Cyan, true);
        }
    }
    private static void pause(string message)
    {
        ConsoleColor oldColor = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write(message);
        Console.ForegroundColor = oldColor;
        if (Console.ReadLine() == null) throw new EndOfStreamException();
    }
    // Every menu, picker and results view starts here. Fields in one form stay together.
    public static void heading(string title, ConsoleColor color = ConsoleColor.Cyan)
    {
        if (canClearScreen())
        {
            if (keepScreenVisible) pause("\nPress Enter to continue...");
            clearMenu();
        }
        else
        {
            Console.WriteLine();
        }
        keepScreenVisible = false;
        string border = "+" + new string('-', title.Length + 2) + "+";
        write(border, color, true);
        write("| " + title + " |", color, true);
        write(border, color, true);
    }
    // Prints 1, 2, 3... for the labels, then 0 for the exit label.
    public static void options(string exitLabel, params string[] labels)
    {
        for (int i = 0; i < labels.Length; i++)
        {
            option(i + 1, labels[i]);
        }
        option(0, exitLabel);
    }
    public static void option(int number, string label)
    {
        if (number == 0 && (label == "Back" || label == "Log out"))
        {
            ConsoleColor color = label == "Back" ? ConsoleColor.Yellow : ConsoleColor.Red;
            write(number + ". " + label, color, true);
            return;
        }
        write(number + ".", ConsoleColor.Cyan, false);
        line(" " + label);
    }
    public static void prompt(string message, ConsoleColor color)
    {
        keepScreenVisible = false;
        write(message, color, false, isPrompt: true);
        // ReadLine advances the cursor when the user submits the field.
        rowsUsed++;
        column = 0;
    }
    public static void loading()
    {
        line("Loading . . .");
    }
    public static void notice(string message)
    {
        keepScreenVisible = true;
        line(message);
    }
    public static void error(string message)
    {
        keepScreenVisible = true;
        write(message, ConsoleColor.Red, true);
    }
    public static void success(string message)
    {
        keepScreenVisible = true;
        write(message, ConsoleColor.Green, true);
    }
    public static void status(string status, string suffix = "")
    {
        ConsoleColor color = ConsoleColor.Yellow;
        if (status == "Valid" || status == "On Track" || status == "Ready")
        {
            color = ConsoleColor.Green;
        }
        if (status == "Expired" || status == "Delayed")
        {
            color = ConsoleColor.Red;
        }
        keepScreenVisible = true;
        write(status, color, false);
        line(suffix);
    }
    public static void line(string message = "")
    {
        write(message, null, true);
    }
    public static void text(string message)
    {
        write(message, null, false);
    }
    // The alternate screen has no scrollback. Pause long lists before rows disappear.
    private static void reserveSpace(string text, bool newLine, bool isPrompt)
    {
        int width = Console.WindowWidth;
        int height = Console.WindowHeight;
        if (width <= 0 || height < 4) return;
        int extraRows = 0;
        int endColumn = column;
        foreach (char ch in text)
        {
            if (ch == '\n' || endColumn == width)
            {
                extraRows++;
                endColumn = 0;
            }
            if (ch != '\n') endColumn++;
        }
        // Leave space for the input prompt on the final page of choices.
        int limit = height - (isPrompt ? 1 : 2);
        if (column == 0 && rowsUsed > menuTop && rowsUsed + extraRows >= limit)
        {
            pause("Press Enter for more...");
            clearMenu();
        }
        rowsUsed += extraRows + (newLine ? 1 : 0);
        column = newLine ? 0 : endColumn;
    }
    private static void write(string text, ConsoleColor? color, bool newLine, bool isPrompt = false)
    {
        if (alternateScreen) reserveSpace(text, newLine, isPrompt);
        ConsoleColor oldColor = Console.ForegroundColor;
        if (color.HasValue) Console.ForegroundColor = color.Value;
        try
        {
            if (newLine) Console.WriteLine(text);
            else Console.Write(text);
        }
        finally
        {
            if (color.HasValue) Console.ForegroundColor = oldColor;
        }
    }
}
