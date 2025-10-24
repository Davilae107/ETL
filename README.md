# DataWarehouse ETL Worker Service

Worker Service en .NET 8 que realiza un proceso ETL (Extract, Transform, Load) para cargar datos en un Data Warehouse desde múltiples fuentes de datos.

## 📁 Estructura del Proyecto

```
DataWarehouseETL/
├── Program.cs                          # Punto de entrada y configuración de DI
├── ETLWorker.cs                        # BackgroundService principal
├── appsettings.json                    # Configuración
├── DataWarehouseETL.csproj            # Archivo del proyecto
├── Models/                             # Modelos de datos
│   ├── Customer.cs
│   ├── Product.cs
│   ├── Invoice.cs
│   ├── Sale.cs
│   └── DataSource.cs
├── Services/
│   ├── Extraction/                     # Servicios de extracción
│   │   ├── IDataExtractionService.cs
│   │   ├── CsvExtractionService.cs
│   │   ├── ApiExtractionService.cs
│   │   └── DatabaseExtractionService.cs
│   ├── Transform/                      # Servicios de transformación
│   │   └── DataTransformationService.cs
│   └── Load/                          # Servicios de carga
│       └── DataLoadService.cs
└── Repositories/                       # Acceso a datos con ADO.NET
    └── DataWarehouseRepository.cs
```

## 🔧 Requisitos Previos

1. **.NET 8 SDK** instalado
2. **SQL Server** (local o remoto)
3. **Base de datos** creada con las tablas especificadas

## 📊 Tablas de Base de Datos Requeridas

Antes de ejecutar el Worker Service, asegúrate de tener estas tablas creadas:

### 1. DataSources
```sql
CREATE TABLE DataSources (
    ID_Fuente INT PRIMARY KEY IDENTITY(1,1),
    Nombre NVARCHAR(100) NOT NULL,
    Tipo NVARCHAR(50) NOT NULL,
    URL_Conexion NVARCHAR(500),
    Fecha_Creacion DATETIME2 DEFAULT GETDATE(),
    Estado BIT DEFAULT 1
);

-- Insertar registros de fuentes
INSERT INTO DataSources (Nombre, Tipo, URL_Conexion, Estado)
VALUES 
    ('Archivos CSV Local', 'CSV', 'C:\ETL\CSV', 1),
    ('API Externa Clientes', 'API', 'https://api.example.com', 1),
    ('Base Datos Historica', 'Database', 'Server=external;Database=HistoricoVentas', 1);
```

### 2. Customers
```sql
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
```

### 3. Products
```sql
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
```

### 4. Invoices
```sql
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
```

### 5. Sales
```sql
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
```

