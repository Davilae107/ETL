# 🚀 Guía de Inicio Rápido - ETL Worker Service

## Pasos para ejecutar el proyecto

### 1️⃣ Crear la Base de Datos

Ejecuta el script SQL en SQL Server Management Studio:
```
Scripts\CreateDatabase.sql
```

Este script creará:
- ✅ Base de datos `DataWarehouseDB`
- ✅ Tablas: DataSources, Customers, Products, Invoices, Sales
- ✅ Índices para mejor rendimiento
- ✅ Registros iniciales en DataSources

### 2️⃣ Configurar appsettings.json

Edita el archivo `appsettings.json` con tus datos:

```json
{
  "ConnectionStrings": {
    "DataWarehouse": "Server=TU_SERVIDOR;Database=DataWarehouseDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "ETLSettings": {
    "CsvFolder": "RUTA_COMPLETA_A_TUS_CSV",
    "ApiBaseUrl": "https://tu-api.com",
    "ExternalDbConnection": "Server=...;Database=...;",
    "IntervalMinutes": 60
  }
}
```

### 3️⃣ Preparar Archivos CSV

**Opción A:** Usar datos de ejemplo
- Copia los archivos de `SampleData\` a la carpeta configurada en `CsvFolder`
- Por ejemplo: `C:\ETL\CSV\`

**Opción B:** Crear tus propios archivos
- Crea los archivos siguiendo el formato de `SampleData\`
- Archivos requeridos: `customers.csv`, `products.csv`, `sales.csv`

### 4️⃣ Restaurar Paquetes NuGet

```powershell
dotnet restore
```

### 5️⃣ Compilar el Proyecto

```powershell
dotnet build
```

### 6️⃣ Ejecutar el Worker Service

```powershell
dotnet run
```

## 📊 ¿Qué verás en la consola?

```
[INFO] ETL Worker Service iniciado a las: 10/24/2024 10:00:00 AM
[INFO] Intervalo de ejecución: 60 minutos
[INFO] ========================================
[INFO] Iniciando proceso ETL a las: 10/24/2024 10:00:00 AM
[INFO] ========================================
[INFO] [EXTRACT] Iniciando extracción de datos...
[INFO] CSV: 5 clientes extraídos
[INFO] CSV: 10 productos extraídos
[INFO] CSV: 16 ventas extraídas
[INFO] API: 0 clientes extraídos (esperando tu API)
[INFO] API: 0 productos extraídos (esperando tu API)
[INFO] Database: 0 ventas históricas extraídas
[INFO] [EXTRACT] Extracción completada: 31 registros totales
[INFO] [TRANSFORM] Iniciando transformación de datos...
[INFO] Transformación de clientes: 5 válidos de 5 totales
[INFO] Transformación de productos: 10 válidos de 10 totales
[INFO] Transformación de ventas: 16 válidas de 16 totales
[INFO] [TRANSFORM] Transformación completada: 31 registros validados
[INFO] [LOAD] Iniciando carga de datos al Data Warehouse...
[INFO] Carga de clientes completada: 5 registros
[INFO] Carga de productos completada: 10 registros
[INFO] Carga de ventas completada: 16 registros
[INFO] [LOAD] Carga completada: 31 registros insertados/actualizados
[INFO] 
[INFO] ===== RESUMEN DEL PROCESO ETL =====
[INFO] Registros extraídos:    31
[INFO] Registros transformados: 31
[INFO] Registros cargados:      31
[INFO] ===================================
[INFO] ========================================
[INFO] Proceso ETL completado a las: 10/24/2024 10:00:15 AM
[INFO] Próxima ejecución en 60 minutos
[INFO] ========================================
```

## 🔍 Verificar los Datos

Ejecuta estas consultas en SQL Server:

```sql
USE DataWarehouseDB;

-- Ver clientes cargados
SELECT * FROM Customers;

-- Ver productos cargados
SELECT * FROM Products;

