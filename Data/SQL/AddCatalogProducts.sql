/*
    Equivalent of the EF Core migration 20261223130000_AddCatalogProducts.
    Creates the tables used by Admin > Products (products shown on the website).
    Safe to run more than once (it checks what already exists).
    Run in SSMS against the SRVIndia database, AFTER AddAdminUsersAndPermissions.sql.

    Note: uses new table names (CatalogProducts...) so it does not clash with any older [Products] table.
*/
USE [SRVIndia];
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223130000_AddCatalogProducts')
BEGIN
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'[CatalogProducts]') IS NULL
    BEGIN
        CREATE TABLE [CatalogProducts] (
            [Id] int NOT NULL IDENTITY(1, 1),
            [Name] nvarchar(150) NOT NULL,
            [Subtitle] nvarchar(200) NULL,
            [Category] nvarchar(100) NOT NULL,
            [IsActive] bit NOT NULL,
            [ShortDescription] nvarchar(1000) NULL,
            [SectionTitle] nvarchar(200) NULL,
            [LongDescription] nvarchar(max) NULL,
            [MainImage] nvarchar(300) NOT NULL,
            [CreatedAt] datetime2 NOT NULL,
            [CreatedBy] nvarchar(100) NULL,
            CONSTRAINT [PK_CatalogProducts] PRIMARY KEY ([Id])
        );
        CREATE INDEX [IX_CatalogProducts_IsActive_Category] ON [CatalogProducts] ([IsActive], [Category]);
    END;

    IF OBJECT_ID(N'[CatalogProductFeatures]') IS NULL
    BEGIN
        CREATE TABLE [CatalogProductFeatures] (
            [Id] int NOT NULL IDENTITY(1, 1),
            [CatalogProductId] int NOT NULL,
            [Title] nvarchar(150) NOT NULL,
            [Description] nvarchar(500) NULL,
            [SortOrder] int NOT NULL,
            CONSTRAINT [PK_CatalogProductFeatures] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_CatalogProductFeatures_CatalogProducts_CatalogProductId] FOREIGN KEY ([CatalogProductId])
                REFERENCES [CatalogProducts] ([Id]) ON DELETE CASCADE
        );
        CREATE INDEX [IX_CatalogProductFeatures_CatalogProductId] ON [CatalogProductFeatures] ([CatalogProductId]);
    END;

    IF OBJECT_ID(N'[CatalogProductImages]') IS NULL
    BEGIN
        CREATE TABLE [CatalogProductImages] (
            [Id] int NOT NULL IDENTITY(1, 1),
            [CatalogProductId] int NOT NULL,
            [ImagePath] nvarchar(300) NOT NULL,
            [SortOrder] int NOT NULL,
            CONSTRAINT [PK_CatalogProductImages] PRIMARY KEY ([Id]),
            CONSTRAINT [FK_CatalogProductImages_CatalogProducts_CatalogProductId] FOREIGN KEY ([CatalogProductId])
                REFERENCES [CatalogProducts] ([Id]) ON DELETE CASCADE
        );
        CREATE INDEX [IX_CatalogProductImages_CatalogProductId] ON [CatalogProductImages] ([CatalogProductId]);
    END;

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223130000_AddCatalogProducts', N'10.0.5');

    COMMIT;
END;
GO

SELECT * FROM [__EFMigrationsHistory];