## ⚙️ Configuración

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DataWarehouse": "Server=localhost;Database=DataWarehouseDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "ETLSettings": {
    "CsvFolder": "C:\\ETL\\CSV",
    "ApiBaseUrl": "https://api.example.com",
    "ExternalDbConnection": "Server=external;Database=HistoricoVentas;User=sa;Password=xxx;",
    "IntervalMinutes": 60
  }
}
```

**Parámetros:**
- `DataWarehouse`: Cadena de conexión a tu Data Warehouse
- `CsvFolder`: Ruta donde se encuentran los archivos CSV
- `ApiBaseUrl`: URL base de la API REST
- `ExternalDbConnection`: Conexión a la base de datos externa
- `IntervalMinutes`: Intervalo de ejecución del ETL (en minutos)

## 📄 Archivos CSV Requeridos

El Worker Service espera encontrar estos archivos en la carpeta configurada (`CsvFolder`):

### customers.csv
```csv
Codigo_Cliente,Nombre,Apellido,Email,Telefono,Direccion,Ciudad,Pais
C001,Juan,Perez,juan.perez@email.com,809-555-0001,Calle Principal 123,Santo Domingo,República Dominicana
C002,Maria,Garcia,maria.garcia@email.com,809-555-0002,Av. Independencia 456,Santiago,República Dominicana
```

### products.csv
```csv
Codigo_Producto,Nombre,Descripcion,Categoria,Subcategoria,Precio_Base,Unidad_Medida,Stock_Disponible
P001,Laptop Dell,Laptop Dell Inspiron 15,Electrónica,Computadoras,25000.00,UNIDAD,50
P002,Mouse Logitech,Mouse inalámbrico,Electrónica,Accesorios,500.00,UNIDAD,200
```

### sales.csv
```csv
Numero_Factura,Codigo_Cliente,Codigo_Producto,Cantidad,Precio_Unitario,Descuento_Linea,Fecha_Venta
FAC-001,C001,P001,2,25000.00,1000.00,2024-10-01
FAC-001,C001,P002,1,500.00,0.00,2024-10-01
FAC-002,C002,P001,1,25000.00,500.00,2024-10-02
```

## 🚀 Instalación y Ejecución

### 1. Restaurar paquetes NuGet
```bash
dotnet restore
```

### 2. Compilar el proyecto
```bash
dotnet build
```

### 3. Ejecutar el Worker Service
```bash
dotnet run
```

### 4. Publicar para producción
```bash
dotnet publish -c Release -o ./publish
```

## 🔄 Flujo del Proceso ETL

### 1. **EXTRACT** (Extracción)
- **CSV**: Lee archivos `customers.csv`, `products.csv` y `sales.csv`
- **API**: Consume endpoints `/api/customers` y `/api/products`
- **Database**: Consulta ventas históricas de la base de datos externa

### 2. **TRANSFORM** (Transformación)
- Valida campos obligatorios
- Normaliza texto (trim, capitalización)
- Valida formatos de email
- Asigna ID de fuente (1=CSV, 2=API, 3=Database)
- Maneja valores nulos
- Valida rangos numéricos

### 3. **LOAD** (Carga)
- **Clientes**: Inserta nuevos o actualiza existentes (por `Codigo_Cliente`)
- **Productos**: Inserta nuevos o actualiza existentes (por `Codigo_Producto`)
- **Ventas**: 
  1. Crea facturas agrupando ventas
  2. Calcula totales e impuestos
  3. Inserta líneas de venta asociadas

## 📝 Logging

El Worker Service genera logs detallados:

```
[INFO] Iniciando extracción de datos...
[INFO] CSV: 150 clientes extraídos
[INFO] API: 200 productos extraídos
[INFO] Database: 500 ventas históricas extraídas
[INFO] Transformación completada: 850 registros validados
[INFO] Carga completada: 850 registros insertados
[INFO] ===== RESUMEN DEL PROCESO ETL =====
[INFO] Registros extraídos:    850
[INFO] Registros transformados: 850
[INFO] Registros cargados:      850
```

## ⚠️ Manejo de Errores

- **Retry logic**: 3 intentos para llamadas a API con delay de 2 segundos
- **Transacciones**: Uso de transacciones SQL para garantizar integridad
- **Validaciones**: Logs de advertencia para registros inválidos
- **Graceful shutdown**: Manejo de `CancellationToken` para detención segura

## 🔐 Seguridad

- ✅ Queries parametrizadas (prevención de SQL Injection)
- ✅ Uso de `using` statements para liberar recursos
- ✅ Validación de datos antes de insertar
- ✅ Manejo de excepciones en cada capa

## 🛠️ Tecnologías Utilizadas

- **.NET 8**: Framework base
- **ADO.NET**: Acceso a datos (sin Entity Framework)
- **CsvHelper**: Lectura de archivos CSV
- **HttpClient**: Consumo de APIs REST
- **Dependency Injection**: Patrón de inyección de dependencias
- **BackgroundService**: Servicio en segundo plano

## 📞 API Endpoints Esperados

El Worker Service espera que tu API REST tenga estos endpoints:

### GET /api/customers
```json
[
  {
    "codigo_Cliente": "C001",
    "nombre": "Juan",
    "apellido": "Perez",
    "email": "juan.perez@email.com",
    "telefono": "809-555-0001",
    "direccion": "Calle Principal 123",
    "ciudad": "Santo Domingo",
    "pais": "República Dominicana"
  }
]
```

### GET /api/products
```json
[
  {
    "codigo_Producto": "P001",
    "nombre": "Laptop Dell",
    "descripcion": "Laptop Dell Inspiron 15",
    "categoria": "Electrónica",
    "subcategoria": "Computadoras",
    "precio_Base": 25000.00,
    "unidad_Medida": "UNIDAD",
    "stock_Disponible": 50
  }
]
```

## 🎯 Características Implementadas

✅ Worker Service con `BackgroundService`  
✅ Ejecución periódica configurable  
✅ Extracción desde CSV, API y Base de Datos  
✅ Transformación y validación de datos  
✅ Carga con ADO.NET puro (sin EF)  
✅ Patrón Repository  
✅ Inyección de dependencias  
✅ Logging detallado  
✅ Manejo de transacciones  
✅ Retry logic para APIs  
✅ Prevención de duplicados  
✅ Graceful shutdown  

## 📚 Próximos Pasos

1. Crear las tablas en SQL Server
2. Insertar registros en `DataSources`
3. Configurar `appsettings.json` con tus conexiones
4. Crear la carpeta `C:\ETL\CSV` y colocar archivos CSV de prueba
5. Ejecutar el Worker Service
6. Monitorear los logs
7. Verificar los datos en el Data Warehouse

## 🐛 Troubleshooting

**Error: "No se pudieron obtener los IDs de las fuentes de datos"**
- Verifica que la tabla `DataSources` tenga registros con `Estado = 1`
- Los tipos deben ser exactamente: `'CSV'`, `'API'`, `'Database'`

**Error: "Archivo CSV no encontrado"**
- Verifica que la ruta en `appsettings.json` sea correcta
- Asegúrate de que los archivos existan en la carpeta

**Error: "Error al conectar con API"**
- Verifica que la URL de la API sea accesible
- Revisa que los endpoints respondan correctamente

---

**Desarrollado con .NET 8 y ADO.NET** 🚀