-- Ver facturas creadas
SELECT * FROM Invoices;

-- Ver ventas con detalles
SELECT 
    s.ID_Venta,
    i.Numero_Factura,
    c.Nombre + ' ' + c.Apellido AS Cliente,
    p.Nombre AS Producto,
    s.Cantidad,
    s.Precio_Unitario,
    s.Total_Linea,
    s.Fecha_Venta
FROM Sales s
JOIN Invoices i ON s.ID_Factura = i.ID_Factura
JOIN Customers c ON i.ID_Cliente = c.ID_Cliente
JOIN Products p ON s.ID_Producto = p.ID_Producto
ORDER BY s.Fecha_Venta DESC;

-- Resumen por fuente de datos
SELECT 
    ds.Nombre AS Fuente,
    COUNT(c.ID_Cliente) AS Clientes,
    COUNT(p.ID_Producto) AS Productos,
    COUNT(s.ID_Venta) AS Ventas
FROM DataSources ds
LEFT JOIN Customers c ON ds.ID_Fuente = c.ID_Fuente
LEFT JOIN Products p ON ds.ID_Fuente = p.ID_Fuente
LEFT JOIN Sales s ON ds.ID_Fuente = s.ID_Fuente
GROUP BY ds.Nombre;
```

## 🛑 Detener el Worker Service

- Presiona `Ctrl + C` en la consola
- El servicio se detendrá de forma segura (graceful shutdown)

## 📝 Notas Importantes

### Si NO tienes una API REST todavía:
- ✅ El Worker Service funcionará sin problemas
- ⚠️ Solo verás logs indicando que la API no retornó datos
- 📋 Los clientes y productos de CSV se cargarán normalmente

### Si NO tienes base de datos externa:
- ✅ El Worker Service funcionará sin problemas
- ⚠️ Solo verás logs de error de conexión a la BD externa
- 📋 Las ventas de CSV se cargarán normalmente

### Configurar para que se ejecute solo 1 vez (para pruebas):
En `appsettings.json` cambia:
```json
"IntervalMinutes": 1440  // 24 horas
```

O modifica `ETLWorker.cs` para ejecutar solo 1 vez y salir.

## 🔧 Personalización

### Cambiar el intervalo de ejecución:
Edita `appsettings.json`:
```json
"IntervalMinutes": 30  // Ejecutar cada 30 minutos
```

### Habilitar logs más detallados:
Edita `appsettings.json`:
```json
"Logging": {
  "LogLevel": {
    "Default": "Debug",  // Cambiar a Debug
    "Microsoft": "Information"
  }
}
```

## ✅ Checklist de Configuración

- [ ] Base de datos creada con script SQL
- [ ] Tabla DataSources tiene 3 registros (CSV, API, Database)
- [ ] Carpeta C:\ETL\CSV creada
- [ ] Archivos CSV copiados a la carpeta
- [ ] appsettings.json configurado con tu servidor
- [ ] Paquetes NuGet restaurados
- [ ] Proyecto compilado sin errores

## 🆘 Solución de Problemas

### Error: "No se pudieron obtener los IDs de las fuentes de datos"
```sql
-- Verificar que existan las fuentes
SELECT * FROM DataSources WHERE Estado = 1;

-- Si no existen, ejecuta de nuevo el script CreateDatabase.sql
```

### Error: "Could not find a part of the path"
- Verifica que la carpeta CSV exista
- Verifica que la ruta en appsettings.json sea correcta
- Usa rutas absolutas, no relativas

### Error: "Login failed for user"
- Verifica la cadena de conexión en appsettings.json
- Asegúrate que tu usuario tiene permisos en la base de datos

## 🎉 ¡Listo!

Tu Worker Service ETL está funcionando. Los datos se cargarán automáticamente cada 60 minutos (o el intervalo que configures).

Para más detalles, consulta el archivo `README.md` completo.
