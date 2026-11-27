CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;
CREATE TABLE "AspNetRoles" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetRoles" PRIMARY KEY,
    "Name" TEXT NULL,
    "NormalizedName" TEXT NULL,
    "ConcurrencyStamp" TEXT NULL
);

CREATE TABLE "AspNetUsers" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_AspNetUsers" PRIMARY KEY,
    "FullName" TEXT NOT NULL,
    "Team" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CreatedDate" TEXT NOT NULL,
    "UserName" TEXT NULL,
    "NormalizedUserName" TEXT NULL,
    "Email" TEXT NULL,
    "NormalizedEmail" TEXT NULL,
    "EmailConfirmed" INTEGER NOT NULL,
    "PasswordHash" TEXT NULL,
    "SecurityStamp" TEXT NULL,
    "ConcurrencyStamp" TEXT NULL,
    "PhoneNumber" TEXT NULL,
    "PhoneNumberConfirmed" INTEGER NOT NULL,
    "TwoFactorEnabled" INTEGER NOT NULL,
    "LockoutEnd" TEXT NULL,
    "LockoutEnabled" INTEGER NOT NULL,
    "AccessFailedCount" INTEGER NOT NULL
);

CREATE TABLE "AuditLogs" (
    "AuditLogId" INTEGER NOT NULL CONSTRAINT "PK_AuditLogs" PRIMARY KEY AUTOINCREMENT,
    "UserId" TEXT NULL,
    "UserName" TEXT NOT NULL,
    "Action" TEXT NOT NULL,
    "EntityName" TEXT NOT NULL,
    "RecordId" TEXT NOT NULL,
    "OldValue" TEXT NULL,
    "NewValue" TEXT NULL,
    "CreatedDate" TEXT NOT NULL,
    "IpAddress" TEXT NOT NULL,
    "Result" TEXT NOT NULL
);

CREATE TABLE "AspNetRoleClaims" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY AUTOINCREMENT,
    "RoleId" TEXT NOT NULL,
    "ClaimType" TEXT NULL,
    "ClaimValue" TEXT NULL,
    CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserClaims" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY AUTOINCREMENT,
    "UserId" TEXT NOT NULL,
    "ClaimType" TEXT NULL,
    "ClaimValue" TEXT NULL,
    CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserLogins" (
    "LoginProvider" TEXT NOT NULL,
    "ProviderKey" TEXT NOT NULL,
    "ProviderDisplayName" TEXT NULL,
    "UserId" TEXT NOT NULL,
    CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
    CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserRoles" (
    "UserId" TEXT NOT NULL,
    "RoleId" TEXT NOT NULL,
    CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId"),
    CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserTokens" (
    "UserId" TEXT NOT NULL,
    "LoginProvider" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Value" TEXT NULL,
    CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
    CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Customer" (
    "CustomerId" TEXT NOT NULL CONSTRAINT "PK_Customer" PRIMARY KEY,
    "CustomerCode" TEXT NOT NULL,
    "CustomerName" TEXT NOT NULL,
    "AssignedTo" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "Notes" TEXT NOT NULL,
    "CreatedDate" TEXT NOT NULL,
    "ModifiedDate" TEXT NOT NULL,
    "CreatedBy" TEXT NOT NULL,
    "IsDeleted" INTEGER NOT NULL,
    "Version" TEXT NOT NULL,
    "Email" TEXT COLLATE NOCASE NOT NULL,
    "Phone" TEXT NOT NULL,
    "CompanyName" TEXT NOT NULL,
    "Address" TEXT NOT NULL,
    "City" TEXT NOT NULL,
    "State" TEXT NOT NULL,
    CONSTRAINT "FK_Customer_AspNetUsers_AssignedTo" FOREIGN KEY ("AssignedTo") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Lead" (
    "LeadId" TEXT NOT NULL CONSTRAINT "PK_Lead" PRIMARY KEY,
    "LeadCode" TEXT NOT NULL,
    "LeadName" TEXT NOT NULL,
    "AssignedTo" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "Notes" TEXT NOT NULL,
    "CreatedDate" TEXT NOT NULL,
    "ModifiedDate" TEXT NOT NULL,
    "CreatedBy" TEXT NOT NULL,
    "IsDeleted" INTEGER NOT NULL,
    "Version" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "Phone" TEXT NOT NULL,
    "CompanyName" TEXT NOT NULL,
    "Source" TEXT NOT NULL,
    "Priority" TEXT NOT NULL,
    "ExpectedValue" TEXT NOT NULL,
    "ConvertedCustomerId" TEXT NULL,
    "ConvertedDate" TEXT NULL,
    CONSTRAINT "CK_Lead_Value" CHECK (ExpectedValue >= 0),
    CONSTRAINT "FK_Lead_AspNetUsers_AssignedTo" FOREIGN KEY ("AssignedTo") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Lead_Customer_ConvertedCustomerId" FOREIGN KEY ("ConvertedCustomerId") REFERENCES "Customer" ("CustomerId") ON DELETE RESTRICT
);

