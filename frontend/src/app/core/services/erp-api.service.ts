import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateSaleRequest,
  CreateProductRequest,
  PagedResult,
  Product,
  Sale,
  StockMovement
} from '../models/erp.models';

@Injectable({ providedIn: 'root' })
export class ErpApiService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = environment.apiUrl;

  getProducts(search = ''): Observable<PagedResult<Product>> {
    const params = new HttpParams()
      .set('search', search)
      .set('page', 1)
      .set('pageSize', 50)
      .set('sortBy', 'name');
    return this.http.get<PagedResult<Product>>(`${this.apiUrl}/products`, { params });
  }

  createProduct(request: CreateProductRequest): Observable<Product> {
    return this.http.post<Product>(`${this.apiUrl}/products`, request);
  }

  createSale(request: CreateSaleRequest): Observable<Sale> {
    return this.http.post<Sale>(`${this.apiUrl}/sales`, request);
  }

  getMovements(): Observable<PagedResult<StockMovement>> {
    const params = new HttpParams().set('page', 1).set('pageSize', 50);
    return this.http.get<PagedResult<StockMovement>>(`${this.apiUrl}/inventory/movements`, { params });
  }

  adjustStock(request: {
    productId: string;
    quantity: number;
    unitCost: number | null;
    reason: string;
    user: string;
  }): Observable<StockMovement> {
    return this.http.post<StockMovement>(`${this.apiUrl}/inventory/adjustments`, request);
  }

  receivePurchase(request: {
    productId: string;
    purchaseQuantity: number;
    purchaseUnitCost: number;
    reference: string;
    user: string;
  }): Observable<StockMovement> {
    return this.http.post<StockMovement>(`${this.apiUrl}/inventory/receipts`, request);
  }
}
