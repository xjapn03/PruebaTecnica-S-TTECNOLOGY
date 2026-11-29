USE [master];
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'pruebatecnica_app')
BEGIN
    DECLARE @createLogin nvarchar(max) =
        N'CREATE LOGIN [pruebatecnica_app] WITH PASSWORD = N''' +
        REPLACE(N'$(APP_PASSWORD)', N'''', N'''''') + N''', CHECK_POLICY = ON;';
    EXEC (@createLogin);
END
ELSE
BEGIN
    DECLARE @alterLogin nvarchar(max) =
        N'ALTER LOGIN [pruebatecnica_app] WITH PASSWORD = N''' +
        REPLACE(N'$(APP_PASSWORD)', N'''', N'''''') + N''';';
    EXEC (@alterLogin);
END;
GO

USE [PruebaTecnica];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'pruebatecnica_app')
BEGIN
    CREATE USER [pruebatecnica_app] FOR LOGIN [pruebatecnica_app];
END;
GO

GRANT SELECT, INSERT, UPDATE ON dbo.Productos TO [pruebatecnica_app];
GO

DENY DELETE ON dbo.Productos TO [pruebatecnica_app];
GO
