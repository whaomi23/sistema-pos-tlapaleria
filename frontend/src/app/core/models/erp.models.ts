export interface Product {
  id: string;
  sku: string;
  barcode: string | null;
  supplierCode: string | null;
  name: string;
  category: string;
  brand: string | null;
  location: string | null;
  baseUnit: string;
  purchaseUnit: string;
  purchaseConversion: number;
  stock: number;
  minimumStock: number;
  maximumStock: number;
  averageCost: number;
  taxRate: number;
  retailPrice: number;
  wholesalePrice: number;
  wholesaleThreshold: number;
}

export type CreateProductRequest = Omit<Product, 'id' | 'stock' | 'averageCost'>;

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface StockMovement {
  id: string;
  productId: string;
  sku: string;
  productName: string;
  type: string;
  documentReference: string;
  quantity: number;
  previousStock: number;
  newStock: number;
  unitCost: number;
  user: string;
  occurredAt: string;
}

export type PaymentMethod = 'Efectivo' | 'Tarjeta' | 'Transferencia';

export interface CreateSaleRequest {
  paymentMethod: PaymentMethod;
  cashReceived: number | null;
  cashier: string;
  items: Array<{ productId: string; quantity: number }>;
}

export interface Sale {
  id: string;
  folio: string;
  paymentMethod: PaymentMethod;
  subtotal: number;
  tax: number;
  total: number;
  cashReceived: number;
  change: number;
  cashier: string;
  createdAt: string;
  items: Array<{
    productId: string;
    productName: string;
    quantity: number;
    unitPrice: number;
    subtotal: number;
    tax: number;
    total: number;
  }>;
}
