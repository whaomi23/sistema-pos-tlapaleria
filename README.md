# ERP de Tlapalería POS

<p>
  <img src="https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white" alt=".NET 9">
  <img src="https://img.shields.io/badge/Angular-22-DD0031?logo=angular&logoColor=white" alt="Angular 22">
  <img src="https://img.shields.io/badge/SQL%20Server-Database-CC2927?logo=microsoftsqlserver&logoColor=white" alt="Microsoft SQL Server">
</p>

Sistema ERP y punto de venta para tlapalerías. Este MVP integra catálogo, ventas de mostrador e inventario en una solución con ASP.NET Core .NET 9, Entity Framework Core, SQL Server y Angular 22 standalone.

## Capturas de pantalla

### Inicio de sesión

![Pantalla de inicio de sesión](screenshots/login.png)

### Solicitud de cuenta

![Pantalla para solicitar una cuenta](screenshots/register.png)

### Panel del ERP

![Panel de módulos del ERP](screenshots/dashboard.png)

### Punto de venta

![Pantalla del punto de venta](screenshots/pos.png)

### Inventario

![Pantalla de inventario y movimientos](screenshots/inventory.png)

Las capturas muestran la interfaz de demostración; no contienen datos reales.

## Requisitos

- .NET SDK 9
- SQL Server LocalDB (o una instancia de SQL Server)
- Node.js y npm

## Configuración y ejecución

1. Configura `ConnectionStrings:DefaultConnection` en `backend/Tlapaleria.Api/appsettings.json` o mediante la variable `ConnectionStrings__DefaultConnection`.
2. Instala EF CLI si aún no está instalado:

   ```powershell
   dotnet tool install --global dotnet-ef --version 9.0.3
   ```

3. Crea las tablas y ejecuta la API:

   ```powershell
   dotnet ef database update --project backend\Tlapaleria.Infrastructure --startup-project backend\Tlapaleria.Api
   dotnet run --project backend\Tlapaleria.Api --launch-profile http
   ```

   La API escucha en `http://localhost:5244`; OpenAPI en desarrollo está en `/openapi/v1.json`.

4. En otra terminal:

   ```powershell
   Set-Location frontend
   npm ci
   npm start
   ```

   Abre `http://localhost:4200`. La URL de API y los orígenes CORS se configuran respectivamente en `frontend/src/environments/environment.ts` y `backend/Tlapaleria.Api/appsettings.json`.

## Flujo inicial

El catálogo inicia vacío. Crea un producto con `POST /api/products`, registra existencia por `POST /api/inventory/receipts` y vende desde POS. Ejemplo de producto que se compra por caja de 100 y se vende por pieza:

```json
{
  "sku": "PIJA-001",
  "barcode": "7500000000012",
  "supplierCode": "PROV-PIJA-01",
  "name": "Pija galvanizada",
  "category": "Tornillería",
  "brand": "Marca ejemplo",
  "location": "Pasillo 3 - Anaquel B",
  "baseUnit": "pieza",
  "purchaseUnit": "caja",
  "purchaseConversion": 100,
  "minimumStock": 10,
  "maximumStock": 500,
  "taxRate": 0.16,
  "retailPrice": 1.25,
  "wholesalePrice": 0.95,
  "wholesaleThreshold": 50
}
```

La recepción recibe cantidad y costo por unidad de compra, convierte la existencia a la unidad base, calcula costo promedio ponderado y escribe un movimiento en la misma transacción. Ventas descuentan inventario y crean kardex/partidas de venta en una transacción; `rowversion` evita que dos ventas concurrentes consuman la misma existencia. Los listados de productos y movimientos usan paginación del servidor.

## Alcance de este corte

Incluye catálogo consultable y creable por API, ajustes manuales, recepción con conversión, Kardex, búsqueda del POS por SKU/código/nombre/marca/ubicación, cantidades de hasta tres decimales, precio mayoreo por umbral, IVA, cobro en efectivo/tarjeta/transferencia y cálculo de cambio.

El frontend incluye pantallas de inicio de sesión y solicitud de registro; son únicamente interfaz. El acceso explícito a demostración abre el POS sin autenticar. No autentica ni envía credenciales; opcionalmente recuerda solo el correo en el dispositivo, nunca la contraseña.

No incluye todavía autenticación JWT/roles, identidad confiable de cajero, pagos mixtos/crédito, proveedores y órdenes de compra, cuentas por cobrar/pagar, apartados, corte de caja, CFDI/PAC, garantías/RMA, sucursales ni dashboard. Los campos `user`/`cashier` del MVP son datos enviados por el cliente, no identidad autenticada. **No expongas esta API a producción ni a redes no confiables antes de implementar autenticación/autorización y auditoría de identidad.**

## Validación

```powershell
dotnet test Tlapaleria.sln
Set-Location frontend
npm test -- --watch=false
npm run build
```
