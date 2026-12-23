import { CurrencyPipe, DatePipe, DecimalPipe, NgClass } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, HostListener, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, of, switchMap } from 'rxjs';
import { ErpApiService } from './core/services/erp-api.service';
import { CreateProductRequest, PaymentMethod, Product, Sale, StockMovement } from './core/models/erp.models';

type Screen = 'pos' | 'inventory';
type InventoryAction = 'adjustment' | 'receipt';
type ConnectionState = 'checking' | 'connected' | 'disconnected';
type AuthView = 'login' | 'register' | 'home' | 'pos';
type DashboardAction = 'pos' | 'catalog' | 'inventory' | 'receipt' | 'adjustment' | 'kardex';
type DashboardIcon = 'sales' | 'products' | 'stock' | 'receipt' | 'adjustment' | 'history';
type DashboardCategory = 'Todos' | 'Ventas' | 'Inventario';
interface CartLine {
  product: Product;
  quantity: number;
}
interface DashboardOption {
  number: string;
  title: string;
  description: string;
  action: DashboardAction;
  icon: DashboardIcon;
  category: Exclude<DashboardCategory, 'Todos'>;
  art: string;
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CurrencyPipe, DatePipe, DecimalPipe, FormsModule, NgClass],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss'
})
export class AppComponent {
  private readonly api = inject(ErpApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly searchTerms = new Subject<string>();

  readonly screen = signal<Screen>('pos');
  readonly authView = signal<AuthView>('login');
  readonly authNotice = signal('');
  readonly showPassword = signal(false);
  readonly rememberEmail = signal(false);
  readonly capsLockOn = signal(false);
  readonly connectionState = signal<ConnectionState>('checking');
  readonly inventoryAction = signal<InventoryAction>('adjustment');
  readonly dashboardCategory = signal<DashboardCategory>('Todos');
  readonly dashboardCategories: DashboardCategory[] = ['Todos', 'Ventas', 'Inventario'];
  readonly dashboardOptions: DashboardOption[] = [
    { number: '01', title: 'Punto de venta', description: 'Busca productos, arma el pedido y cobra en mostrador.', action: 'pos', icon: 'sales', category: 'Ventas', art: 'dashboard-cart.png' },
    { number: '02', title: 'Catálogo', description: 'Consulta productos y encuentra artículos rápidamente.', action: 'catalog', icon: 'products', category: 'Ventas', art: 'dashboard-toolbox.png' },
    { number: '03', title: 'Inventario', description: 'Revisa existencias y registra movimientos de almacén.', action: 'inventory', icon: 'stock', category: 'Inventario', art: 'dashboard-inventory.png' },
    { number: '04', title: 'Recibir compra', description: 'Ingresa mercancía con conversión a unidad base.', action: 'receipt', icon: 'receipt', category: 'Inventario', art: 'dashboard-receipt.png' },
    { number: '05', title: 'Ajuste de stock', description: 'Registra diferencias de conteo con su motivo.', action: 'adjustment', icon: 'adjustment', category: 'Inventario', art: 'dashboard-security.png' },
    { number: '06', title: 'Kardex', description: 'Consulta el historial de entradas y salidas.', action: 'kardex', icon: 'history', category: 'Inventario', art: 'dashboard-kardex.png' }
  ];
  readonly visibleDashboardOptions = computed(() => {
    const category = this.dashboardCategory();
    return category === 'Todos'
      ? this.dashboardOptions
      : this.dashboardOptions.filter(option => option.category === category);
  });
  readonly showProductForm = signal(false);
  readonly products = signal<Product[]>([]);
  readonly cart = signal<CartLine[]>([]);
  readonly movements = signal<StockMovement[]>([]);
  readonly query = signal('');
  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly message = signal('');
  readonly error = signal('');
  readonly paymentMethod = signal<PaymentMethod>('Efectivo');
  readonly cashReceived = signal<number | null>(null);
  readonly selectedProductId = signal('');
  readonly adjustmentQuantity = signal<number | null>(null);
  readonly adjustmentCost = signal<number | null>(null);
  readonly adjustmentReason = signal('');
  readonly purchaseQuantity = signal<number | null>(null);
  readonly purchaseUnitCost = signal<number | null>(null);
  readonly purchaseReference = signal('');
  readonly categories = [
    'Plomería', 'Electricidad', 'Tornillería', 'Pinturas', 'Herramienta Manual',
    'Herramienta Eléctrica', 'Construcción', 'Iluminación', 'Otros'
  ];
  readonly newProduct: CreateProductRequest = {
    sku: '',
    barcode: '',
    supplierCode: '',
    name: '',
    category: 'Tornillería',
    brand: '',
    location: '',
    baseUnit: 'pieza',
    purchaseUnit: 'pieza',
    purchaseConversion: 1,
    minimumStock: 0,
    maximumStock: 100,
    taxRate: 0.16,
    retailPrice: 0,
    wholesalePrice: 0,
    wholesaleThreshold: 0
  };
  readonly today = new Date();

  readonly cashier = 'Caja 1';
  readonly paymentMethods: PaymentMethod[] = ['Efectivo', 'Tarjeta', 'Transferencia'];
  loginEmail = '';
  loginPassword = '';
  registrationName = '';
  registrationEmail = '';
  registrationPassword = '';
  registrationPasswordConfirmation = '';

  constructor() {
    this.searchTerms.pipe(
      debounceTime(120),
      switchMap(term => {
        this.loading.set(true);
        this.error.set('');
        return this.api.getProducts(term).pipe(
          catchError(error => {
            this.showError(error);
            return of(null);
          })
        );
      }),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(result => {
      if (result) {
        this.products.set(result.items);
        this.connectionState.set('connected');
      }
      this.loading.set(false);
    });

    const rememberedEmail = localStorage.getItem('tlapaleria.login.email');
    if (rememberedEmail) {
      this.loginEmail = rememberedEmail;
      this.rememberEmail.set(true);
    }

  }

  get subtotal(): number {
    return this.cart().reduce(
      (sum, line) => sum + this.roundMoney(this.priceFor(line) * line.quantity),
      0
    );
  }

  get tax(): number {
    return this.cart().reduce(
      (sum, line) => sum + this.roundMoney(
        this.roundMoney(this.priceFor(line) * line.quantity) * line.product.taxRate
      ),
      0
    );
  }

  get total(): number {
    return this.subtotal + this.tax;
  }

  @HostListener('window:keydown', ['$event'])
  onGlobalKeydown(event: KeyboardEvent): void {
    if (event.key === 'F2') {
      event.preventDefault();
      document.getElementById('product-search')?.focus();
    }
    if (event.key === 'F12' && this.screen() === 'pos') {
      event.preventDefault();
      this.submitSale();
    }
  }

  onSearchInput(value: string): void {
    this.query.set(value);
    this.searchTerms.next(value.trim());
  }

  retryConnection(): void {
    this.connectionState.set('checking');
    this.error.set('');
    this.searchTerms.next(this.query().trim());
  }

  openAuthView(view: 'login' | 'register'): void {
    this.authNotice.set('');
    this.showPassword.set(false);
    this.authView.set(view);
  }

  submitLogin(): void {
    if (this.rememberEmail()) {
      localStorage.setItem('tlapaleria.login.email', this.loginEmail.trim());
    } else {
      localStorage.removeItem('tlapaleria.login.email');
    }
    this.authNotice.set('El inicio de sesión aún no está conectado al servidor.');
  }

  updateCapsLock(event: KeyboardEvent): void {
    this.capsLockOn.set(event.getModifierState('CapsLock'));
  }

  submitRegistration(): void {
    if (this.registrationPassword !== this.registrationPasswordConfirmation) {
      this.authNotice.set('Las contraseñas no coinciden.');
      return;
    }
    this.authNotice.set('El registro aún no está conectado. Solicita una cuenta al administrador.');
  }

  enterDemo(): void {
    this.authNotice.set('');
    this.authView.set('home');
  }

  openModule(action: DashboardAction): void {
    this.message.set('');
    this.error.set('');
    const destination: Screen = action === 'pos' || action === 'catalog' ? 'pos' : 'inventory';

    this.inventoryAction.set(action === 'receipt' ? 'receipt' : 'adjustment');
    this.showProductForm.set(false);
    this.authView.set('pos');
    this.changeScreen(destination);

    if (destination === 'pos') {
      this.retryConnection();
      if (action === 'catalog') {
        window.setTimeout(() => document.getElementById('product-search')?.focus(), 0);
      }
    } else if (action === 'kardex') {
      window.setTimeout(() => document.getElementById('movement-history')?.scrollIntoView({ behavior: 'smooth' }), 0);
    }
  }

  backToDashboard(): void {
    this.message.set('');
    this.error.set('');
    this.authView.set('home');
  }

  exitDemo(): void {
    this.authNotice.set('');
    this.authView.set('login');
  }

  quickAdd(event: Event): void {
    event.preventDefault();
    const term = this.query().trim().toLocaleLowerCase();
    if (!term) return;
    this.api.getProducts(term).subscribe({
      next: result => {
        this.connectionState.set('connected');
        const exactMatch = result.items.find(product =>
          product.sku.toLocaleLowerCase() === term || product.barcode?.toLocaleLowerCase() === term);
        const product = exactMatch ?? (result.items.length === 1 ? result.items[0] : undefined);
        if (product) this.addProduct(product);
        else this.error.set('No se identificó un SKU o código de barras único.');
      },
      error: error => this.showError(error)
    });
  }

  createProduct(): void {
    this.submitting.set(true);
    this.error.set('');
    this.api.createProduct(this.newProduct).subscribe({
      next: product => {
        this.connectionState.set('connected');
        this.products.update(items => [...items, product]);
        this.showProductForm.set(false);
        this.message.set(`Producto ${product.sku} creado. Registra su existencia desde Inventario.`);
        this.newProduct.sku = '';
        this.newProduct.barcode = '';
        this.newProduct.supplierCode = '';
        this.newProduct.name = '';
        this.submitting.set(false);
        this.query.set('');
        this.searchTerms.next('');
      },
      error: error => {
        this.showError(error);
        this.submitting.set(false);
      }
    });
  }

  addProduct(product: Product): void {
    this.message.set('');
    this.error.set('');
    const current = this.cart().find(line => line.product.id === product.id);
    const nextQuantity = (current?.quantity ?? 0) + (current ? 1 : Math.min(1, product.stock));
    if (nextQuantity > product.stock) {
      this.error.set(`Existencia insuficiente de ${product.name}.`);
      return;
    }

    this.cart.update(lines => current
      ? lines.map(line => line.product.id === product.id ? { ...line, quantity: nextQuantity } : line)
      : [...lines, { product, quantity: 1 }]);
  }

  setQuantity(productId: string, quantity: number): void {
    const line = this.cart().find(item => item.product.id === productId);
    if (!line) return;
    if (!Number.isFinite(quantity) || quantity <= 0) {
      this.removeProduct(productId);
      return;
    }
    if (quantity > line.product.stock) {
      this.error.set(`Existencia insuficiente de ${line.product.name}.`);
      return;
    }
    this.error.set('');
    this.cart.update(lines => lines.map(item =>
      item.product.id === productId ? { ...item, quantity } : item));
  }

  removeProduct(productId: string): void {
    this.cart.update(lines => lines.filter(item => item.product.id !== productId));
  }

  changeScreen(screen: Screen): void {
    this.screen.set(screen);
    this.message.set('');
    this.error.set('');
    if (screen === 'inventory') {
      this.query.set('');
      this.searchTerms.next('');
      this.loadMovements();
    }
  }

  submitSale(): void {
    if (this.submitting() || this.cart().length === 0) return;
    if (this.paymentMethod() === 'Efectivo' && (this.cashReceived() ?? 0) < this.total) {
      this.error.set('El efectivo recibido debe cubrir el total de la venta.');
      return;
    }

    this.submitting.set(true);
    this.error.set('');
    this.message.set('');
    this.api.createSale({
      paymentMethod: this.paymentMethod(),
      cashReceived: this.paymentMethod() === 'Efectivo' ? this.cashReceived() : null,
      cashier: this.cashier,
      items: this.cart().map(line => ({ productId: line.product.id, quantity: line.quantity }))
    }).subscribe({
      next: (sale: Sale) => {
        this.connectionState.set('connected');
        this.message.set(`Venta ${sale.folio} registrada. Cambio: ${sale.change.toFixed(2)}.`);
        this.cart.set([]);
        this.cashReceived.set(null);
        this.submitting.set(false);
        this.searchTerms.next(this.query().trim());
      },
      error: error => {
        this.showError(error);
        this.submitting.set(false);
        this.searchTerms.next(this.query().trim());
      }
    });
  }

  submitAdjustment(): void {
    const quantity = this.adjustmentQuantity();
    const reason = this.adjustmentReason().trim();
    if (!this.selectedProductId() || quantity === null || quantity === 0 || !reason) {
      this.error.set('Selecciona un producto e indica cantidad y motivo del ajuste.');
      return;
    }

    this.submitting.set(true);
    this.error.set('');
    this.api.adjustStock({
      productId: this.selectedProductId(),
      quantity,
      unitCost: quantity > 0 ? this.adjustmentCost() : null,
      reason,
      user: this.cashier
    }).subscribe({
      next: movement => {
        this.connectionState.set('connected');
        this.message.set(`Ajuste aplicado. Existencia actual: ${movement.newStock}.`);
        this.adjustmentQuantity.set(null);
        this.adjustmentCost.set(null);
        this.adjustmentReason.set('');
        this.submitting.set(false);
        this.loadMovements();
        this.searchTerms.next(this.query().trim());
      },
      error: error => {
        this.showError(error);
        this.submitting.set(false);
      }
    });
  }

  submitReceipt(): void {
    const quantity = this.purchaseQuantity();
    const cost = this.purchaseUnitCost();
    const reference = this.purchaseReference().trim();
    if (!this.selectedProductId() || quantity === null || quantity <= 0 || cost === null || cost < 0 || !reference) {
      this.error.set('Selecciona un producto e indica cantidad, costo y referencia de compra.');
      return;
    }

    this.submitting.set(true);
    this.error.set('');
    this.api.receivePurchase({
      productId: this.selectedProductId(),
      purchaseQuantity: quantity,
      purchaseUnitCost: cost,
      reference,
      user: this.cashier
    }).subscribe({
      next: movement => {
        this.connectionState.set('connected');
        this.message.set(`Entrada registrada: ${movement.quantity} ${this.selectedProduct()?.baseUnit ?? ''} al inventario.`);
        this.purchaseQuantity.set(null);
        this.purchaseUnitCost.set(null);
        this.purchaseReference.set('');
        this.submitting.set(false);
        this.loadMovements();
        this.searchTerms.next(this.query().trim());
      },
      error: error => {
        this.showError(error);
        this.submitting.set(false);
      }
    });
  }

  selectedProduct(): Product | undefined {
    return this.products().find(product => product.id === this.selectedProductId());
  }

  priceFor(line: CartLine): number {
    const threshold = line.product.wholesaleThreshold;
    return threshold > 0 && line.quantity >= threshold
      ? line.product.wholesalePrice
      : line.product.retailPrice;
  }

  private roundMoney(value: number): number {
    return Math.round((value + Number.EPSILON) * 100) / 100;
  }

  loadMovements(): void {
    this.loading.set(true);
    this.api.getMovements().subscribe({
      next: result => {
        this.connectionState.set('connected');
        this.movements.set(result.items);
        this.loading.set(false);
      },
      error: error => {
        this.showError(error);
        this.loading.set(false);
      }
    });
  }

  private showError(error: unknown): void {
    const response = error as HttpErrorResponse;
    if (!response || response.status === 0 || response.status >= 500) {
      this.connectionState.set('disconnected');
    }
    const detail = response?.error?.detail;
    this.error.set(detail || 'No fue posible completar la operación. Verifica la conexión con el servidor.');
  }
}
