import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { fakeAsync, tick } from '@angular/core/testing';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
  let httpTestingController: HttpTestingController;

  beforeEach(async () => {
    localStorage.removeItem('tlapaleria.login.email');
    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()]
    }).compileComponents();
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  it('shows the login view without making catalog requests', fakeAsync(() => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    tick(120);
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('Inicia sesión');
    expect(compiled.querySelector('input[type="email"]')).toBeTruthy();
    expect(compiled.textContent).toContain('Explorar la demostración');
    httpTestingController.verify();
  }));

  it('opens the registration view from the login screen', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    (fixture.nativeElement.querySelector('.auth-login-bottom button') as HTMLButtonElement).click();
    fixture.detectChanges();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('Solicita tu cuenta');
    expect(compiled.querySelector('input[autocomplete="new-password"]')).toBeTruthy();
    httpTestingController.verify();
  });

  it('remembers only the email when explicitly requested', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.componentInstance.loginEmail = 'cajero@ferreteria.com';
    fixture.componentInstance.loginPassword = 'not-persisted';
    fixture.componentInstance.rememberEmail.set(true);

    fixture.componentInstance.submitLogin();

    expect(localStorage.getItem('tlapaleria.login.email')).toBe('cajero@ferreteria.com');
    expect(localStorage.getItem('tlapaleria.login.password')).toBeNull();
    httpTestingController.verify();
  });

  it('opens the dashboard in demo mode and navigates to inventory', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.componentInstance.enterDemo();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('h1')?.textContent).toContain('Todo para tu ferretería');
    expect(fixture.nativeElement.querySelectorAll('.module-card').length).toBe(6);
    expect(fixture.nativeElement.querySelectorAll('.module-action-icon svg').length).toBe(6);
    expect(fixture.nativeElement.querySelectorAll('.workshop-particle').length).toBe(9);
    const cardImages = fixture.nativeElement.querySelectorAll('.module-art img') as NodeListOf<HTMLImageElement>;
    expect(Array.from(cardImages, image => image.getAttribute('src')))
      .toEqual([
        '/assets/dashboard-cart.png',
        '/assets/dashboard-toolbox.png',
        '/assets/dashboard-inventory.png',
        '/assets/dashboard-receipt.png',
        '/assets/dashboard-security.png',
        '/assets/dashboard-kardex.png'
      ]);
    (fixture.nativeElement.querySelector('[data-category="Inventario"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.module-card').length).toBe(4);
    (fixture.nativeElement.querySelector('[data-category="Todos"]') as HTMLButtonElement).click();
    fixture.detectChanges();

    (fixture.nativeElement.querySelector('[data-module="inventory"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    httpTestingController.expectOne(request => request.url.endsWith('/inventory/movements')).flush({
      items: [],
      page: 1,
      pageSize: 50,
      totalCount: 0
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Inventario');

    (fixture.nativeElement.querySelector('[aria-label="Inicio"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('h1')?.textContent).toContain('Todo para tu ferretería');
    httpTestingController.verify();
  });

  it('offers a retry after the catalog cannot connect', fakeAsync(() => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    fixture.componentInstance.enterDemo();
    fixture.detectChanges();
    fixture.componentInstance.openModule('pos');
    fixture.detectChanges();
    tick(120);
    httpTestingController.expectOne(request => request.url.endsWith('/products'))
      .error(new ProgressEvent('error'));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No fue posible conectar con el servidor');

    (fixture.nativeElement.querySelector('.connection-alert button') as HTMLButtonElement).click();
    tick(120);
    httpTestingController.expectOne(request => request.url.endsWith('/products')).flush({
      items: [],
      page: 1,
      pageSize: 50,
      totalCount: 0
    });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).not.toContain('No fue posible conectar con el servidor');
    expect(fixture.nativeElement.textContent).toContain('Sistema en línea');
    httpTestingController.verify();
  }));
});
