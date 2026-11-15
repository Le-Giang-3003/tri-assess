IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] int NULL,
        [Action] nvarchar(50) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(64) NOT NULL,
        [OldValues] nvarchar(max) NULL,
        [NewValues] nvarchar(max) NULL,
        [IpAddress] nvarchar(45) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [Roles] (
        [Id] int NOT NULL,
        [Name] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [SystemSettings] (
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsRequired] bit NOT NULL,
        [UpdatedByUserId] int NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Key])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [Email] nvarchar(256) NOT NULL,
        [GoogleSubjectId] nvarchar(64) NULL,
        [FullName] nvarchar(150) NOT NULL,
        [PasswordHash] nvarchar(255) NULL,
        [PasswordSetAt] datetime2 NULL,
        [FailedLoginCount] int NOT NULL DEFAULT 0,
        [LockoutEndAt] datetime2 NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [LastLoginAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [Lecturers] (
        [UserId] int NOT NULL,
        [LecturerCode] nvarchar(20) NOT NULL,
        [Department] nvarchar(100) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Lecturers] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_Lecturers_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [PasswordResetTokens] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [TokenHash] char(64) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [UsedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PasswordResetTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [PrivacyNoticeAcknowledgements] (
        [UserId] int NOT NULL,
        [NoticeVersion] nvarchar(20) NOT NULL,
        [AcknowledgedAt] datetime2 NOT NULL,
        [IpAddress] nvarchar(45) NULL,
        CONSTRAINT [PK_PrivacyNoticeAcknowledgements] PRIMARY KEY ([UserId], [NoticeVersion]),
        CONSTRAINT [FK_PrivacyNoticeAcknowledgements_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [TokenHash] char(64) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [RevokedAt] datetime2 NULL,
        [ReplacedByTokenId] int NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_RefreshTokens_ReplacedByTokenId] FOREIGN KEY ([ReplacedByTokenId]) REFERENCES [RefreshTokens] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [Students] (
        [UserId] int NOT NULL,
        [StudentCode] nvarchar(20) NOT NULL,
        [Major] nvarchar(50) NULL,
        [Cohort] nvarchar(10) NULL,
        [GitHubUsername] nvarchar(100) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Students] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_Students_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE TABLE [UserRoles] (
        [UserId] int NOT NULL,
        [RoleId] int NOT NULL,
        [AssignedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] ON;
    EXEC(N'INSERT INTO [Roles] ([Id], [Name])
    VALUES (1, N''Admin''),
    (2, N''ProgramManager''),
    (3, N''Lecturer''),
    (4, N''Student'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
        SET IDENTITY_INSERT [Roles] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Entity] ON [AuditLogs] ([EntityType], [EntityId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_UserId_CreatedAt] ON [AuditLogs] ([UserId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Lecturers_LecturerCode] ON [Lecturers] ([LecturerCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE INDEX [IX_PasswordResetTokens_UserId_CreatedAt] ON [PasswordResetTokens] ([UserId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_PasswordResetTokens_TokenHash] ON [PasswordResetTokens] ([TokenHash]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_ReplacedByTokenId] ON [RefreshTokens] ([ReplacedByTokenId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId_RevokedAt] ON [RefreshTokens] ([UserId], [RevokedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Roles_Name] ON [Roles] ([Name]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Students_GitHubUsername] ON [Students] ([GitHubUsername]) WHERE [GitHubUsername] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Students_StudentCode] ON [Students] ([StudentCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [UserRoles] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Users_Email] ON [Users] ([Email]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Users_GoogleSubjectId] ON [Users] ([GoogleSubjectId]) WHERE [GoogleSubjectId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261019081913_InitialAuthSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261019081913_InitialAuthSchema', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021013152_RefreshTokenRevokedAtConcurrencyToken'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261021013152_RefreshTokenRevokedAtConcurrencyToken', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021022126_PrivacyNoticeResearchConsent'
)
BEGIN
    ALTER TABLE [PrivacyNoticeAcknowledgements] ADD [ResearchConsent] bit NOT NULL DEFAULT CAST(0 AS bit);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021022126_PrivacyNoticeResearchConsent'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261021022126_PrivacyNoticeResearchConsent', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021023034_UserLoginCountersConcurrencyTokens'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261021023034_UserLoginCountersConcurrencyTokens', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    DELETE FROM [PrivacyNoticeAcknowledgements];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    DELETE FROM [SystemSettings] WHERE [Key] LIKE 'privacy.%';
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    ALTER TABLE [PrivacyNoticeAcknowledgements] DROP CONSTRAINT [PK_PrivacyNoticeAcknowledgements];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[PrivacyNoticeAcknowledgements]') AND [c].[name] = N'NoticeVersion');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [PrivacyNoticeAcknowledgements] DROP CONSTRAINT [' + @var0 + '];');
    ALTER TABLE [PrivacyNoticeAcknowledgements] ALTER COLUMN [NoticeVersion] int NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    ALTER TABLE [PrivacyNoticeAcknowledgements] ADD CONSTRAINT [PK_PrivacyNoticeAcknowledgements] PRIMARY KEY ([UserId], [NoticeVersion]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    CREATE TABLE [PrivacyNoticeVersions] (
        [Version] int NOT NULL,
        [DataCollected] nvarchar(2000) NOT NULL,
        [Purposes] nvarchar(2000) NOT NULL,
        [Retention] nvarchar(1000) NOT NULL,
        [LlmDisclosure] nvarchar(2000) NOT NULL,
        [Contact] nvarchar(500) NOT NULL,
        [ContentMarkdown] nvarchar(max) NOT NULL,
        [EffectiveAt] datetime2 NOT NULL,
        [PublishedAt] datetime2 NOT NULL,
        [PublishedByUserId] int NULL,
        [WithdrawnAt] datetime2 NULL,
        [WithdrawnByUserId] int NULL,
        CONSTRAINT [PK_PrivacyNoticeVersions] PRIMARY KEY ([Version]),
        CONSTRAINT [CK_PrivacyNoticeVersions_Withdrawn] CHECK (([WithdrawnAt] IS NULL AND [WithdrawnByUserId] IS NULL) OR ([WithdrawnAt] IS NOT NULL AND [WithdrawnByUserId] IS NOT NULL)),
        CONSTRAINT [CK_PrivacyNoticeVersions_WithdrawnBeforeEffective] CHECK ([WithdrawnAt] IS NULL OR [WithdrawnAt] < [EffectiveAt]),
        CONSTRAINT [FK_PrivacyNoticeVersions_Users_PublishedByUserId] FOREIGN KEY ([PublishedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PrivacyNoticeVersions_Users_WithdrawnByUserId] FOREIGN KEY ([WithdrawnByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    CREATE INDEX [IX_PrivacyNoticeAcknowledgements_NoticeVersion] ON [PrivacyNoticeAcknowledgements] ([NoticeVersion]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_PrivacyNoticeVersions_EffectiveAt] ON [PrivacyNoticeVersions] ([EffectiveAt]) WHERE [WithdrawnAt] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    CREATE INDEX [IX_PrivacyNoticeVersions_PublishedByUserId] ON [PrivacyNoticeVersions] ([PublishedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    CREATE INDEX [IX_PrivacyNoticeVersions_WithdrawnByUserId] ON [PrivacyNoticeVersions] ([WithdrawnByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    ALTER TABLE [PrivacyNoticeAcknowledgements] ADD CONSTRAINT [FK_PrivacyNoticeAcknowledgements_PrivacyNoticeVersions_NoticeVersion] FOREIGN KEY ([NoticeVersion]) REFERENCES [PrivacyNoticeVersions] ([Version]) ON DELETE NO ACTION;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261021061733_PrivacyNoticeVersions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261021061733_PrivacyNoticeVersions', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [ArtifactTypes] (
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ArtifactTypes] PRIMARY KEY ([Code])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [AssessmentFrameworks] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(30) NOT NULL,
        [Version] int NOT NULL,
        [MilestoneType] nvarchar(30) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [SourceDocument] nvarchar(300) NULL,
        [SupersedesFrameworkId] int NULL,
        [PassScoreThreshold] decimal(18,4) NULL,
        [Status] nvarchar(30) NOT NULL,
        [PublishedAt] datetime2 NULL,
        [PublishedByUserId] int NULL,
        [CreatedByUserId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AssessmentFrameworks] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AssessmentFrameworks_MilestoneType] CHECK ([MilestoneType] IN ('ScopeReview', 'DesignReview', 'EligibilityCommittee', 'DefenseCommittee')),
        CONSTRAINT [CK_AssessmentFrameworks_PassScoreThreshold] CHECK ([MilestoneType] = 'DefenseCommittee' OR [PassScoreThreshold] IS NULL),
        CONSTRAINT [CK_AssessmentFrameworks_PublishedMetadata] CHECK ([Status] <> 'Published' OR ([PublishedAt] IS NOT NULL AND [PublishedByUserId] IS NOT NULL)),
        CONSTRAINT [CK_AssessmentFrameworks_Status] CHECK ([Status] IN ('Draft', 'Published', 'Archived')),
        CONSTRAINT [CK_AssessmentFrameworks_Version] CHECK ([Version] >= 1),
        CONSTRAINT [FK_AssessmentFrameworks_AssessmentFrameworks_SupersedesFrameworkId] FOREIGN KEY ([SupersedesFrameworkId]) REFERENCES [AssessmentFrameworks] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [Terms] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(10) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [BaselineDeadline] datetime2 NULL,
        [AiEnabled] bit NOT NULL DEFAULT CAST(1 AS bit),
        [Status] nvarchar(30) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Terms] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Terms_EndDateAfterStartDate] CHECK ([EndDate] > [StartDate]),
        CONSTRAINT [CK_Terms_Status] CHECK ([Status] IN ('Upcoming', 'Active', 'Closed'))
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [AssessmentRounds] (
        [Id] int NOT NULL IDENTITY,
        [TermId] int NOT NULL,
        [MilestoneType] nvarchar(30) NOT NULL,
        [OutcomeMode] nvarchar(30) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Sequence] int NOT NULL,
        [FrameworkId] int NULL,
        [SourceRoundId] int NULL,
        [SlotRegistrationDeadline] datetime2 NULL,
        [FinalizeCutoffHours] int NOT NULL DEFAULT 0,
        [RequiredTeamSlots] int NOT NULL DEFAULT 10,
        [TeamsPerCouncilSlot] int NOT NULL DEFAULT 3,
        [MaxSessionsPerLecturer] int NULL,
        [ReviewerPolicy] nvarchar(30) NOT NULL,
        [DecisionPublishHours] int NOT NULL DEFAULT 48,
        [Status] nvarchar(30) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AssessmentRounds] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AssessmentRounds_DecisionPublishHours] CHECK ([DecisionPublishHours] >= 1),
        CONSTRAINT [CK_AssessmentRounds_FinalizeCutoffHours] CHECK ([FinalizeCutoffHours] >= 0),
        CONSTRAINT [CK_AssessmentRounds_FrameworkOrSourceRound] CHECK (([MilestoneType] = 'SecondDefense' AND [FrameworkId] IS NULL AND [SourceRoundId] IS NOT NULL) OR ([MilestoneType] <> 'SecondDefense' AND [FrameworkId] IS NOT NULL AND [SourceRoundId] IS NULL)),
        CONSTRAINT [CK_AssessmentRounds_MilestoneType] CHECK ([MilestoneType] IN ('ScopeReview', 'DesignReview', 'EligibilityCommittee', 'DefenseCommittee', 'SecondDefense')),
        CONSTRAINT [CK_AssessmentRounds_OutcomeMode] CHECK ([OutcomeMode] IN ('None', 'ClaimCeiling', 'ScoreMatrix')),
        CONSTRAINT [CK_AssessmentRounds_RequiredTeamSlots] CHECK ([RequiredTeamSlots] >= 1),
        CONSTRAINT [CK_AssessmentRounds_ReviewerPolicy] CHECK ([ReviewerPolicy] IN ('Free', 'KeepAtLeastOne', 'AllNew')),
        CONSTRAINT [CK_AssessmentRounds_Sequence] CHECK ([Sequence] >= 1),
        CONSTRAINT [CK_AssessmentRounds_Status] CHECK ([Status] IN ('Draft', 'SlotRegistration', 'Scheduling', 'Submission', 'Reviewing', 'Closed')),
        CONSTRAINT [CK_AssessmentRounds_TeamsPerCouncilSlot] CHECK ([TeamsPerCouncilSlot] >= 1),
        CONSTRAINT [FK_AssessmentRounds_AssessmentFrameworks_FrameworkId] FOREIGN KEY ([FrameworkId]) REFERENCES [AssessmentFrameworks] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AssessmentRounds_AssessmentRounds_SourceRoundId] FOREIGN KEY ([SourceRoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AssessmentRounds_Terms_TermId] FOREIGN KEY ([TermId]) REFERENCES [Terms] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [ImportBatches] (
        [Id] int NOT NULL IDENTITY,
        [ImportType] nvarchar(30) NOT NULL,
        [TermId] int NULL,
        [FileName] nvarchar(255) NOT NULL,
        [StorageKey] nvarchar(500) NOT NULL,
        [ImportedByUserId] int NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [TotalRows] int NOT NULL,
        [SucceededRows] int NOT NULL,
        [FailedRows] int NOT NULL,
        [ErrorDetails] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        CONSTRAINT [PK_ImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ImportBatches_ImportType] CHECK ([ImportType] IN ('TeamList', 'LecturerList')),
        CONSTRAINT [CK_ImportBatches_Status] CHECK ([Status] IN ('Processing', 'Completed', 'Failed')),
        CONSTRAINT [CK_ImportBatches_TermRequiredForTeamList] CHECK ([ImportType] = 'LecturerList' OR [TermId] IS NOT NULL),
        CONSTRAINT [FK_ImportBatches_Terms_TermId] FOREIGN KEY ([TermId]) REFERENCES [Terms] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ImportBatches_Users_ImportedByUserId] FOREIGN KEY ([ImportedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [OgaComponents] (
        [Id] int NOT NULL IDENTITY,
        [TermId] int NOT NULL,
        [ReportNo] tinyint NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [WeightPercent] decimal(5,2) NOT NULL,
        [MinPartScore] decimal(4,2) NOT NULL DEFAULT 2.0,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_OgaComponents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OgaComponents_MinPartScore] CHECK (CAST([MinPartScore] AS REAL) BETWEEN 0 AND 10),
        CONSTRAINT [CK_OgaComponents_ReportNo] CHECK ([ReportNo] BETWEEN 1 AND 7),
        CONSTRAINT [CK_OgaComponents_WeightPercent] CHECK (CAST([WeightPercent] AS REAL) >= 0),
        CONSTRAINT [FK_OgaComponents_Terms_TermId] FOREIGN KEY ([TermId]) REFERENCES [Terms] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [TermClones] (
        [Id] int NOT NULL IDENTITY,
        [SourceTermId] int NOT NULL,
        [TargetTermId] int NOT NULL,
        [FrameworkStrategy] nvarchar(30) NOT NULL,
        [CreatedRoundIds] nvarchar(max) NOT NULL,
        [ClonedByUserId] int NOT NULL,
        [ClonedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TermClones] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TermClones_DifferentTerms] CHECK ([SourceTermId] <> [TargetTermId]),
        CONSTRAINT [CK_TermClones_FrameworkStrategy] CHECK ([FrameworkStrategy] IN ('KeepVersion', 'LatestPublished')),
        CONSTRAINT [FK_TermClones_Terms_SourceTermId] FOREIGN KEY ([SourceTermId]) REFERENCES [Terms] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TermClones_Terms_TargetTermId] FOREIGN KEY ([TargetTermId]) REFERENCES [Terms] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TermClones_Users_ClonedByUserId] FOREIGN KEY ([ClonedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [RoundCouncilRoles] (
        [RoundId] int NOT NULL,
        [CouncilRole] nvarchar(30) NOT NULL,
        [MemberCount] int NOT NULL,
        CONSTRAINT [PK_RoundCouncilRoles] PRIMARY KEY ([RoundId], [CouncilRole]),
        CONSTRAINT [CK_RoundCouncilRoles_CouncilRole] CHECK ([CouncilRole] IN ('Chair', 'Reviewer', 'Secretary')),
        CONSTRAINT [CK_RoundCouncilRoles_MemberCount] CHECK ([MemberCount] >= 1),
        CONSTRAINT [FK_RoundCouncilRoles_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [RoundRequiredArtifactTypes] (
        [RoundId] int NOT NULL,
        [ArtifactTypeCode] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_RoundRequiredArtifactTypes] PRIMARY KEY ([RoundId], [ArtifactTypeCode]),
        CONSTRAINT [FK_RoundRequiredArtifactTypes_ArtifactTypes_ArtifactTypeCode] FOREIGN KEY ([ArtifactTypeCode]) REFERENCES [ArtifactTypes] ([Code]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RoundRequiredArtifactTypes_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [Teams] (
        [Id] int NOT NULL IDENTITY,
        [TermId] int NOT NULL,
        [ProjectCode] nvarchar(20) NOT NULL,
        [NameEn] nvarchar(300) NOT NULL,
        [NameVi] nvarchar(300) NULL,
        [Description] nvarchar(max) NULL,
        [Status] nvarchar(30) NOT NULL,
        [ImportBatchId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Teams] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Teams_Status] CHECK ([Status] IN ('Active', 'Suspended', 'Completed')),
        CONSTRAINT [FK_Teams_ImportBatches_ImportBatchId] FOREIGN KEY ([ImportBatchId]) REFERENCES [ImportBatches] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_Teams_Terms_TermId] FOREIGN KEY ([TermId]) REFERENCES [Terms] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [OgaScores] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [StudentId] int NOT NULL,
        [ReportNo] tinyint NOT NULL,
        [Score] decimal(4,2) NOT NULL,
        [EnteredByLecturerId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_OgaScores] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OgaScores_ReportNo] CHECK ([ReportNo] BETWEEN 1 AND 7),
        CONSTRAINT [CK_OgaScores_Score] CHECK (CAST([Score] AS REAL) BETWEEN 0 AND 10),
        CONSTRAINT [FK_OgaScores_Lecturers_EnteredByLecturerId] FOREIGN KEY ([EnteredByLecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OgaScores_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OgaScores_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [TeamMembers] (
        [TeamId] int NOT NULL,
        [StudentId] int NOT NULL,
        [IsLeader] bit NOT NULL,
        [JoinedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TeamMembers] PRIMARY KEY ([TeamId], [StudentId]),
        CONSTRAINT [FK_TeamMembers_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeamMembers_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE TABLE [TeamSupervisors] (
        [TeamId] int NOT NULL,
        [LecturerId] int NOT NULL,
        [IsPrimary] bit NOT NULL,
        CONSTRAINT [PK_TeamSupervisors] PRIMARY KEY ([TeamId], [LecturerId]),
        CONSTRAINT [FK_TeamSupervisors_Lecturers_LecturerId] FOREIGN KEY ([LecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeamSupervisors_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'CreatedAt', N'IsActive', N'Name', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[ArtifactTypes]'))
        SET IDENTITY_INSERT [ArtifactTypes] ON;
    EXEC(N'INSERT INTO [ArtifactTypes] ([Code], [CreatedAt], [IsActive], [Name], [SortOrder], [UpdatedAt])
    VALUES (N''DemoScript'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Kịch bản demo'', 10, ''2026-10-23T00:00:00.0000000Z''),
    (N''DemoVideo'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Video demo'', 13, ''2026-10-23T00:00:00.0000000Z''),
    (N''Diagrams'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Sơ đồ thiết kế'', 11, ''2026-10-23T00:00:00.0000000Z''),
    (N''ProjectTracking'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Project tracking'', 9, ''2026-10-23T00:00:00.0000000Z''),
    (N''Report1'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Report 1 — Project Introduction'', 2, ''2026-10-23T00:00:00.0000000Z''),
    (N''Report2'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Report 2 — Project Management Plan'', 3, ''2026-10-23T00:00:00.0000000Z''),
    (N''Report3'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Report 3 — Software Requirement Specification'', 4, ''2026-10-23T00:00:00.0000000Z''),
    (N''Report4'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Report 4 — Software Design Description'', 5, ''2026-10-23T00:00:00.0000000Z''),
    (N''Report5'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Report 5 — Software Testing Documentation'', 6, ''2026-10-23T00:00:00.0000000Z''),
    (N''Report6'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Report 6 — Installation Guide'', 7, ''2026-10-23T00:00:00.0000000Z''),
    (N''Slide'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Slide trình bày'', 1, ''2026-10-23T00:00:00.0000000Z''),
    (N''SourcePackage'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Gói mã nguồn'', 12, ''2026-10-23T00:00:00.0000000Z''),
    (N''TestReport'', ''2026-10-23T00:00:00.0000000Z'', CAST(1 AS bit), N''Báo cáo kiểm thử'', 8, ''2026-10-23T00:00:00.0000000Z'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Code', N'CreatedAt', N'IsActive', N'Name', N'SortOrder', N'UpdatedAt') AND [object_id] = OBJECT_ID(N'[ArtifactTypes]'))
        SET IDENTITY_INSERT [ArtifactTypes] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_AssessmentFrameworks_MilestoneType_Status_Version] ON [AssessmentFrameworks] ([MilestoneType], [Status], [Version]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_AssessmentFrameworks_SupersedesFrameworkId] ON [AssessmentFrameworks] ([SupersedesFrameworkId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE UNIQUE INDEX [UX_AssessmentFrameworks_Code_Version] ON [AssessmentFrameworks] ([Code], [Version]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_AssessmentRounds_FrameworkId] ON [AssessmentRounds] ([FrameworkId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_AssessmentRounds_SourceRoundId] ON [AssessmentRounds] ([SourceRoundId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE UNIQUE INDEX [UX_AssessmentRounds_TermId_Sequence] ON [AssessmentRounds] ([TermId], [Sequence]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_ImportBatches_ImportedByUserId] ON [ImportBatches] ([ImportedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_ImportBatches_TermId_CreatedAt] ON [ImportBatches] ([TermId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE UNIQUE INDEX [UX_OgaComponents_TermId_ReportNo] ON [OgaComponents] ([TermId], [ReportNo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_OgaScores_EnteredByLecturerId] ON [OgaScores] ([EnteredByLecturerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_OgaScores_StudentId] ON [OgaScores] ([StudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE UNIQUE INDEX [UX_OgaScores_TeamId_StudentId_ReportNo] ON [OgaScores] ([TeamId], [StudentId], [ReportNo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_RoundRequiredArtifactTypes_ArtifactTypeCode] ON [RoundRequiredArtifactTypes] ([ArtifactTypeCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_TeamMembers_StudentId] ON [TeamMembers] ([StudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_TeamMembers_TeamId_Leader] ON [TeamMembers] ([TeamId]) WHERE [IsLeader] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_Teams_ImportBatchId] ON [Teams] ([ImportBatchId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Teams_TermId_ProjectCode] ON [Teams] ([TermId], [ProjectCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_TeamSupervisors_LecturerId] ON [TeamSupervisors] ([LecturerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_TeamSupervisors_TeamId_Primary] ON [TeamSupervisors] ([TeamId]) WHERE [IsPrimary] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_TermClones_ClonedByUserId] ON [TermClones] ([ClonedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE INDEX [IX_TermClones_SourceTermId] ON [TermClones] ([SourceTermId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE UNIQUE INDEX [UX_TermClones_TargetTermId] ON [TermClones] ([TargetTermId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Terms_Code] ON [Terms] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261022185915_AcdAcademicSetup'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261022185915_AcdAcademicSetup', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE TABLE [DemoWorkflows] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [Code] nvarchar(10) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Actors] nvarchar(300) NOT NULL,
        [Preconditions] nvarchar(1000) NULL,
        [ExpectedResult] nvarchar(1000) NOT NULL,
        [HasExceptionBranch] bit NOT NULL,
        [DurationMinutes] int NOT NULL,
        [PresenterStudentId] int NULL,
        [SortOrder] int NOT NULL,
        [FrozenAt] datetime2 NULL,
        [DemoResult] nvarchar(30) NOT NULL DEFAULT N'NotDemoed',
        [DemoNote] nvarchar(1000) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_DemoWorkflows] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DemoWorkflows_DemoResult] CHECK ([DemoResult] IN ('NotDemoed', 'Passed', 'Failed')),
        CONSTRAINT [CK_DemoWorkflows_DurationMinutes] CHECK ([DurationMinutes] BETWEEN 1 AND 60),
        CONSTRAINT [FK_DemoWorkflows_Students_PresenterStudentId] FOREIGN KEY ([PresenterStudentId]) REFERENCES [Students] ([UserId]) ON DELETE SET NULL,
        CONSTRAINT [FK_DemoWorkflows_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE TABLE [RegistrationFormVersions] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [VersionLabel] nvarchar(10) NOT NULL,
        [Sequence] int NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [FileName] nvarchar(255) NULL,
        [StorageKey] nvarchar(500) NULL,
        [Sha256] char(64) NULL,
        [SubmittedAt] datetime2 NULL,
        [ApprovedByLecturerId] int NULL,
        [ApprovedAt] datetime2 NULL,
        [ReturnComment] nvarchar(2000) NULL,
        [BaselineAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_RegistrationFormVersions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RegistrationFormVersions_ApprovedMetadata] CHECK ([Status] NOT IN ('Approved', 'Baseline') OR ([ApprovedAt] IS NOT NULL AND [ApprovedByLecturerId] IS NOT NULL)),
        CONSTRAINT [CK_RegistrationFormVersions_BaselineAt] CHECK (([Status] = 'Baseline' AND [BaselineAt] IS NOT NULL) OR ([Status] <> 'Baseline' AND [BaselineAt] IS NULL)),
        CONSTRAINT [CK_RegistrationFormVersions_ReturnedHasComment] CHECK (NOT ([Status] = 'Draft' AND [SubmittedAt] IS NOT NULL) OR [ReturnComment] IS NOT NULL),
        CONSTRAINT [CK_RegistrationFormVersions_Sequence] CHECK ([Sequence] >= 1),
        CONSTRAINT [CK_RegistrationFormVersions_Status] CHECK ([Status] IN ('Draft', 'Submitted', 'Approved', 'Baseline')),
        CONSTRAINT [CK_RegistrationFormVersions_SubmittedHasFile] CHECK ([Status] = 'Draft' OR ([FileName] IS NOT NULL AND [StorageKey] IS NOT NULL AND [Sha256] IS NOT NULL AND [SubmittedAt] IS NOT NULL)),
        CONSTRAINT [FK_RegistrationFormVersions_Lecturers_ApprovedByLecturerId] FOREIGN KEY ([ApprovedByLecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_RegistrationFormVersions_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE TABLE [RegisteredFeatures] (
        [Id] int NOT NULL IDENTITY,
        [FormVersionId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Title] nvarchar(300) NOT NULL,
        [ActorName] nvarchar(100) NOT NULL,
        [Priority] nvarchar(30) NOT NULL,
        [IsOutOfScope] bit NOT NULL DEFAULT CAST(0 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_RegisteredFeatures] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RegisteredFeatures_Priority] CHECK ([Priority] IN ('Must', 'Should', 'Nice')),
        CONSTRAINT [FK_RegisteredFeatures_RegistrationFormVersions_FormVersionId] FOREIGN KEY ([FormVersionId]) REFERENCES [RegistrationFormVersions] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE TABLE [RegistrationFormChanges] (
        [Id] int NOT NULL IDENTITY,
        [FormVersionId] int NOT NULL,
        [Sequence] int NOT NULL,
        [ChangeType] nvarchar(30) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [ReasonActionItemId] int NULL,
        [Reference] nvarchar(200) NULL,
        CONSTRAINT [PK_RegistrationFormChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_RegistrationFormChanges_ChangeType] CHECK ([ChangeType] IN ('Added', 'Modified', 'Deleted')),
        CONSTRAINT [CK_RegistrationFormChanges_HasReason] CHECK ([ReasonActionItemId] IS NOT NULL OR [Reference] IS NOT NULL),
        CONSTRAINT [CK_RegistrationFormChanges_Sequence] CHECK ([Sequence] >= 1),
        CONSTRAINT [FK_RegistrationFormChanges_RegistrationFormVersions_FormVersionId] FOREIGN KEY ([FormVersionId]) REFERENCES [RegistrationFormVersions] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE TABLE [UseCases] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(300) NOT NULL,
        [FeatureId] int NULL,
        [RegisteredInReport3] bit NOT NULL DEFAULT CAST(1 AS bit),
        [TransactionCount] int NOT NULL DEFAULT 1,
        [TeamStatus] nvarchar(30) NOT NULL,
        [ChangeNote] nvarchar(1000) NULL,
        [SupervisorConfirmedAt] datetime2 NULL,
        [DemoResult] nvarchar(30) NOT NULL DEFAULT N'NotDemoed',
        [DemoTransactionsVerified] bit NULL,
        [AiCodeEvidence] nvarchar(30) NOT NULL DEFAULT N'Unknown',
        [AiRunId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_UseCases] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_UseCases_AiCodeEvidence] CHECK ([AiCodeEvidence] IN ('Unknown', 'Found', 'NotFound')),
        CONSTRAINT [CK_UseCases_DemoResult] CHECK ([DemoResult] IN ('NotDemoed', 'Passed', 'Failed')),
        CONSTRAINT [CK_UseCases_DroppedHasChangeNote] CHECK ([TeamStatus] <> 'Dropped' OR [ChangeNote] IS NOT NULL),
        CONSTRAINT [CK_UseCases_TeamStatus] CHECK ([TeamStatus] IN ('NotStarted', 'InProgress', 'Completed', 'Dropped')),
        CONSTRAINT [CK_UseCases_TransactionCount] CHECK ([TransactionCount] >= 1),
        CONSTRAINT [FK_UseCases_RegisteredFeatures_FeatureId] FOREIGN KEY ([FeatureId]) REFERENCES [RegisteredFeatures] ([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_UseCases_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE TABLE [DemoWorkflowUseCases] (
        [WorkflowId] int NOT NULL,
        [UseCaseId] int NOT NULL,
        CONSTRAINT [PK_DemoWorkflowUseCases] PRIMARY KEY ([WorkflowId], [UseCaseId]),
        CONSTRAINT [FK_DemoWorkflowUseCases_DemoWorkflows_WorkflowId] FOREIGN KEY ([WorkflowId]) REFERENCES [DemoWorkflows] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_DemoWorkflowUseCases_UseCases_UseCaseId] FOREIGN KEY ([UseCaseId]) REFERENCES [UseCases] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE INDEX [IX_DemoWorkflows_PresenterStudentId] ON [DemoWorkflows] ([PresenterStudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [UX_DemoWorkflows_TeamId_Code] ON [DemoWorkflows] ([TeamId], [Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE INDEX [IX_DemoWorkflowUseCases_UseCaseId] ON [DemoWorkflowUseCases] ([UseCaseId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [UX_RegisteredFeatures_FormVersionId_Code] ON [RegisteredFeatures] ([FormVersionId], [Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [UX_RegistrationFormChanges_FormVersionId_Sequence] ON [RegistrationFormChanges] ([FormVersionId], [Sequence]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE INDEX [IX_RegistrationFormVersions_ApprovedByLecturerId] ON [RegistrationFormVersions] ([ApprovedByLecturerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_RegistrationFormVersions_TeamId_Baseline] ON [RegistrationFormVersions] ([TeamId]) WHERE [Status] = ''Baseline''');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [UX_RegistrationFormVersions_TeamId_Sequence] ON [RegistrationFormVersions] ([TeamId], [Sequence]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [UX_RegistrationFormVersions_TeamId_VersionLabel] ON [RegistrationFormVersions] ([TeamId], [VersionLabel]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE INDEX [IX_UseCases_FeatureId] ON [UseCases] ([FeatureId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [UX_UseCases_TeamId_Code] ON [UseCases] ([TeamId], [Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261024153539_RegScopeAndTraceability'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261024153539_RegScopeAndTraceability', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    CREATE TABLE [ClaimDefinitions] (
        [Id] int NOT NULL IDENTITY,
        [FrameworkId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Category] nvarchar(30) NOT NULL,
        [Title] nvarchar(300) NOT NULL,
        [Description] nvarchar(max) NULL,
        [GuidanceForTeams] nvarchar(max) NULL,
        [ValueType] nvarchar(30) NOT NULL,
        [Scope] nvarchar(30) NOT NULL,
        [Comparator] nvarchar(30) NULL,
        [Threshold] decimal(18,4) NULL,
        [Tolerance] decimal(18,4) NOT NULL,
        [IsCritical] bit NOT NULL,
        [ConsequenceScope] nvarchar(30) NOT NULL,
        [CeilingOnNotMet] nvarchar(30) NULL,
        [CeilingOnNeedsRevision] nvarchar(30) NULL,
        [CeilingOnFail] nvarchar(30) NULL,
        [SortOrder] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClaimDefinitions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClaimDefinitions_Category] CHECK ([Category] IN ('Condition', 'Criterion')),
        CONSTRAINT [CK_ClaimDefinitions_CeilingOnFail] CHECK ([CeilingOnFail] IS NULL OR [CeilingOnFail] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')),
        CONSTRAINT [CK_ClaimDefinitions_CeilingOnNeedsRevision] CHECK ([CeilingOnNeedsRevision] IS NULL OR [CeilingOnNeedsRevision] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')),
        CONSTRAINT [CK_ClaimDefinitions_CeilingOnNotMet] CHECK ([CeilingOnNotMet] IS NULL OR [CeilingOnNotMet] IN ('Pass', 'PassWithRevisions', 'RetakeDefense2', 'Redo')),
        CONSTRAINT [CK_ClaimDefinitions_Comparator] CHECK ([Comparator] IS NULL OR [Comparator] IN ('Gte', 'Lte')),
        CONSTRAINT [CK_ClaimDefinitions_ConsequenceScope] CHECK ([ConsequenceScope] IN ('Team', 'Student')),
        CONSTRAINT [CK_ClaimDefinitions_Scope] CHECK ([Scope] IN ('Team', 'Individual')),
        CONSTRAINT [CK_ClaimDefinitions_Tolerance] CHECK (CAST([Tolerance] AS REAL) >= 0),
        CONSTRAINT [CK_ClaimDefinitions_ValueType] CHECK ([ValueType] IN ('Level', 'YesNo', 'Number')),
        CONSTRAINT [FK_ClaimDefinitions_AssessmentFrameworks_FrameworkId] FOREIGN KEY ([FrameworkId]) REFERENCES [AssessmentFrameworks] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    CREATE TABLE [ScoreComponents] (
        [Id] int NOT NULL IDENTITY,
        [FrameworkId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [MaxScore] decimal(5,2) NOT NULL,
        [WeightPercent] decimal(5,2) NOT NULL,
        [ScoreScope] nvarchar(30) NOT NULL,
        [PassFloor] decimal(5,2) NULL,
        [DisplayOrder] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ScoreComponents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ScoreComponents_MaxScore] CHECK (CAST([MaxScore] AS REAL) > 0),
        CONSTRAINT [CK_ScoreComponents_PassFloor] CHECK ([PassFloor] IS NULL OR CAST([PassFloor] AS REAL) <= CAST([MaxScore] AS REAL)),
        CONSTRAINT [CK_ScoreComponents_ScoreScope] CHECK ([ScoreScope] IN ('Team', 'Individual')),
        CONSTRAINT [CK_ScoreComponents_WeightPercent] CHECK (CAST([WeightPercent] AS REAL) > 0 AND CAST([WeightPercent] AS REAL) <= 100),
        CONSTRAINT [FK_ScoreComponents_AssessmentFrameworks_FrameworkId] FOREIGN KEY ([FrameworkId]) REFERENCES [AssessmentFrameworks] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    CREATE TABLE [ClaimSources] (
        [ClaimDefinitionId] int NOT NULL,
        [Source] nvarchar(30) NOT NULL,
        [IsRequired] bit NOT NULL,
        [Origin] nvarchar(30) NOT NULL,
        [CheckKey] nvarchar(50) NULL,
        [PassThreshold] decimal(18,4) NULL,
        [FailThreshold] decimal(18,4) NULL,
        [InputHint] nvarchar(300) NULL,
        CONSTRAINT [PK_ClaimSources] PRIMARY KEY ([ClaimDefinitionId], [Source]),
        CONSTRAINT [CK_ClaimSources_DerivedHasCheckKey] CHECK ([Origin] <> 'Derived' OR [CheckKey] IS NOT NULL),
        CONSTRAINT [CK_ClaimSources_Origin] CHECK ([Origin] IN ('Manual', 'Derived')),
        CONSTRAINT [CK_ClaimSources_Source] CHECK ([Source] IN ('Internal', 'External', 'Industry')),
        CONSTRAINT [FK_ClaimSources_ClaimDefinitions_ClaimDefinitionId] FOREIGN KEY ([ClaimDefinitionId]) REFERENCES [ClaimDefinitions] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    CREATE TABLE [ClaimStandardRefs] (
        [Id] int NOT NULL IDENTITY,
        [ClaimDefinitionId] int NOT NULL,
        [Standard] nvarchar(50) NOT NULL,
        [Reference] nvarchar(100) NOT NULL,
        [Note] nvarchar(500) NULL,
        CONSTRAINT [PK_ClaimStandardRefs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ClaimStandardRefs_ClaimDefinitions_ClaimDefinitionId] FOREIGN KEY ([ClaimDefinitionId]) REFERENCES [ClaimDefinitions] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ClaimDefinitions_FrameworkId_Code] ON [ClaimDefinitions] ([FrameworkId], [Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ClaimStandardRefs_ClaimDefinitionId_Standard_Reference] ON [ClaimStandardRefs] ([ClaimDefinitionId], [Standard], [Reference]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ScoreComponents_FrameworkId_Code] ON [ScoreComponents] ([FrameworkId], [Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261026084824_FwkClaimCatalog'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261026084824_FwkClaimCatalog', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [DailySlotTemplates] (
        [SlotNumber] tinyint NOT NULL,
        [StartTime] time(0) NOT NULL,
        [EndTime] time(0) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_DailySlotTemplates] PRIMARY KEY ([SlotNumber]),
        CONSTRAINT [CK_DailySlotTemplates_EndAfterStart] CHECK ([EndTime] > [StartTime])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [Rooms] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(20) NOT NULL,
        [Building] nvarchar(50) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Rooms] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [ScheduleRuns] (
        [Id] int NOT NULL IDENTITY,
        [RoundId] int NOT NULL,
        [RunType] nvarchar(30) NOT NULL,
        [Algorithm] nvarchar(30) NOT NULL,
        [Parameters] nvarchar(max) NOT NULL,
        [ProposedPlan] nvarchar(max) NULL,
        [Status] nvarchar(30) NOT NULL,
        [ObjectiveValue] decimal(18,4) NULL,
        [UnscheduledTeams] int NULL,
        [RoomChanges] int NULL,
        [Log] nvarchar(max) NULL,
        [IsApplied] bit NOT NULL DEFAULT CAST(0 AS bit),
        [AppliedAt] datetime2 NULL,
        [TriggeredByUserId] int NOT NULL,
        [StartedAt] datetime2 NOT NULL,
        [FinishedAt] datetime2 NULL,
        CONSTRAINT [PK_ScheduleRuns] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ScheduleRuns_Algorithm] CHECK ([Algorithm] IN ('ILP', 'GA', 'Hybrid', 'Greedy')),
        CONSTRAINT [CK_ScheduleRuns_AppliedAt] CHECK (([IsApplied] = 0 AND [AppliedAt] IS NULL) OR ([IsApplied] = 1 AND [AppliedAt] IS NOT NULL)),
        CONSTRAINT [CK_ScheduleRuns_RunType] CHECK ([RunType] IN ('TeamScheduling', 'RoomAssignment')),
        CONSTRAINT [CK_ScheduleRuns_Status] CHECK ([Status] IN ('Running', 'Succeeded', 'Infeasible', 'Failed')),
        CONSTRAINT [FK_ScheduleRuns_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ScheduleRuns_Users_TriggeredByUserId] FOREIGN KEY ([TriggeredByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [Submissions] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [RoundId] int NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [IsAutoFinalized] bit NOT NULL DEFAULT CAST(0 AS bit),
        [IsIncomplete] bit NOT NULL DEFAULT CAST(0 AS bit),
        [LockAt] datetime2 NULL,
        [FinalizedAt] datetime2 NULL,
        [FinalizedByStudentId] int NULL,
        [SealedAt] datetime2 NULL,
        [CommitSha] nchar(40) NULL,
        [Note] nvarchar(1000) NULL,
        [RowVersion] int NOT NULL DEFAULT 1,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Submissions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Submissions_FinalizedAt] CHECK ([Status] <> 'Finalized' OR [FinalizedAt] IS NOT NULL),
        CONSTRAINT [CK_Submissions_IsIncomplete] CHECK ([IsIncomplete] = 0 OR [Status] = 'Sealed'),
        CONSTRAINT [CK_Submissions_SealedAt] CHECK ([Status] <> 'Sealed' OR [SealedAt] IS NOT NULL),
        CONSTRAINT [CK_Submissions_Status] CHECK ([Status] IN ('Draft', 'Finalized', 'Sealed')),
        CONSTRAINT [FK_Submissions_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Submissions_Students_FinalizedByStudentId] FOREIGN KEY ([FinalizedByStudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Submissions_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [TimeSlots] (
        [Id] int NOT NULL IDENTITY,
        [RoundId] int NOT NULL,
        [SlotNumber] tinyint NOT NULL,
        [StartAt] datetime2 NOT NULL,
        [EndAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TimeSlots] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TimeSlots_EndAfterStart] CHECK ([EndAt] > [StartAt]),
        CONSTRAINT [CK_TimeSlots_SlotNumber] CHECK ([SlotNumber] BETWEEN 1 AND 5),
        CONSTRAINT [FK_TimeSlots_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [Councils] (
        [Id] int NOT NULL IDENTITY,
        [RoundId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [ScheduleRunId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Councils] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Councils_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Councils_ScheduleRuns_ScheduleRunId] FOREIGN KEY ([ScheduleRunId]) REFERENCES [ScheduleRuns] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [LecturerAvailabilities] (
        [LecturerId] int NOT NULL,
        [TimeSlotId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_LecturerAvailabilities] PRIMARY KEY ([LecturerId], [TimeSlotId]),
        CONSTRAINT [FK_LecturerAvailabilities_Lecturers_LecturerId] FOREIGN KEY ([LecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE CASCADE,
        CONSTRAINT [FK_LecturerAvailabilities_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [TeamAvailabilities] (
        [TeamId] int NOT NULL,
        [TimeSlotId] int NOT NULL,
        [RegisteredByStudentId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TeamAvailabilities] PRIMARY KEY ([TeamId], [TimeSlotId]),
        CONSTRAINT [FK_TeamAvailabilities_Students_RegisteredByStudentId] FOREIGN KEY ([RegisteredByStudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeamAvailabilities_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TeamAvailabilities_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [CouncilMembers] (
        [CouncilId] int NOT NULL,
        [LecturerId] int NOT NULL,
        [CouncilRole] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_CouncilMembers] PRIMARY KEY ([CouncilId], [LecturerId]),
        CONSTRAINT [CK_CouncilMembers_CouncilRole] CHECK ([CouncilRole] IN ('Chair', 'Reviewer', 'Secretary')),
        CONSTRAINT [FK_CouncilMembers_Councils_CouncilId] FOREIGN KEY ([CouncilId]) REFERENCES [Councils] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CouncilMembers_Lecturers_LecturerId] FOREIGN KEY ([LecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [CouncilSlots] (
        [Id] int NOT NULL IDENTITY,
        [CouncilId] int NOT NULL,
        [TimeSlotId] int NOT NULL,
        [RoomId] int NULL,
        [MeetingUrl] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CouncilSlots] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CouncilSlots_Councils_CouncilId] FOREIGN KEY ([CouncilId]) REFERENCES [Councils] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CouncilSlots_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CouncilSlots_TimeSlots_TimeSlotId] FOREIGN KEY ([TimeSlotId]) REFERENCES [TimeSlots] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE TABLE [ReviewSessions] (
        [Id] int NOT NULL IDENTITY,
        [RoundId] int NOT NULL,
        [CouncilSlotId] int NOT NULL,
        [TeamId] int NOT NULL,
        [Position] tinyint NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [JudgmentLockedAt] datetime2 NULL,
        [DemoBuildSha] nvarchar(40) NULL,
        [CancellationReason] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReviewSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ReviewSessions_CancellationReason] CHECK ([Status] <> 'Cancelled' OR [CancellationReason] IS NOT NULL),
        CONSTRAINT [CK_ReviewSessions_CompletedRequiresJudgmentLock] CHECK ([Status] <> 'Completed' OR [JudgmentLockedAt] IS NOT NULL),
        CONSTRAINT [CK_ReviewSessions_Position] CHECK ([Position] >= 1),
        CONSTRAINT [CK_ReviewSessions_Status] CHECK ([Status] IN ('Scheduled', 'InProgress', 'Completed', 'Cancelled')),
        CONSTRAINT [FK_ReviewSessions_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReviewSessions_CouncilSlots_CouncilSlotId] FOREIGN KEY ([CouncilSlotId]) REFERENCES [CouncilSlots] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ReviewSessions_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'SlotNumber', N'EndTime', N'IsActive', N'StartTime') AND [object_id] = OBJECT_ID(N'[DailySlotTemplates]'))
        SET IDENTITY_INSERT [DailySlotTemplates] ON;
    EXEC(N'INSERT INTO [DailySlotTemplates] ([SlotNumber], [EndTime], [IsActive], [StartTime])
    VALUES (CAST(1 AS tinyint), ''09:15:00'', CAST(1 AS bit), ''07:00:00''),
    (CAST(2 AS tinyint), ''11:45:00'', CAST(1 AS bit), ''09:30:00''),
    (CAST(3 AS tinyint), ''14:45:00'', CAST(1 AS bit), ''12:30:00''),
    (CAST(4 AS tinyint), ''17:15:00'', CAST(1 AS bit), ''15:00:00''),
    (CAST(5 AS tinyint), ''20:30:00'', CAST(1 AS bit), ''18:15:00'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'SlotNumber', N'EndTime', N'IsActive', N'StartTime') AND [object_id] = OBJECT_ID(N'[DailySlotTemplates]'))
        SET IDENTITY_INSERT [DailySlotTemplates] OFF;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_CouncilMembers_LecturerId] ON [CouncilMembers] ([LecturerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_Councils_ScheduleRunId] ON [Councils] ([ScheduleRunId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Councils_RoundId_Code] ON [Councils] ([RoundId], [Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_CouncilSlots_RoomId] ON [CouncilSlots] ([RoomId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_CouncilSlots_CouncilId_TimeSlotId] ON [CouncilSlots] ([CouncilId], [TimeSlotId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_CouncilSlots_TimeSlotId_RoomId] ON [CouncilSlots] ([TimeSlotId], [RoomId]) WHERE [RoomId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_LecturerAvailabilities_TimeSlotId] ON [LecturerAvailabilities] ([TimeSlotId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_ReviewSessions_TeamId] ON [ReviewSessions] ([TeamId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ReviewSessions_CouncilSlotId_Position] ON [ReviewSessions] ([CouncilSlotId], [Position]) WHERE [Status] <> ''Cancelled''');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ReviewSessions_RoundId_TeamId] ON [ReviewSessions] ([RoundId], [TeamId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Rooms_Code] ON [Rooms] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_ScheduleRuns_TriggeredByUserId] ON [ScheduleRuns] ([TriggeredByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ScheduleRuns_RoundId_RunType_Applied] ON [ScheduleRuns] ([RoundId], [RunType]) WHERE [IsApplied] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_Submissions_FinalizedByStudentId] ON [Submissions] ([FinalizedByStudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_Submissions_RoundId] ON [Submissions] ([RoundId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_Submissions_Status_LockAt] ON [Submissions] ([Status], [LockAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_Submissions_TeamId_RoundId] ON [Submissions] ([TeamId], [RoundId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_TeamAvailabilities_RegisteredByStudentId] ON [TeamAvailabilities] ([RegisteredByStudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE INDEX [IX_TeamAvailabilities_TimeSlotId] ON [TeamAvailabilities] ([TimeSlotId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_TimeSlots_RoundId_StartAt] ON [TimeSlots] ([RoundId], [StartAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261101180859_SchSchedulingSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261101180859_SchSchedulingSchema', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE TABLE [SubmissionArtifacts] (
        [Id] int NOT NULL IDENTITY,
        [SubmissionId] int NOT NULL,
        [ArtifactTypeCode] nvarchar(20) NOT NULL,
        [Version] int NOT NULL,
        [FileName] nvarchar(255) NULL,
        [StorageKey] nvarchar(500) NULL,
        [ExternalUrl] nvarchar(500) NULL,
        [ContentType] nvarchar(100) NULL,
        [SizeBytes] bigint NULL,
        [Sha256] nchar(64) NULL,
        [ChangeNote] nvarchar(500) NULL,
        [UploadedByStudentId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SubmissionArtifacts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SubmissionArtifacts_HasContent] CHECK ([StorageKey] IS NOT NULL OR [ExternalUrl] IS NOT NULL),
        CONSTRAINT [CK_SubmissionArtifacts_SizeBytes] CHECK ([SizeBytes] IS NULL OR [SizeBytes] BETWEEN 0 AND 52428800),
        CONSTRAINT [CK_SubmissionArtifacts_Version] CHECK ([Version] >= 1),
        CONSTRAINT [FK_SubmissionArtifacts_ArtifactTypes_ArtifactTypeCode] FOREIGN KEY ([ArtifactTypeCode]) REFERENCES [ArtifactTypes] ([Code]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SubmissionArtifacts_Students_UploadedByStudentId] FOREIGN KEY ([UploadedByStudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SubmissionArtifacts_Submissions_SubmissionId] FOREIGN KEY ([SubmissionId]) REFERENCES [Submissions] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE TABLE [TeamRepositories] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [Provider] nvarchar(30) NOT NULL,
        [Owner] nvarchar(100) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [DefaultBranch] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL,
        [LastSyncedAt] datetime2 NULL,
        [RegisteredByStudentId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_TeamRepositories] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TeamRepositories_Provider] CHECK ([Provider] IN ('GitHub')),
        CONSTRAINT [FK_TeamRepositories_Students_RegisteredByStudentId] FOREIGN KEY ([RegisteredByStudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeamRepositories_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE INDEX [IX_SubmissionArtifacts_ArtifactTypeCode] ON [SubmissionArtifacts] ([ArtifactTypeCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE INDEX [IX_SubmissionArtifacts_SubmissionId_CreatedAt] ON [SubmissionArtifacts] ([SubmissionId], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE INDEX [IX_SubmissionArtifacts_UploadedByStudentId] ON [SubmissionArtifacts] ([UploadedByStudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_SubmissionArtifacts_SubmissionId_ArtifactTypeCode_Version] ON [SubmissionArtifacts] ([SubmissionId], [ArtifactTypeCode], [Version]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE INDEX [IX_TeamRepositories_RegisteredByStudentId] ON [TeamRepositories] ([RegisteredByStudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_TeamRepositories_Provider_Owner_Name] ON [TeamRepositories] ([Provider], [Owner], [Name]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_TeamRepositories_TeamId_Active] ON [TeamRepositories] ([TeamId]) WHERE [IsActive] = 1');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102024132_EvdEvidenceSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261102024132_EvdEvidenceSchema', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE TABLE [AttendanceRecords] (
        [ReviewSessionId] int NOT NULL,
        [StudentId] int NOT NULL,
        [IsPresent] bit NOT NULL,
        [AbsenceReason] nvarchar(500) NULL,
        [RecordedByLecturerId] int NOT NULL,
        [RecordedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AttendanceRecords] PRIMARY KEY ([ReviewSessionId], [StudentId]),
        CONSTRAINT [CK_AttendanceRecords_AbsenceReason] CHECK ([IsPresent] = 0 OR [AbsenceReason] IS NULL),
        CONSTRAINT [FK_AttendanceRecords_Lecturers_RecordedByLecturerId] FOREIGN KEY ([RecordedByLecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AttendanceRecords_ReviewSessions_ReviewSessionId] FOREIGN KEY ([ReviewSessionId]) REFERENCES [ReviewSessions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AttendanceRecords_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE TABLE [ClaimObservations] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [RoundId] int NOT NULL,
        [ClaimDefinitionId] int NOT NULL,
        [StudentId] int NULL,
        [Source] nvarchar(30) NOT NULL,
        [Origin] nvarchar(30) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Value] decimal(18,4) NULL,
        [InitialValue] decimal(18,4) NULL,
        [Note] nvarchar(2000) NULL,
        [EvidenceRefs] nvarchar(max) NULL,
        [RecordedByUserId] int NULL,
        [RecordedAt] datetime2 NOT NULL,
        [ConfirmedByLecturerId] int NULL,
        [ConfirmedAt] datetime2 NULL,
        [AiRunId] int NULL,
        [SnapshotId] int NULL,
        [RowVersion] int NOT NULL DEFAULT 1,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ClaimObservations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ClaimObservations_InitialValue] CHECK ([Source] = 'External' OR [InitialValue] IS NULL),
        CONSTRAINT [CK_ClaimObservations_Origin] CHECK ([Origin] IN ('Manual', 'Derived')),
        CONSTRAINT [CK_ClaimObservations_Source] CHECK ([Source] IN ('Internal', 'External', 'Industry')),
        CONSTRAINT [CK_ClaimObservations_Status] CHECK ([Status] IN ('Declared', 'Confirmed', 'Recorded', 'Unavailable')),
        CONSTRAINT [CK_ClaimObservations_Value] CHECK ([Status] = 'Unavailable' OR [Value] IS NOT NULL),
        CONSTRAINT [FK_ClaimObservations_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimObservations_ClaimDefinitions_ClaimDefinitionId] FOREIGN KEY ([ClaimDefinitionId]) REFERENCES [ClaimDefinitions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimObservations_Lecturers_ConfirmedByLecturerId] FOREIGN KEY ([ConfirmedByLecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimObservations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimObservations_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ClaimObservations_Users_RecordedByUserId] FOREIGN KEY ([RecordedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE TABLE [ContributionDeclarations] (
        [Id] int NOT NULL IDENTITY,
        [TeamId] int NOT NULL,
        [RoundId] int NOT NULL,
        [StudentId] int NOT NULL,
        [RoleTitle] nvarchar(100) NOT NULL,
        [DevelopmentWork] nvarchar(1000) NULL,
        [DocumentationWork] nvarchar(1000) NULL,
        [OwnedPaths] nvarchar(1000) NULL,
        [ManHours] decimal(7,1) NOT NULL,
        [SharePercent] decimal(5,2) NOT NULL,
        [Note] nvarchar(1000) NULL,
        [SupervisorConfirmedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ContributionDeclarations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ContributionDeclarations_ManHours] CHECK (CAST([ManHours] AS REAL) >= 0),
        CONSTRAINT [CK_ContributionDeclarations_SharePercent] CHECK (CAST([SharePercent] AS REAL) BETWEEN 0 AND 100),
        CONSTRAINT [FK_ContributionDeclarations_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ContributionDeclarations_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ContributionDeclarations_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE TABLE [DemoIssues] (
        [Id] int NOT NULL IDENTITY,
        [ReviewSessionId] int NOT NULL,
        [Sequence] int NOT NULL,
        [Severity] nvarchar(30) NOT NULL,
        [Title] nvarchar(300) NOT NULL,
        [StepsToReproduce] nvarchar(2000) NULL,
        [ScreenshotStorageKey] nvarchar(500) NULL,
        [WorkflowId] int NULL,
        [RecordedByLecturerId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_DemoIssues] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DemoIssues_Sequence] CHECK ([Sequence] >= 1),
        CONSTRAINT [CK_DemoIssues_Severity] CHECK ([Severity] IN ('Minor', 'LogicError', 'ShowStopper')),
        CONSTRAINT [FK_DemoIssues_DemoWorkflows_WorkflowId] FOREIGN KEY ([WorkflowId]) REFERENCES [DemoWorkflows] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DemoIssues_Lecturers_RecordedByLecturerId] FOREIGN KEY ([RecordedByLecturerId]) REFERENCES [Lecturers] ([UserId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_DemoIssues_ReviewSessions_ReviewSessionId] FOREIGN KEY ([ReviewSessionId]) REFERENCES [ReviewSessions] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE TABLE [SessionMinuteEntries] (
        [Id] int NOT NULL IDENTITY,
        [ReviewSessionId] int NOT NULL,
        [Sequence] int NOT NULL,
        [AuthorUserId] int NOT NULL,
        [Content] nvarchar(4000) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [LastEditedByUserId] int NULL,
        [DeletedAt] datetime2 NULL,
        [DeletedByUserId] int NULL,
        [RowVersion] int NOT NULL DEFAULT 1,
        CONSTRAINT [PK_SessionMinuteEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SessionMinuteEntries_Deleted] CHECK (([DeletedAt] IS NULL AND [DeletedByUserId] IS NULL) OR ([DeletedAt] IS NOT NULL AND [DeletedByUserId] IS NOT NULL)),
        CONSTRAINT [CK_SessionMinuteEntries_Sequence] CHECK ([Sequence] >= 1),
        CONSTRAINT [FK_SessionMinuteEntries_ReviewSessions_ReviewSessionId] FOREIGN KEY ([ReviewSessionId]) REFERENCES [ReviewSessions] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SessionMinuteEntries_Users_AuthorUserId] FOREIGN KEY ([AuthorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SessionMinuteEntries_Users_DeletedByUserId] FOREIGN KEY ([DeletedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SessionMinuteEntries_Users_LastEditedByUserId] FOREIGN KEY ([LastEditedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_RecordedByLecturerId] ON [AttendanceRecords] ([RecordedByLecturerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_StudentId] ON [AttendanceRecords] ([StudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ClaimObservations_ClaimDefinitionId] ON [ClaimObservations] ([ClaimDefinitionId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ClaimObservations_ConfirmedByLecturerId] ON [ClaimObservations] ([ConfirmedByLecturerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ClaimObservations_RecordedByUserId] ON [ClaimObservations] ([RecordedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ClaimObservations_RoundId] ON [ClaimObservations] ([RoundId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ClaimObservations_StudentId] ON [ClaimObservations] ([StudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ClaimObservations_TeamId_RoundId] ON [ClaimObservations] ([TeamId], [RoundId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_ClaimObservations_BusinessKey] ON [ClaimObservations] ([TeamId], [RoundId], [ClaimDefinitionId], [StudentId], [Source]) WHERE [StudentId] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ContributionDeclarations_RoundId] ON [ContributionDeclarations] ([RoundId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_ContributionDeclarations_StudentId] ON [ContributionDeclarations] ([StudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_ContributionDeclarations_TeamId_RoundId_StudentId] ON [ContributionDeclarations] ([TeamId], [RoundId], [StudentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_DemoIssues_RecordedByLecturerId] ON [DemoIssues] ([RecordedByLecturerId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_DemoIssues_WorkflowId] ON [DemoIssues] ([WorkflowId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_DemoIssues_ReviewSessionId_Sequence] ON [DemoIssues] ([ReviewSessionId], [Sequence]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_SessionMinuteEntries_AuthorUserId] ON [SessionMinuteEntries] ([AuthorUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_SessionMinuteEntries_DeletedByUserId] ON [SessionMinuteEntries] ([DeletedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE INDEX [IX_SessionMinuteEntries_LastEditedByUserId] ON [SessionMinuteEntries] ([LastEditedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    EXEC(N'CREATE INDEX [IX_SessionMinuteEntries_ReviewSessionId_Active] ON [SessionMinuteEntries] ([ReviewSessionId]) WHERE [DeletedAt] IS NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UX_SessionMinuteEntries_ReviewSessionId_Sequence] ON [SessionMinuteEntries] ([ReviewSessionId], [Sequence]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261102032847_ObsObservationSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261102032847_ObsObservationSchema', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103074356_UsrPermissionReport'
)
BEGIN
    CREATE TABLE [GeneratedReports] (
        [Id] int NOT NULL IDENTITY,
        [ReportType] nvarchar(30) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Parameters] nvarchar(max) NULL,
        [TeamId] int NULL,
        [RoundId] int NULL,
        [FileName] nvarchar(255) NULL,
        [StorageKey] nvarchar(500) NULL,
        [ErrorMessage] nvarchar(max) NULL,
        [GeneratedByUserId] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        CONSTRAINT [PK_GeneratedReports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_GeneratedReports_ReportType] CHECK ([ReportType] IN ('EvidenceDossier', 'Minutes', 'RevisionRequests', 'RoundSummary', 'ResearchDataset', 'PermissionReport', 'ScoreSheet')),
        CONSTRAINT [CK_GeneratedReports_Status] CHECK ([Status] IN ('Queued', 'Running', 'Succeeded', 'Failed')),
        CONSTRAINT [CK_GeneratedReports_SucceededHasFile] CHECK ([Status] <> 'Succeeded' OR ([StorageKey] IS NOT NULL AND [FileName] IS NOT NULL)),
        CONSTRAINT [FK_GeneratedReports_AssessmentRounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [AssessmentRounds] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GeneratedReports_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GeneratedReports_Users_GeneratedByUserId] FOREIGN KEY ([GeneratedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103074356_UsrPermissionReport'
)
BEGIN
    CREATE INDEX [IX_GeneratedReports_GeneratedByUserId] ON [GeneratedReports] ([GeneratedByUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103074356_UsrPermissionReport'
)
BEGIN
    CREATE INDEX [IX_GeneratedReports_ReportType_CreatedAt] ON [GeneratedReports] ([ReportType], [CreatedAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103074356_UsrPermissionReport'
)
BEGIN
    CREATE INDEX [IX_GeneratedReports_RoundId] ON [GeneratedReports] ([RoundId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103074356_UsrPermissionReport'
)
BEGIN
    CREATE INDEX [IX_GeneratedReports_TeamId] ON [GeneratedReports] ([TeamId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103074356_UsrPermissionReport'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103074356_UsrPermissionReport', N'8.0.11');
END;
GO

COMMIT;
GO

