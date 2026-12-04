BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204001643_SeguridadLogin'
)
BEGIN
    ALTER TABLE [Usuarios] ADD [BloqueadoHasta] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204001643_SeguridadLogin'
)
BEGIN
    ALTER TABLE [Usuarios] ADD [IntentosFallidos] int NOT NULL DEFAULT 0;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204001643_SeguridadLogin'
)
BEGIN
    ALTER TABLE [Usuarios] ADD [TokenRecuperacionExpira] datetime2 NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204001643_SeguridadLogin'
)
BEGIN
    ALTER TABLE [Usuarios] ADD [TokenRecuperacionHash] nvarchar(64) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204001643_SeguridadLogin'
)
BEGIN
    ALTER TABLE [Usuarios] ADD [UltimaIpIntento] nvarchar(45) NULL;
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204001643_SeguridadLogin'
)
BEGIN
    EXEC(N'UPDATE [Usuarios] SET [BloqueadoHasta] = NULL, [IntentosFallidos] = 0, [TokenRecuperacionExpira] = NULL, [TokenRecuperacionHash] = NULL, [UltimaIpIntento] = NULL
    WHERE [IdUsuario] = 1;
    SELECT @@ROWCOUNT');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204001643_SeguridadLogin'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204001643_SeguridadLogin', N'8.0.0');
END;
GO

COMMIT;
GO

