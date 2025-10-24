-- ═══════════════════════════════════════════════════════════════════════════
-- ANÁLISIS DE VENTAS - DATA WAREHOUSE SalesAnalysisDB
-- ═══════════════════════════════════════════════════════════════════════════

USE SalesAnalysisDB;
GO

PRINT '═══════════════════════════════════════════════════════════════════════════';
PRINT '               ANÁLISIS DE VENTAS - DATA WAREHOUSE';
PRINT '═══════════════════════════════════════════════════════════════════════════';
PRINT '';

-- ═══════════════════════════════════════════════════════════════════════════
-- PREGUNTA 1: ¿Cuál es el total de ventas global registrado en el sistema?
-- ═══════════════════════════════════════════════════════════════════════════
PRINT '📊 PREGUNTA 1: ¿Cuál es el total de ventas global registrado en el sistema?';
PRINT '';

SELECT 
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Ventas Global',
    FORMAT(COUNT(*), 'N0') as 'Total Líneas de Venta'
FROM Sales s;

PRINT '';
PRINT '───────────────────────────────────────────────────────────────────────────';
PRINT '';

-- ═══════════════════════════════════════════════════════════════════════════
-- PREGUNTA 2: ¿Cuál es el promedio de ventas por transacción?
-- ═══════════════════════════════════════════════════════════════════════════
PRINT '📈 PREGUNTA 2: ¿Cuál es el promedio de ventas por transacción?';
PRINT '';

SELECT 
    FORMAT(AVG(TotalFactura), 'C', 'en-US') as 'Promedio por Transacción',
    FORMAT(COUNT(*), 'N0') as 'Total de Transacciones',
    FORMAT(MIN(TotalFactura), 'C', 'en-US') as 'Venta Mínima',
    FORMAT(MAX(TotalFactura), 'C', 'en-US') as 'Venta Máxima'
FROM (
    SELECT 
        i.Numero_Factura,
        SUM(s.Total_Linea) as TotalFactura
    FROM Sales s
    INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
    GROUP BY i.Numero_Factura
) as Facturas;

PRINT '';
PRINT '───────────────────────────────────────────────────────────────────────────';
PRINT '';

-- ═══════════════════════════════════════════════════════════════════════════
-- PREGUNTA 3: ¿Cuántas ventas totales se realizaron en un periodo específico?
-- ═══════════════════════════════════════════════════════════════════════════
PRINT '📅 PREGUNTA 3: ¿Cuántas ventas totales se realizaron en un periodo específico?';
PRINT '';
PRINT '   A) VENTAS POR AÑO:';
PRINT '';

SELECT 
    YEAR(i.Fecha_Factura) as 'Año',
    COUNT(DISTINCT i.Numero_Factura) as 'Número de Transacciones',
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Ventas'
FROM Sales s
INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
GROUP BY YEAR(i.Fecha_Factura)
ORDER BY YEAR(i.Fecha_Factura) DESC;

PRINT '';
PRINT '   B) VENTAS POR MES (Últimos 12 meses):';
PRINT '';

SELECT TOP 12
    DATENAME(MONTH, i.Fecha_Factura) + ' ' + CAST(YEAR(i.Fecha_Factura) AS VARCHAR) as 'Periodo',
    COUNT(DISTINCT i.Numero_Factura) as 'Transacciones',
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Ventas'
FROM Sales s
INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
GROUP BY YEAR(i.Fecha_Factura), MONTH(i.Fecha_Factura), DATENAME(MONTH, i.Fecha_Factura)
ORDER BY YEAR(i.Fecha_Factura) DESC, MONTH(i.Fecha_Factura) DESC;

PRINT '';
PRINT '   C) VENTAS POR DÍA (Últimos 10 días con ventas):';
PRINT '';

SELECT TOP 10
    CONVERT(VARCHAR, i.Fecha_Factura, 23) as 'Fecha',
    COUNT(DISTINCT i.Numero_Factura) as 'Transacciones',
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Ventas'
FROM Sales s
INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
GROUP BY CONVERT(VARCHAR, i.Fecha_Factura, 23)
ORDER BY CONVERT(VARCHAR, i.Fecha_Factura, 23) DESC;

PRINT '';
PRINT '───────────────────────────────────────────────────────────────────────────';
PRINT '';

-- ═══════════════════════════════════════════════════════════════════════════
-- PREGUNTA 4: ¿Cuál es el volumen de ventas por país, región o ciudad?
-- ═══════════════════════════════════════════════════════════════════════════
PRINT '🌍 PREGUNTA 4: ¿Cuál es el volumen de ventas por país, región o ciudad?';
PRINT '';
PRINT '   A) VOLUMEN DE VENTAS POR PAÍS (Top 10):';
PRINT '';

