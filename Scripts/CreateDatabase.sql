-- =============================================
-- Script de Creación de Base de Datos
-- Data Warehouse ETL
-- =============================================

USE master;
GO

-- Crear la base de datos si no existe
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'DataWarehouseDB')
BEGIN
    CREATE DATABASE DataWarehouseDB;
    PRINT 'Base de datos DataWarehouseDB creada exitosamente.';
END
ELSE
BEGIN
    PRINT 'La base de datos DataWarehouseDB ya existe.';
END
GO

USE DataWarehouseDB;
GO

-- =============================================
-- 1. Tabla DataSources
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DataSources')
BEGIN
    CREATE TABLE DataSources (
        ID_Fuente INT PRIMARY KEY IDENTITY(1,1),
        Nombre NVARCHAR(100) NOT NULL,
        Tipo NVARCHAR(50) NOT NULL,
        URL_Conexion NVARCHAR(500),
        Fecha_Creacion DATETIME2 DEFAULT GETDATE(),
        Estado BIT DEFAULT 1
    );
    PRINT 'Tabla DataSources creada exitosamente.';
END
ELSE
BEGIN
    PRINT 'La tabla DataSources ya existe.';
END
GO

-- =============================================
-- 2. Tabla Customers
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Customers')
BEGIN
    CREATE TABLE Customers (
        ID_Cliente INT PRIMARY KEY IDENTITY(1,1),
        Codigo_Cliente NVARCHAR(20) UNIQUE NOT NULL,
        Nombre NVARCHAR(100) NOT NULL,
        Apellido NVARCHAR(100) NOT NULL,
        Email NVARCHAR(150),
        Telefono NVARCHAR(20),
        Direccion NVARCHAR(200),
        Ciudad NVARCHAR(100),
        Pais NVARCHAR(100),
        Fecha_Registro DATETIME2 DEFAULT GETDATE(),
        ID_Fuente INT FOREIGN KEY REFERENCES DataSources(ID_Fuente)
    );
    PRINT 'Tabla Customers creada exitosamente.';
    
    -- Crear índice en Codigo_Cliente para mejorar rendimiento
    CREATE INDEX IX_Customers_Codigo ON Customers(Codigo_Cliente);
END
ELSE
BEGIN
    PRINT 'La tabla Customers ya existe.';
END
GO

-- =============================================
-- 3. Tabla Products
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Products')
BEGIN
    CREATE TABLE Products (
        ID_Producto INT PRIMARY KEY IDENTITY(1,1),
        Codigo_Producto NVARCHAR(50) UNIQUE NOT NULL,
        Nombre NVARCHAR(200) NOT NULL,
        Descripcion NTEXT,
        Categoria NVARCHAR(100),
        Subcategoria NVARCHAR(100),
        Precio_Base DECIMAL(10,2) NOT NULL,
        Unidad_Medida NVARCHAR(20),
        Stock_Disponible INT DEFAULT 0,
        Fecha_Creacion DATETIME2 DEFAULT GETDATE(),
        Estado BIT DEFAULT 1,
        ID_Fuente INT FOREIGN KEY REFERENCES DataSources(ID_Fuente)
    );
    PRINT 'Tabla Products creada exitosamente.';
    
    -- Crear índice en Codigo_Producto para mejorar rendimiento
    CREATE INDEX IX_Products_Codigo ON Products(Codigo_Producto);
END
ELSE
BEGIN
    PRINT 'La tabla Products ya existe.';
END
GO

-- =============================================
-- 4. Tabla Invoices
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Invoices')
BEGIN
    CREATE TABLE Invoices (
        ID_Factura INT PRIMARY KEY IDENTITY(1,1),
        Numero_Factura NVARCHAR(50) UNIQUE NOT NULL,
        ID_Cliente INT FOREIGN KEY REFERENCES Customers(ID_Cliente),
        Fecha_Factura DATETIME2 NOT NULL,
        Subtotal DECIMAL(12,2) NOT NULL,
        Impuestos DECIMAL(12,2) NOT NULL,
        Descuentos DECIMAL(12,2) DEFAULT 0,
        Total_General DECIMAL(12,2) NOT NULL,
        Estado_Factura NVARCHAR(30) NOT NULL,
        Metodo_Pago NVARCHAR(50) NOT NULL,
        ID_Fuente INT FOREIGN KEY REFERENCES DataSources(ID_Fuente)
    );
    PRINT 'Tabla Invoices creada exitosamente.';
    
    -- Crear índice en Numero_Factura para mejorar rendimiento
    CREATE INDEX IX_Invoices_Numero ON Invoices(Numero_Factura);
    CREATE INDEX IX_Invoices_Cliente ON Invoices(ID_Cliente);
    CREATE INDEX IX_Invoices_Fecha ON Invoices(Fecha_Factura);
