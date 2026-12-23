/*
    Equivalent of the EF Core migration 20261223150000_AddStockStatus.
      - CatalogProducts.StockStatus  : 'InStock', 'LowStock' or 'OutOfStock' (existing products become 'InStock').
      - ProductAvailabilities table  : stock status of the built-in product pages (Ultra Guard, UV, ...).
    Safe to run more than once (it checks what already exists).
    Run in SSMS against the SRVIndia database, AFTER AddAccessLevelAndFeatured.sql.
*/
USE [SRVIndia];
GO

IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261223150000_AddStockStatus')
BEGIN
    BEGIN TRANSACTION;

    IF COL_LENGTH(N'[CatalogProducts]', N'StockStatus') IS NULL
        ALTER TABLE [CatalogProducts] ADD [StockStatus] nvarchar(20) NOT NULL
            CONSTRAINT [DF_CatalogProducts_StockStatus] DEFAULT N'InStock';

    IF OBJECT_ID(N'[ProductAvailabilities]') IS NULL
    BEGIN
        CREATE TABLE [ProductAvailabilities] (
            [Id] int NOT NULL IDENTITY(1, 1),
            [PageKey] nvarchar(50) NOT NULL,
            [StockStatus] nvarchar(20) NOT NULL,
            [UpdatedAt] datetime2 NOT NULL,
            [UpdatedBy] nvarchar(100) NULL,
            CONSTRAINT [PK_ProductAvailabilities] PRIMARY KEY ([Id])
        );
        CREATE UNIQUE INDEX [IX_ProductAvailabilities_PageKey] ON [ProductAvailabilities] ([PageKey]);
    END

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261223150000_AddStockStatus', N'10.0.5');

    COMMIT;
END
GO
