CREATE DATABASE InOrderDB2;
GO

USE InOrderDB2;



-- Stores user accounts, login credentials, privacy consent, and single-use backup keys
CREATE TABLE UserAccount(
    userID INT PRIMARY KEY,
    username VARCHAR(100) NOT NULL,
    password VARCHAR(255) NOT NULL,
    createdDate DATE NOT NULL,
    hasConsent BIT NOT NULL,
    isAdmin BIT NOT NULL,
    backupKey VARCHAR(100),
    isActive BIT NOT NULL
);

-- Stores one personal document vault per user account
CREATE TABLE Vault(
    vaultID INT PRIMARY KEY,
    userID INT NOT NULL,
    CONSTRAINT FK_Vault_UserAccount FOREIGN KEY (userID) REFERENCES UserAccount(userID)
);

-- Stores preset goal templates (Passport, Driver's License, NBI Clearance)
CREATE TABLE GoalCheckList(
    checkListID INT PRIMARY KEY,
    goalName VARCHAR(150) NOT NULL,
    goalDescription VARCHAR(255)
);

-- Tracks user goals, deadlines, status, and optional preset checklist link (NULL = custom goal)
CREATE TABLE Goal(
    goalID INT PRIMARY KEY,
    userID INT NOT NULL,
    checkListID INT NULL,
    goalName VARCHAR(150) NOT NULL,
    dateCreated DATE NOT NULL,
    deadline DATE,
    goalStatus VARCHAR(50) NOT NULL,
    CONSTRAINT FK_Goal_UserAccount FOREIGN KEY (userID) REFERENCES UserAccount(userID),
    CONSTRAINT FK_Goal_GoalCheckList FOREIGN KEY (checkListID) REFERENCES GoalCheckList(checkListID)
);

-- Defines document categories and their estimated processing days
CREATE TABLE DocumentType(
    documentTypeID INT PRIMARY KEY,
    documentTypeName VARCHAR(150) NOT NULL,
    description VARCHAR(255),
    estimatedProcessingDays INT NOT NULL
);

-- Stores documents inside a user's vault along with issue and expiry dates
CREATE TABLE Document(
    documentID INT PRIMARY KEY,
    vaultID INT NOT NULL,
    documentTypeID INT NOT NULL,
    documentName VARCHAR(150) NOT NULL,
    issueDate DATE,
    expiryDate DATE,
    hasValidityStatus BIT NOT NULL,
    CONSTRAINT FK_Document_Vault FOREIGN KEY (vaultID) REFERENCES Vault(vaultID),
    CONSTRAINT FK_Document_DocumentType FOREIGN KEY (documentTypeID) REFERENCES DocumentType(documentTypeID)
);

-- Tracks each required document and its current readiness status for a specific user goal
CREATE TABLE GoalRequirement(
    goalRequirementID INT PRIMARY KEY,
    goalID INT NOT NULL,
    documentTypeID INT NOT NULL,
    status VARCHAR(50) NOT NULL,
    CONSTRAINT FK_GoalReq_Goal FOREIGN KEY (goalID) REFERENCES Goal(goalID),
    CONSTRAINT FK_GoalReq_DocumentType FOREIGN KEY (documentTypeID) REFERENCES DocumentType(documentTypeID)
);

-- Stores the default required documents and instructions for each preset goal checklist
CREATE TABLE RequirementCheckList(
    requirementID INT PRIMARY KEY,
    checkListID INT NOT NULL,
    documentTypeID INT NOT NULL,
    status VARCHAR(50) NOT NULL,
    instructions VARCHAR(255),
    CONSTRAINT FK_ReqCheck_GoalCheckList FOREIGN KEY (checkListID) REFERENCES GoalCheckList(checkListID),
    CONSTRAINT FK_ReqCheck_DocumentType FOREIGN KEY (documentTypeID) REFERENCES DocumentType(documentTypeID)
);

-- Defines prerequisite relationships between document types
CREATE TABLE PrerequisiteRule(
    prerequisiteID INT PRIMARY KEY,
    documentTypeID INT NOT NULL,
    requiredDocumentTypeID INT NOT NULL,
    prerequisiteDescription VARCHAR(255),
    CONSTRAINT FK_Prereq_DocType FOREIGN KEY (documentTypeID) REFERENCES DocumentType(documentTypeID),
    CONSTRAINT FK_Prereq_ReqDocType FOREIGN KEY (requiredDocumentTypeID) REFERENCES DocumentType(documentTypeID)
);

-- Records system events, logins, warnings, and errors for auditing
CREATE TABLE SystemLog(
    logID INT PRIMARY KEY,
    logDate DATETIME NOT NULL,
    logType VARCHAR(50) NOT NULL,
    logDetails VARCHAR(255) NOT NULL,
    affectedUserID INT NULL,
    CONSTRAINT FK_SystemLog_UserAccount FOREIGN KEY (affectedUserID) REFERENCES UserAccount(userID)
);








-- Adds 5 sample Standard and Admin user accounts
INSERT INTO UserAccount (userID, username, password, createdDate, hasConsent, isAdmin, backupKey, isActive) VALUES
(864209153, 'standard', 'T9#mK2$vL8pQ', '2026-09-10', 1, 0, 'k4m9x2p7', 1),
(900000001, 'admin', 'AdM!n9#xR2vL', '2026-09-01', 1, 1, 'z8q3m5w1', 1),
(418273645, 'maya_reyes', 'P@ssW0rd101!', '2026-09-15', 1, 0, 'm3n8p2q6', 1),
(529384756, 'leo_santos', 'L3oS@nt0s22', '2026-09-22', 1, 0, 'r7t2y9u4', 1),
(630495867, 'chloe_lim', 'ChL0e#8890', '2026-10-03', 1, 0, 'v5b1n6m9', 1);

-- Creates 5 personal vaults for user accounts
INSERT INTO Vault (vaultID, userID) VALUES
(1, 864209153),
(2, 900000001),
(3, 418273645),
(4, 529384756),
(5, 630495867);

-- Inserts preset goal checklists
INSERT INTO GoalCheckList (checkListID, goalName, goalDescription) VALUES
(1, 'Passport', 'DFA Philippine Passport application or renewal checklist'),
(2, 'Driver''s License', 'LTO Student Permit or Non-Professional Driver''s License checklist'),
(3, 'NBI Clearance', 'NBI Clearance application or renewal checklist');

-- Inserts 5 document types and their estimated processing times in days
INSERT INTO DocumentType (documentTypeID, documentTypeName, description, estimatedProcessingDays) VALUES
(1, 'PSA Birth Certificate', 'Philippine Statistics Authority certified birth record', 5),
(2, 'Valid ID', 'Government-issued primary identification card', 7),
(3, 'Application Form / Appointment', 'Confirmed online appointment and accomplished form', 2),
(4, 'Medical Certificate', 'LTO-accredited clinic medical examination certificate', 1),
(5, 'Online Application Reference', 'Online portal application reference and payment slip', 1);

-- Maps 5 required documents and instructions to preset goal checklists
INSERT INTO RequirementCheckList (requirementID, checkListID, documentTypeID, status, instructions) VALUES
(1, 1, 1, 'Required', 'Bring PSA Birth Certificate on Security Paper'),
(2, 1, 2, 'Required', 'Present at least one valid government ID'),
(3, 1, 3, 'Required', 'Bring confirmed appointment form'),
(4, 2, 4, 'Required', 'Ensure clinic uploads medical certificate to LTO portal'),
(5, 3, 5, 'Required', 'Present online application reference number');

-- Adds prerequisite rules between document types
INSERT INTO PrerequisiteRule (prerequisiteID, documentTypeID, requiredDocumentTypeID, prerequisiteDescription) VALUES
(1, 3, 1, 'PSA Birth Certificate details are needed before finalizing appointment form'),
(2, 5, 2, 'Valid ID details must match online application profile');

-- Inserts 5 preset and custom user goals with target deadlines
INSERT INTO Goal (goalID, userID, checkListID, goalName, dateCreated, deadline, goalStatus) VALUES
(1, 864209153, 1, 'Passport', '2026-11-10', '2027-01-15', 'Active'),
(2, 864209153, 3, 'NBI Clearance', '2026-11-12', '2026-12-22', 'Active'),
(3, 418273645, 2, 'Driver''s License', '2026-10-25', '2027-02-10', 'Active'),
(4, 529384756, NULL, 'PRC Board Exam Filing', '2026-11-05', '2027-01-20', 'Active'),
(5, 630495867, 1, 'Passport', '2026-11-10', '2027-03-01', 'Active');

-- Inserts 5 documents stored in user vaults
INSERT INTO Document (documentID, vaultID, documentTypeID, documentName, issueDate, expiryDate, hasValidityStatus) VALUES
(1, 1, 1, 'PSA Birth Certificate', '2024-01-15', '2099-12-31', 1),
(2, 1, 2, 'National ID', '2023-05-15', '2030-05-15', 1),
(3, 3, 2, 'Postal ID', '2024-02-01', '2026-12-25', 1),
(4, 3, 4, 'LTO Medical Certificate', '2026-10-15', '2026-12-14', 1),
(5, 5, 5, 'NBI Online Ref #88219', '2026-11-08', '2027-05-08', 1);

-- Inserts 5 requirement status entries per user goal
INSERT INTO GoalRequirement (goalRequirementID, goalID, documentTypeID, status) VALUES
(1, 1, 1, 'Available'),
(2, 1, 2, 'Available'),
(3, 2, 5, 'Missing'),
(4, 3, 4, 'Expiring Soon'),
(5, 5, 1, 'Missing');

-- Inserts 5 system log records
INSERT INTO SystemLog (logID, logDate, logType, logDetails, affectedUserID) VALUES
(1, '2026-12-01 08:00:00', 'INFO', 'System initialized.', NULL),
(2, '2026-12-02 09:15:00', 'INFO', 'Successful login (Standard).', 864209153),
(3, '2026-12-02 10:05:00', 'WARNING', 'Document expiry detected within 30-day window.', 418273645),
(4, '2026-12-03 14:20:00', 'ERROR', 'Failed login attempt for username ''leo_santos''.', 529384756),
(5, '2026-12-06 08:50:00', 'INFO', 'Preset goal checklist reviewed by administrator.', 900000001);






-- QUERIES

-- QUERY 1 Summarizes goal readiness and unresolved requirement counts using INNER JOIN, LEFT JOIN, COUNT, SUM, GROUP BY, and HAVING
SELECT
    u.username AS Username,
    g.goalName AS Goal_Name,
    ISNULL(gc.goalName, 'Custom Goal') AS Goal_Category,
    g.deadline AS Target_Deadline,
    COUNT(gr.goalRequirementID) AS Total_Requirements,
    SUM(CASE WHEN gr.status = 'Available' THEN 1 ELSE 0 END) AS Ready_Count,
    SUM(CASE WHEN gr.status <> 'Available' THEN 1 ELSE 0 END) AS Unresolved_Count
FROM UserAccount u
INNER JOIN Goal g ON u.userID = g.userID
LEFT JOIN GoalCheckList gc ON g.checkListID = gc.checkListID
INNER JOIN GoalRequirement gr ON g.goalID = gr.goalID
GROUP BY
    u.username,
    g.goalName,
    gc.goalName,
    g.deadline
HAVING COUNT(gr.goalRequirementID) >= 1
ORDER BY
    Unresolved_Count DESC,
    Target_Deadline ASC;


-- QUERY 2 Measures document demand, vault counts, and processing effort using LEFT JOIN, COUNT, AVG, SUM, GROUP BY, and HAVING
SELECT
    dt.documentTypeName AS Document_Type,
    dt.estimatedProcessingDays AS Base_Processing_Days,
    COUNT(DISTINCT gr.goalID) AS Goals_Requiring_Doc,
    COUNT(d.documentID) AS Vault_Copies_Stored,
    AVG(CAST(dt.estimatedProcessingDays AS FLOAT)) AS Avg_Processing_Days,
    SUM(dt.estimatedProcessingDays) AS Cumulative_Effort_Days
FROM DocumentType dt
LEFT JOIN GoalRequirement gr ON dt.documentTypeID = gr.documentTypeID
LEFT JOIN Document d ON dt.documentTypeID = d.documentTypeID
GROUP BY
    dt.documentTypeName,
    dt.estimatedProcessingDays
HAVING COUNT(d.documentID) >= 0
ORDER BY
    Goals_Requiring_Doc DESC,
    Base_Processing_Days DESC;


-- QUERY 3 Compares vault document counts and logged events across accounts using RIGHT JOIN, INNER JOIN, LEFT JOIN, COUNT, GROUP BY, and HAVING
SELECT
    u.username AS Account_Username,
    CASE WHEN u.isAdmin = 1 THEN 'Admin' ELSE 'Standard' END AS Account_Role,
    COUNT(DISTINCT d.documentID) AS Vault_Documents,
    COUNT(sl.logID) AS Logged_Events
FROM Document d
RIGHT JOIN Vault v ON d.vaultID = v.vaultID
INNER JOIN UserAccount u ON v.userID = u.userID
LEFT JOIN SystemLog sl ON u.userID = sl.affectedUserID
GROUP BY
    u.username,
    u.isAdmin
HAVING COUNT(sl.logID) >= 1
ORDER BY
    Logged_Events DESC,
    Account_Username ASC;





-- VIEWS



-- VIEW 1 Shows user account info without exposing passwords or backup keys
GO
CREATE VIEW Public_Account_View AS
SELECT
    u.userID AS User_ID,
    u.username AS Username,
    CASE WHEN u.isAdmin = 1 THEN 'Administrator' ELSE 'Standard User' END AS Account_Role,
    CASE WHEN u.hasConsent = 1 THEN 'Consented' ELSE 'Not Consented' END AS Privacy_Consent,
    CASE WHEN u.isActive = 1 THEN 'Active' ELSE 'Inactive' END AS Account_Status,
    u.createdDate AS Date_Created
FROM UserAccount u;
GO


-- VIEW 2 Lists all goals currently marked as Active along with their deadline (no username)
GO
CREATE VIEW Active_Goals_View AS
SELECT
g.goalID AS Goal_ID,
g.goalName AS Goal_Name,
g.deadline AS Target_Deadline,
g.goalStatus AS Goal_Status
FROM Goal g;
GO

-- VIEW 3 Lists custom user-created goals that are not tied to a preset checklist (no username)
GO
CREATE VIEW Custom_Goals_View AS
SELECT
g.goalID AS Goal_ID,
g.goalName AS Custom_Goal_Name,
g.dateCreated AS Date_Created,
g.deadline AS Target_Deadline
FROM Goal g
WHERE g.checkListID IS NULL;
GO

-- VIEW 4 Shows required documents, processing days, and instructions for each preset goal (no username)
GO
CREATE VIEW Preset_Goal_Requirements_View AS
SELECT
gc.goalName AS Preset_Goal,
dt.documentTypeName AS Required_Document,
dt.estimatedProcessingDays AS Est_Processing_Days,
rc.instructions AS Instructions
FROM RequirementCheckList rc
INNER JOIN GoalCheckList gc ON rc.checkListID = gc.checkListID
INNER JOIN DocumentType dt ON rc.documentTypeID = dt.documentTypeID;
GO

-- VIEW 5 Shows goal requirements and whether each item is Available, Missing, Expired, or Expiring Soon (no username)
GO
CREATE VIEW Goal_Requirement_Status_View AS
SELECT
g.goalID AS Goal_ID,
g.goalName AS Goal_Name,
dt.documentTypeName AS Required_Document,
gr.status AS Requirement_Status
FROM GoalRequirement gr
INNER JOIN Goal g ON gr.goalID = g.goalID
INNER JOIN DocumentType dt ON gr.documentTypeID = dt.documentTypeID;
GO

-- VIEW 6 Displays all documents saved in vaults with issue and expiry dates (no username)
GO
CREATE VIEW Vault_Documents_View AS
SELECT
d.documentID AS Document_ID,
d.documentName AS Document_Name,
dt.documentTypeName AS Document_Type,
d.issueDate AS Issue_Date,
d.expiryDate AS Expiry_Date
FROM Document d
INNER JOIN Vault v ON d.vaultID = v.vaultID
INNER JOIN DocumentType dt ON d.documentTypeID = dt.documentTypeID;
GO

-- VIEW 7 Calculates how many days remain until each document's expiry date (no username)
GO
CREATE VIEW Expiring_Documents_View AS
SELECT
d.documentName AS Document_Name,
d.expiryDate AS Expiry_Date,
DATEDIFF(DAY, GETDATE(), d.expiryDate) AS Days_Until_Expiry
FROM Document d
INNER JOIN Vault v ON d.vaultID = v.vaultID
WHERE d.expiryDate IS NOT NULL;
GO

-- VIEW 8 Displays prerequisite document rules showing which document is required before another (no username)
GO
CREATE VIEW Prerequisite_Rules_View AS
SELECT
pr.prerequisiteID AS Rule_ID,
td.documentTypeName AS Target_Document,
pd.documentTypeName AS Required_Prerequisite,
pr.prerequisiteDescription AS Rule_Description
FROM PrerequisiteRule pr
INNER JOIN DocumentType td ON pr.documentTypeID = td.documentTypeID
INNER JOIN DocumentType pd ON pr.requiredDocumentTypeID = pd.documentTypeID;
GO

-- VIEW 9 Highlights document types shared across 1 or more goals (no username)
GO
CREATE VIEW Shared_Documents_View AS
SELECT
dt.documentTypeName AS Shared_Document,
COUNT(DISTINCT gr.goalID) AS Goals_Unlocked,
dt.estimatedProcessingDays AS Est_Processing_Days
FROM DocumentType dt
INNER JOIN GoalRequirement gr ON dt.documentTypeID = gr.documentTypeID
GROUP BY
dt.documentTypeName,
dt.estimatedProcessingDays
HAVING COUNT(DISTINCT gr.goalID) >= 1;
GO

-- VIEW 10 Summarizes total requirements and total/average processing days per goal (no username)
GO
CREATE VIEW Goal_Effort_Summary_View AS
SELECT
g.goalID AS Goal_ID,
g.goalName AS Goal_Name,
COUNT(gr.goalRequirementID) AS Total_Requirements,
SUM(dt.estimatedProcessingDays) AS Total_Processing_Days,
AVG(CAST(dt.estimatedProcessingDays AS FLOAT)) AS Avg_Processing_Days
FROM Goal g
INNER JOIN GoalRequirement gr ON g.goalID = gr.goalID
INNER JOIN DocumentType dt ON gr.documentTypeID = dt.documentTypeID
GROUP BY
g.goalID,
g.goalName;
GO

-- VIEW 11 Displays system log entries without affected username (anonymous/non-identifying)
GO
CREATE VIEW System_Logs_View AS
SELECT
sl.logID AS Log_ID,
sl.logDate AS Log_Date,
sl.logType AS Log_Type,
sl.logDetails AS Log_Details
FROM SystemLog sl;
GO

-- Displays sorted outputs from the views for clear user-friendly presentation
SELECT * FROM Public_Account_View ORDER BY User_ID ASC;
SELECT * FROM Active_Goals_View ORDER BY Target_Deadline ASC;
SELECT * FROM Custom_Goals_View ORDER BY Target_Deadline ASC;
SELECT * FROM Preset_Goal_Requirements_View ORDER BY Preset_Goal ASC;
SELECT * FROM Goal_Requirement_Status_View ORDER BY Goal_ID ASC;
SELECT * FROM Vault_Documents_View ORDER BY Document_ID ASC;
SELECT * FROM Expiring_Documents_View ORDER BY Days_Until_Expiry ASC;
SELECT * FROM Prerequisite_Rules_View ORDER BY Rule_ID ASC;
SELECT * FROM Shared_Documents_View ORDER BY Goals_Unlocked DESC;
SELECT * FROM Goal_Effort_Summary_View ORDER BY Total_Processing_Days DESC;
SELECT * FROM System_Logs_View ORDER BY Log_Date DESC;