END
ELSE
BEGIN
    PRINT 'La tabla Invoices ya existe.';
END
GO

-- =============================================
-- 5. Tabla Sales
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Sales')
BEGIN
    CREATE TABLE Sales (
        ID_Venta INT PRIMARY KEY IDENTITY(1,1),
        ID_Factura INT FOREIGN KEY REFERENCES Invoices(ID_Factura),
        ID_Producto INT FOREIGN KEY REFERENCES Products(ID_Producto),
        Cantidad INT NOT NULL,
        Precio_Unitario DECIMAL(10,2) NOT NULL,
        Descuento_Linea DECIMAL(10,2) DEFAULT 0,
        Total_Linea AS (Cantidad * Precio_Unitario - Descuento_Linea) PERSISTED,
        Fecha_Venta DATETIME2 NOT NULL,
        ID_Fuente INT FOREIGN KEY REFERENCES DataSources(ID_Fuente)
    );
    PRINT 'Tabla Sales creada exitosamente.';
    
    -- Crear índices para mejorar rendimiento
    CREATE INDEX IX_Sales_Factura ON Sales(ID_Factura);
    CREATE INDEX IX_Sales_Producto ON Sales(ID_Producto);
    CREATE INDEX IX_Sales_Fecha ON Sales(Fecha_Venta);
END
ELSE
BEGIN
    PRINT 'La tabla Sales ya existe.';
END
GO

-- =============================================
-- Insertar Datos Iniciales en DataSources
-- =============================================
IF NOT EXISTS (SELECT * FROM DataSources WHERE Tipo = 'CSV')
BEGIN
    INSERT INTO DataSources (Nombre, Tipo, URL_Conexion, Estado)
    VALUES ('Archivos CSV Local', 'CSV', 'C:\ETL\CSV', 1);
    PRINT 'Fuente de datos CSV insertada.';
END

IF NOT EXISTS (SELECT * FROM DataSources WHERE Tipo = 'API')
BEGIN
    INSERT INTO DataSources (Nombre, Tipo, URL_Conexion, Estado)
    VALUES ('API Externa Clientes y Productos', 'API', 'https://api.example.com', 1);
    PRINT 'Fuente de datos API insertada.';
END

IF NOT EXISTS (SELECT * FROM DataSources WHERE Tipo = 'Database')
BEGIN
    INSERT INTO DataSources (Nombre, Tipo, URL_Conexion, Estado)
    VALUES ('Base Datos Historica Ventas', 'Database', 'Server=external;Database=HistoricoVentas', 1);
    PRINT 'Fuente de datos Database insertada.';
END
GO

-- =============================================
-- Verificación de Tablas Creadas
-- =============================================
PRINT '';
PRINT '========================================';
PRINT 'VERIFICACIÓN DE TABLAS CREADAS';
PRINT '========================================';

SELECT 
    t.name AS 'Tabla',
    (SELECT COUNT(*) FROM sys.columns c WHERE c.object_id = t.object_id) AS 'Columnas',
    (SELECT COUNT(*) FROM sys.indexes i WHERE i.object_id = t.object_id AND i.type > 0) AS 'Índices'
FROM sys.tables t
WHERE t.name IN ('DataSources', 'Customers', 'Products', 'Invoices', 'Sales')
ORDER BY t.name;
GO

-- =============================================
-- Verificación de Fuentes de Datos
-- =============================================
PRINT '';
PRINT 'FUENTES DE DATOS CONFIGURADAS:';
SELECT ID_Fuente, Nombre, Tipo, Estado FROM DataSources;
GO

PRINT '';
PRINT '========================================';
PRINT 'BASE DE DATOS CONFIGURADA EXITOSAMENTE';
PRINT '========================================';
PRINT 'Ahora puedes ejecutar el Worker Service ETL.';
GO