SELECT TOP 10
    c.Pais as 'País',
    COUNT(DISTINCT i.Numero_Factura) as 'Transacciones',
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Ventas',
    FORMAT(
        (SUM(s.Total_Linea) * 100.0 / (SELECT SUM(Total_Linea) FROM Sales)),
        'N2'
    ) + '%' as 'Porcentaje del Total'
FROM Sales s
INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
INNER JOIN Customers c ON i.ID_Cliente = c.ID_Cliente
WHERE c.Pais IS NOT NULL AND c.Pais <> ''
GROUP BY c.Pais
ORDER BY SUM(s.Total_Linea) DESC;

PRINT '';
PRINT '   B) VOLUMEN DE VENTAS POR CIUDAD (Top 10):';
PRINT '';

SELECT TOP 10
    c.Ciudad as 'Ciudad',
    c.Pais as 'País',
    COUNT(DISTINCT i.Numero_Factura) as 'Transacciones',
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Ventas',
    FORMAT(
        (SUM(s.Total_Linea) * 100.0 / (SELECT SUM(Total_Linea) FROM Sales)),
        'N2'
    ) + '%' as 'Porcentaje del Total'
FROM Sales s
INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
INNER JOIN Customers c ON i.ID_Cliente = c.ID_Cliente
WHERE c.Ciudad IS NOT NULL AND c.Ciudad <> ''
GROUP BY c.Ciudad, c.Pais
ORDER BY SUM(s.Total_Linea) DESC;

PRINT '';
PRINT '───────────────────────────────────────────────────────────────────────────';
PRINT '';

-- ═══════════════════════════════════════════════════════════════════════════
-- ESTADÍSTICAS GENERALES DEL DATA WAREHOUSE
-- ═══════════════════════════════════════════════════════════════════════════
PRINT '╔═══════════════════════════════════════════════════════════════════════╗';
PRINT '║           ESTADÍSTICAS GENERALES DEL DATA WAREHOUSE                   ║';
PRINT '╚═══════════════════════════════════════════════════════════════════════╝';
PRINT '';

SELECT 
    'Total de Clientes' as 'Métrica',
    FORMAT(COUNT(*), 'N0') as 'Valor'
FROM Customers
UNION ALL
SELECT 
    'Total de Productos',
    FORMAT(COUNT(*), 'N0')
FROM Products
UNION ALL
SELECT 
    'Total de Facturas',
    FORMAT(COUNT(*), 'N0')
FROM Invoices
UNION ALL
SELECT 
    'Total de Líneas de Venta',
    FORMAT(COUNT(*), 'N0')
FROM Sales
UNION ALL
SELECT 
    'Total Ventas Global',
    FORMAT(SUM(Total_Linea), 'C', 'en-US')
FROM Sales;

PRINT '';
PRINT '═══════════════════════════════════════════════════════════════════════════';
PRINT '                    ANÁLISIS COMPLETADO EXITOSAMENTE';
PRINT '═══════════════════════════════════════════════════════════════════════════';
PRINT '';

-- ═══════════════════════════════════════════════════════════════════════════
-- ANÁLISIS ADICIONAL: Top Productos más vendidos
-- ═══════════════════════════════════════════════════════════════════════════
PRINT '';
PRINT '📦 ANÁLISIS ADICIONAL: Top 10 Productos Más Vendidos';
PRINT '';

SELECT TOP 10
    p.Codigo_Producto,
    p.Nombre as 'Producto',
    p.Categoria,
    SUM(s.Cantidad) as 'Unidades Vendidas',
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Ventas'
FROM Sales s
INNER JOIN Products p ON s.ID_Producto = p.ID_Producto
GROUP BY p.Codigo_Producto, p.Nombre, p.Categoria
ORDER BY SUM(s.Total_Linea) DESC;

PRINT '';

-- ═══════════════════════════════════════════════════════════════════════════
-- ANÁLISIS ADICIONAL: Top Clientes
-- ═══════════════════════════════════════════════════════════════════════════
PRINT '👥 ANÁLISIS ADICIONAL: Top 10 Clientes con Mayores Compras';
PRINT '';

SELECT TOP 10
    c.Codigo_Cliente,
    c.Nombre + ' ' + c.Apellido as 'Cliente',
    c.Ciudad,
    c.Pais,
    COUNT(DISTINCT i.Numero_Factura) as 'Número de Compras',
    FORMAT(SUM(s.Total_Linea), 'C', 'en-US') as 'Total Gastado'
FROM Sales s
INNER JOIN Invoices i ON s.ID_Factura = i.ID_Factura
INNER JOIN Customers c ON i.ID_Cliente = c.ID_Cliente
GROUP BY c.Codigo_Cliente, c.Nombre, c.Apellido, c.Ciudad, c.Pais
ORDER BY SUM(s.Total_Linea) DESC;

PRINT '';
PRINT 'FIN DEL ANÁLISIS';
GO