CREATE TABLE "Opportunity" (
    "OpportunityId" TEXT NOT NULL CONSTRAINT "PK_Opportunity" PRIMARY KEY,
    "OpportunityCode" TEXT NOT NULL,
    "OpportunityName" TEXT NOT NULL,
    "AssignedTo" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "Notes" TEXT NOT NULL,
    "CreatedDate" TEXT NOT NULL,
    "ModifiedDate" TEXT NOT NULL,
    "CreatedBy" TEXT NOT NULL,
    "IsDeleted" INTEGER NOT NULL,
    "Version" TEXT NOT NULL,
    "CustomerId" TEXT NOT NULL,
    "LeadId" TEXT NULL,
    "Stage" TEXT NOT NULL,
    "Amount" TEXT NOT NULL,
    "Probability" INTEGER NOT NULL,
    "ExpectedCloseDate" TEXT NOT NULL,
    "ClosedDate" TEXT NULL,
    "Source" TEXT NOT NULL,
    CONSTRAINT "CK_Opportunity_AmountProbability" CHECK (Amount > 0 AND Probability >= 0 AND Probability <= 100),
    CONSTRAINT "FK_Opportunity_AspNetUsers_AssignedTo" FOREIGN KEY ("AssignedTo") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Opportunity_Customer_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customer" ("CustomerId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Opportunity_Lead_LeadId" FOREIGN KEY ("LeadId") REFERENCES "Lead" ("LeadId") ON DELETE RESTRICT
);

CREATE TABLE "Activity" (
    "ActivityId" TEXT NOT NULL CONSTRAINT "PK_Activity" PRIMARY KEY,
    "ActivityCode" TEXT NOT NULL,
    "Subject" TEXT NOT NULL,
    "AssignedTo" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "CreatedDate" TEXT NOT NULL,
    "ModifiedDate" TEXT NOT NULL,
    "CreatedBy" TEXT NOT NULL,
    "IsDeleted" INTEGER NOT NULL,
    "Version" TEXT NOT NULL,
    "CustomerId" TEXT NULL,
    "LeadId" TEXT NULL,
    "OpportunityId" TEXT NULL,
    "ActivityType" TEXT NOT NULL,
    "ActivityDate" TEXT NOT NULL,
    CONSTRAINT "CK_Activity_Relation" CHECK ((CustomerId IS NOT NULL) + (LeadId IS NOT NULL) + (OpportunityId IS NOT NULL) = 1),
    CONSTRAINT "FK_Activity_AspNetUsers_AssignedTo" FOREIGN KEY ("AssignedTo") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Activity_Customer_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customer" ("CustomerId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Activity_Lead_LeadId" FOREIGN KEY ("LeadId") REFERENCES "Lead" ("LeadId") ON DELETE RESTRICT,
    CONSTRAINT "FK_Activity_Opportunity_OpportunityId" FOREIGN KEY ("OpportunityId") REFERENCES "Opportunity" ("OpportunityId") ON DELETE RESTRICT
);

