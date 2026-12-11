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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE SEQUENCE [MemberSequence] START WITH 1 INCREMENT BY 1 NO CYCLE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [Books] (
        [Id] int NOT NULL IDENTITY,
        [Isbn] nvarchar(30) NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Author] nvarchar(max) NOT NULL,
        [Category] nvarchar(max) NOT NULL,
        [Department] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Price] decimal(18,2) NOT NULL,
        [TotalCopies] int NOT NULL,
        [AvailableCopies] int NOT NULL,
        [AddedAt] datetimeoffset NOT NULL,
        [IsActive] bit NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Books] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Books_Inventory] CHECK (Price > 0 AND AvailableCopies >= 0 AND AvailableCopies <= TotalCopies)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [Admins] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Designation] nvarchar(max) NOT NULL,
        [Email] nvarchar(max) NULL,
        [Phone] nvarchar(max) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Admins] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Admins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [Students] (
        [Id] int NOT NULL DEFAULT (NEXT VALUE FOR [MemberSequence]),
        [UserId] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Department] nvarchar(max) NOT NULL,
        [AcademicYearOrDesignation] nvarchar(max) NOT NULL,
        [Section] nvarchar(max) NULL,
        [Email] nvarchar(max) NULL,
        [Phone] nvarchar(max) NULL,
        [ActiveBorrowings] int NOT NULL,
        [TotalBorrowed] int NOT NULL,
        [TotalReturned] int NOT NULL,
        [OnTimeReturns] int NOT NULL,
        [TotalFine] decimal(18,2) NOT NULL,
        [WalletBalance] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Students] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Students_Counters] CHECK (ActiveBorrowings >= 0 AND TotalReturned >= 0 AND TotalBorrowed = ActiveBorrowings + TotalReturned AND OnTimeReturns BETWEEN 0 AND TotalReturned AND TotalFine >= 0 AND WalletBalance >= 0),
        CONSTRAINT [FK_Students_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [Teachers] (
        [Id] int NOT NULL DEFAULT (NEXT VALUE FOR [MemberSequence]),
        [UserId] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Code] nvarchar(50) NOT NULL,
        [Department] nvarchar(max) NOT NULL,
        [AcademicYearOrDesignation] nvarchar(max) NOT NULL,
        [Section] nvarchar(max) NULL,
        [Email] nvarchar(max) NULL,
        [Phone] nvarchar(max) NULL,
        [ActiveBorrowings] int NOT NULL,
        [TotalBorrowed] int NOT NULL,
        [TotalReturned] int NOT NULL,
        [OnTimeReturns] int NOT NULL,
        [TotalFine] decimal(18,2) NOT NULL,
        [WalletBalance] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Teachers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Teachers_Counters] CHECK (ActiveBorrowings >= 0 AND TotalReturned >= 0 AND TotalBorrowed = ActiveBorrowings + TotalReturned AND OnTimeReturns BETWEEN 0 AND TotalReturned AND TotalFine >= 0 AND WalletBalance >= 0),
        CONSTRAINT [FK_Teachers_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [Transactions] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [BookId] int NOT NULL,
        [BorrowDate] date NOT NULL,
        [DueDate] date NOT NULL,
        [ReturnDate] date NULL,
        [OverdueDays] int NOT NULL,
        [Fine] decimal(18,2) NOT NULL,
        [Credit] decimal(18,2) NOT NULL,
        [Classification] nvarchar(max) NULL,
        [IssuedByAdminId] int NOT NULL,
        [ReceivedByAdminId] int NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Transactions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Loan_Return] CHECK (OverdueDays >= 0 AND Fine >= 0 AND Credit >= 0 AND DueDate >= BorrowDate AND (ReturnDate IS NULL OR ReturnDate >= BorrowDate)),
        CONSTRAINT [FK_Transactions_Admins_IssuedByAdminId] FOREIGN KEY ([IssuedByAdminId]) REFERENCES [Admins] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Transactions_Admins_ReceivedByAdminId] FOREIGN KEY ([ReceivedByAdminId]) REFERENCES [Admins] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Transactions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Transactions_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [BorrowRequests] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [RejectionReason] nvarchar(max) NULL,
        [TransactionId] int NULL,
        [ReviewedByAdminId] int NULL,
        [ReviewedAt] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BorrowRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BorrowRequests_Admins_ReviewedByAdminId] FOREIGN KEY ([ReviewedByAdminId]) REFERENCES [Admins] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BorrowRequests_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BorrowRequests_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BorrowRequests_Transactions_TransactionId] FOREIGN KEY ([TransactionId]) REFERENCES [Transactions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [OutboxEvents] (
        [Id] uniqueidentifier NOT NULL,
        [TransactionId] int NOT NULL,
        [Type] nvarchar(30) NOT NULL,
        [Payload] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [PublishedAt] datetimeoffset NULL,
        [NextAttempt] datetimeoffset NOT NULL,
        [RetryCount] int NOT NULL,
        [LastError] nvarchar(max) NULL,
        CONSTRAINT [PK_OutboxEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OutboxEvents_Transactions_TransactionId] FOREIGN KEY ([TransactionId]) REFERENCES [Transactions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [ReturnRequests] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [TransactionId] int NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [ReviewedByAdminId] int NULL,
        [ReviewedAt] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ReturnRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReturnRequests_Admins_ReviewedByAdminId] FOREIGN KEY ([ReviewedByAdminId]) REFERENCES [Admins] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReturnRequests_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReturnRequests_Transactions_TransactionId] FOREIGN KEY ([TransactionId]) REFERENCES [Transactions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE TABLE [NotificationLogs] (
        [EventId] uniqueidentifier NOT NULL,
        [TransactionId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Type] nvarchar(max) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [Attempts] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [SentAt] datetimeoffset NULL,
        [ProviderId] nvarchar(max) NULL,
        [RecipientSuffix] nvarchar(max) NULL,
        [Error] nvarchar(max) NULL,
        CONSTRAINT [PK_NotificationLogs] PRIMARY KEY ([EventId]),
        CONSTRAINT [FK_NotificationLogs_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_NotificationLogs_OutboxEvents_EventId] FOREIGN KEY ([EventId]) REFERENCES [OutboxEvents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_NotificationLogs_Transactions_TransactionId] FOREIGN KEY ([TransactionId]) REFERENCES [Transactions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Admins_UserId] ON [Admins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Books_Isbn] ON [Books] ([Isbn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_BorrowRequests_BookId] ON [BorrowRequests] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_BorrowRequests_ReviewedByAdminId] ON [BorrowRequests] ([ReviewedByAdminId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BorrowRequests_TransactionId] ON [BorrowRequests] ([TransactionId]) WHERE [TransactionId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BorrowRequests_UserId_BookId] ON [BorrowRequests] ([UserId], [BookId]) WHERE [Status] = N''Pending''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_NotificationLogs_TransactionId] ON [NotificationLogs] ([TransactionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_NotificationLogs_UserId] ON [NotificationLogs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_OutboxEvents_PublishedAt_NextAttempt] ON [OutboxEvents] ([PublishedAt], [NextAttempt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OutboxEvents_TransactionId_Type] ON [OutboxEvents] ([TransactionId], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_ReturnRequests_ReviewedByAdminId] ON [ReturnRequests] ([ReviewedByAdminId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReturnRequests_TransactionId] ON [ReturnRequests] ([TransactionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_ReturnRequests_UserId] ON [ReturnRequests] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Students_Code] ON [Students] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Students_UserId] ON [Students] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Teachers_Code] ON [Teachers] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Teachers_UserId] ON [Teachers] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_Transactions_BookId] ON [Transactions] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_Transactions_IssuedByAdminId] ON [Transactions] ([IssuedByAdminId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    CREATE INDEX [IX_Transactions_ReceivedByAdminId] ON [Transactions] ([ReceivedByAdminId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Transactions_UserId_BookId] ON [Transactions] ([UserId], [BookId]) WHERE [ReturnDate] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    EXEC(N'CREATE OR ALTER FUNCTION dbo.fn_CalculateReturn(@OverdueDays int, @PriorOnTimeReturns int)
    RETURNS TABLE
    AS RETURN
    (
        SELECT CAST(CASE WHEN @OverdueDays > 0 THEN @OverdueDays * 15.00 ELSE 0 END AS decimal(18,2)) FineAmount,
               CAST(CASE WHEN @OverdueDays = 0 AND @PriorOnTimeReturns >= 5 THEN 100 ELSE 0 END AS decimal(18,2)) LoyaltyCredit
    );
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    EXEC(N'CREATE OR ALTER PROCEDURE dbo.usp_GetDefaulterReport
        @Today date, @Role nvarchar(20) = NULL, @Department nvarchar(100) = NULL,
        @UserId nvarchar(450) = NULL, @From date = NULL, @To date = NULL
    AS
    BEGIN
        SET NOCOUNT ON;
        SELECT t.Id, t.UserId, COALESCE(s.Name, f.Name, u.UserName),
               CASE WHEN s.Id IS NULL THEN N''Teacher'' ELSE N''Student'' END,
               COALESCE(s.Code, f.Code), COALESCE(s.Department, f.Department), b.Title,
               t.BorrowDate, t.DueDate, DATEDIFF(day, t.DueDate, @Today), amounts.FineAmount
        FROM dbo.Transactions AS t
        JOIN dbo.Books AS b ON b.Id = t.BookId
        JOIN dbo.AspNetUsers AS u ON u.Id = t.UserId
        LEFT JOIN dbo.Students AS s ON s.UserId = u.Id
        LEFT JOIN dbo.Teachers AS f ON f.UserId = u.Id
        CROSS APPLY dbo.fn_CalculateReturn(DATEDIFF(day,t.DueDate,@Today),0) AS amounts
        WHERE t.ReturnDate IS NULL AND t.DueDate < @Today AND (s.Id IS NOT NULL OR f.Id IS NOT NULL)
          AND (@Role IS NULL OR (@Role = N''Student'' AND s.Id IS NOT NULL) OR (@Role = N''Teacher'' AND f.Id IS NOT NULL))
          AND (@Department IS NULL OR COALESCE(s.Department,f.Department) = @Department)
          AND (@UserId IS NULL OR t.UserId = @UserId)
          AND (@From IS NULL OR t.DueDate >= @From) AND (@To IS NULL OR t.DueDate <= @To)
        ORDER BY t.DueDate, t.Id;
    END;
    ');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210062356_InitialBookNest'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210062356_InitialBookNest', N'10.0.0');
END;

COMMIT;
GO

