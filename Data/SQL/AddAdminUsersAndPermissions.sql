/*
    Equivalent of the EF Core migration 20261223120000_AddAdminUsersAndPermissions.
    Safe to run more than once (it checks what already exists).
    Run in SSMS against the SRVIndia database.
*/
USE [SRVIndia];
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

-- The restored database already has these tables; record the initial migration so EF does not try to recreate them.
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20260403210756_InitialCreate')
   AND OBJECT_ID(N'[Enquiries]') IS NOT NULL
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260403210756_InitialCreate', N'10.0.5');
END;
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223120000_AddAdminUsersAndPermissions')
BEGIN
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'[AdminUsers]') IS NULL
    BEGIN
        CREATE TABLE [AdminUsers] (
            [Id] int NOT NULL IDENTITY(1, 1),
            [FullName] nvarchar(100) NOT NULL,
            [Username] nvarchar(50) NOT NULL,
            [Email] nvarchar(150) NULL,
            [PasswordHash] nvarchar(max) NOT NULL,
            [Role] nvarchar(20) NOT NULL,
            [IsActive] bit NOT NULL,
            [FailedLoginCount] int NOT NULL,
            [LockoutEndUtc] datetime2 NULL,
            [CreatedAt] datetime2 NOT NULL,
            [LastLoginAt] datetime2 NULL,
            CONSTRAINT [PK_AdminUsers] PRIMARY KEY ([Id])
        );
        CREATE UNIQUE INDEX [IX_AdminUsers_Username] ON [AdminUsers] ([Username]);
    END;

    IF OBJECT_ID(N'[UserPermissions]') IS NULL
    BEGIN
        CREATE TABLE [UserPermissions] (
            [Id] int NOT NULL IDENTITY(1, 1),
            [AdminUserId] int NOT NULL,
            [PageKey] nvarchar(50) NOT NULL,
            CONSTRAINT [PK_UserPermissions] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_UserPermissions_AdminUsers_AdminUserId] FOREIGN KEY ([AdminUserId])
                REFERENCES [AdminUsers] ([Id]) ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX [IX_UserPermissions_AdminUserId_PageKey] ON [UserPermissions] ([AdminUserId], [PageKey]);
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223120000_AddAdminUsersAndPermissions', N'10.0.5');

    COMMIT;
END;
GO

SELECT * FROM [__EFMigrationsHistory];
