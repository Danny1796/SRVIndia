/*
    Equivalent of the EF Core migration 20261223140000_AddAccessLevelAndFeatured.
      - UserPermissions.AccessLevel : 'Read' (view only) or 'Edit' (add/edit/delete).
                                      Existing rights become 'Edit', so nobody loses access.
      - CatalogProducts.IsFeatured  : product appears in the home page "Star products" section.
    Safe to run more than once (it checks what already exists).
    Run in SSMS against the SRVIndia database, AFTER AddCatalogProducts.sql.
*/
USE [SRVIndia];
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223140000_AddAccessLevelAndFeatured')
BEGIN
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'[UserPermissions]', N'AccessLevel') IS NULL
        ALTER TABLE [UserPermissions] ADD [AccessLevel] nvarchar(10) NOT NULL
            CONSTRAINT [DF_UserPermissions_AccessLevel] DEFAULT N'Edit';

    IF COL_LENGTH(N'[CatalogProducts]', N'IsFeatured') IS NULL
        ALTER TABLE [CatalogProducts] ADD [IsFeatured] bit NOT NULL
            CONSTRAINT [DF_CatalogProducts_IsFeatured] DEFAULT CAST(0 AS bit);

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223140000_AddAccessLevelAndFeatured', N'10.0.5');

    COMMIT;
END
GO
