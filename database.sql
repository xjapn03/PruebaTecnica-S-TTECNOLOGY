IF DB_ID(N'PruebaTecnica') IS NULL
BEGIN
    EXEC(N'CREATE DATABASE [PruebaTecnica]');
END;
GO

USE [PruebaTecnica];
GO

IF OBJECT_ID(N'dbo.Productos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Productos
    (
        Id INT IDENTITY(1, 1) NOT NULL
            CONSTRAINT PK_Productos PRIMARY KEY,
        Nombre VARCHAR(100) NOT NULL,
        Descripcion VARCHAR(500) NULL,
        Precio DECIMAL(18, 2) NOT NULL,
        Stock INT NOT NULL,
        Activo BIT NOT NULL
            CONSTRAINT DF_Productos_Activo DEFAULT (1),
        FechaCreacion DATETIME NOT NULL
            CONSTRAINT DF_Productos_FechaCreacion DEFAULT (GETUTCDATE())
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = 'Laptop')
BEGIN
    INSERT INTO dbo.Productos (Nombre, Descripcion, Precio, Stock, Activo, FechaCreacion)
    VALUES ('Laptop', 'Laptop de 14 pulgadas', 1200.00, 10, 1, GETUTCDATE());
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = 'Mouse')
BEGIN
    INSERT INTO dbo.Productos (Nombre, Descripcion, Precio, Stock, Activo, FechaCreacion)
    VALUES ('Mouse', 'Mouse inalambrico', 25.00, 50, 1, GETUTCDATE());
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Productos WHERE Nombre = 'Teclado')
BEGIN
    INSERT INTO dbo.Productos (Nombre, Descripcion, Precio, Stock, Activo, FechaCreacion)
    VALUES ('Teclado', 'Teclado mecanico', 80.00, 30, 1, GETUTCDATE());
END;
GO