CREATE TABLE "FollowUp" (
    "FollowUpId" TEXT NOT NULL CONSTRAINT "PK_FollowUp" PRIMARY KEY,
    "FollowUpCode" TEXT NOT NULL,
    "Subject" TEXT NOT NULL,
    "AssignedTo" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "Remarks" TEXT NOT NULL,
    "CreatedDate" TEXT NOT NULL,
    "ModifiedDate" TEXT NOT NULL,
    "CreatedBy" TEXT NOT NULL,
    "IsDeleted" INTEGER NOT NULL,
    "Version" TEXT NOT NULL,
    "CustomerId" TEXT NULL,
    "LeadId" TEXT NULL,
    "OpportunityId" TEXT NULL,
    "FollowUpDate" TEXT NOT NULL,
    "FollowUpType" TEXT NOT NULL,
    "CompletedDate" TEXT NULL,
    CONSTRAINT "CK_FollowUp_Relation" CHECK ((CustomerId IS NOT NULL) + (LeadId IS NOT NULL) + (OpportunityId IS NOT NULL) = 1),
    CONSTRAINT "FK_FollowUp_AspNetUsers_AssignedTo" FOREIGN KEY ("AssignedTo") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_FollowUp_Customer_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customer" ("CustomerId") ON DELETE RESTRICT,
    CONSTRAINT "FK_FollowUp_Lead_LeadId" FOREIGN KEY ("LeadId") REFERENCES "Lead" ("LeadId") ON DELETE RESTRICT,
    CONSTRAINT "FK_FollowUp_Opportunity_OpportunityId" FOREIGN KEY ("OpportunityId") REFERENCES "Opportunity" ("OpportunityId") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_Activity_ActivityCode" ON "Activity" ("ActivityCode");

CREATE INDEX "IX_Activity_AssignedTo_IsDeleted" ON "Activity" ("AssignedTo", "IsDeleted");

CREATE INDEX "IX_Activity_CreatedDate" ON "Activity" ("CreatedDate");

CREATE INDEX "IX_Activity_CustomerId" ON "Activity" ("CustomerId");

CREATE INDEX "IX_Activity_LeadId" ON "Activity" ("LeadId");

CREATE INDEX "IX_Activity_OpportunityId" ON "Activity" ("OpportunityId");

CREATE INDEX "IX_AspNetRoleClaims_RoleId" ON "AspNetRoleClaims" ("RoleId");

CREATE UNIQUE INDEX "RoleNameIndex" ON "AspNetRoles" ("NormalizedName");

CREATE INDEX "IX_AspNetUserClaims_UserId" ON "AspNetUserClaims" ("UserId");

CREATE INDEX "IX_AspNetUserLogins_UserId" ON "AspNetUserLogins" ("UserId");

CREATE INDEX "IX_AspNetUserRoles_RoleId" ON "AspNetUserRoles" ("RoleId");

CREATE INDEX "EmailIndex" ON "AspNetUsers" ("NormalizedEmail");

CREATE UNIQUE INDEX "UserNameIndex" ON "AspNetUsers" ("NormalizedUserName");

CREATE INDEX "IX_AuditLogs_EntityName_CreatedDate" ON "AuditLogs" ("EntityName", "CreatedDate");

CREATE INDEX "IX_AuditLogs_UserId" ON "AuditLogs" ("UserId");

CREATE INDEX "IX_Customer_AssignedTo_IsDeleted" ON "Customer" ("AssignedTo", "IsDeleted");

CREATE INDEX "IX_Customer_CreatedDate" ON "Customer" ("CreatedDate");

CREATE UNIQUE INDEX "IX_Customer_CustomerCode" ON "Customer" ("CustomerCode");

CREATE UNIQUE INDEX "IX_Customer_Email" ON "Customer" ("Email");

CREATE UNIQUE INDEX "IX_Customer_Phone" ON "Customer" ("Phone");

CREATE INDEX "IX_FollowUp_AssignedTo_IsDeleted" ON "FollowUp" ("AssignedTo", "IsDeleted");

CREATE INDEX "IX_FollowUp_CreatedDate" ON "FollowUp" ("CreatedDate");

CREATE INDEX "IX_FollowUp_CustomerId" ON "FollowUp" ("CustomerId");

CREATE UNIQUE INDEX "IX_FollowUp_FollowUpCode" ON "FollowUp" ("FollowUpCode");

CREATE INDEX "IX_FollowUp_LeadId" ON "FollowUp" ("LeadId");

CREATE INDEX "IX_FollowUp_OpportunityId" ON "FollowUp" ("OpportunityId");

CREATE INDEX "IX_FollowUp_Status_FollowUpDate" ON "FollowUp" ("Status", "FollowUpDate");

CREATE INDEX "IX_Lead_AssignedTo_IsDeleted" ON "Lead" ("AssignedTo", "IsDeleted");

CREATE INDEX "IX_Lead_ConvertedCustomerId" ON "Lead" ("ConvertedCustomerId");

CREATE INDEX "IX_Lead_CreatedDate" ON "Lead" ("CreatedDate");

CREATE UNIQUE INDEX "IX_Lead_LeadCode" ON "Lead" ("LeadCode");

CREATE INDEX "IX_Opportunity_AssignedTo_IsDeleted" ON "Opportunity" ("AssignedTo", "IsDeleted");

CREATE INDEX "IX_Opportunity_CreatedDate" ON "Opportunity" ("CreatedDate");

CREATE INDEX "IX_Opportunity_CustomerId" ON "Opportunity" ("CustomerId");

CREATE INDEX "IX_Opportunity_LeadId" ON "Opportunity" ("LeadId");

CREATE UNIQUE INDEX "IX_Opportunity_OpportunityCode" ON "Opportunity" ("OpportunityCode");

CREATE INDEX "IX_Opportunity_Stage_ExpectedCloseDate" ON "Opportunity" ("Stage", "ExpectedCloseDate");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261127135330_InitialCreate', '10.0.15');

COMMIT;

BEGIN TRANSACTION;
CREATE TRIGGER AuditLog_NoUpdate BEFORE UPDATE ON AuditLogs BEGIN SELECT RAISE(ABORT, 'Audit records are append-only.'); END;

CREATE TRIGGER AuditLog_NoDelete BEFORE DELETE ON AuditLogs BEGIN SELECT RAISE(ABORT, 'Audit records are append-only.'); END;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261127135400_ProtectAuditLog', '10.0.15');

COMMIT;

