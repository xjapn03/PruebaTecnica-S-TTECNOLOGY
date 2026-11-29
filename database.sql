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

INSERT INTO dbo.Productos (Nombre, Descripcion, Precio, Stock, Activo, FechaCreacion)
SELECT semilla.Nombre, semilla.Descripcion, semilla.Precio, semilla.Stock, 1, GETUTCDATE()
FROM (VALUES
    ('Laptop Lenovo', 'Laptop empresarial', 2500000.00, 10),
    ('Mouse Logitech', 'Mouse inalambrico', 85000.00, 25),
    ('Teclado Mecánico', 'Teclado mecánico RGB', 250000.00, 15)
) AS semilla (Nombre, Descripcion, Precio, Stock)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Productos AS producto
    WHERE producto.Nombre = semilla.Nombre
);
GO
