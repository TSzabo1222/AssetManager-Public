import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../environments/environment';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: 'login', children: [] }])
      ]
    });

    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function loginAs(role: string): void {
    service.login({ email: 'user@example.com', password: 'secret123' }).subscribe();
    http.expectOne(`${environment.apiUrl}/Auth/login`).flush({
      token: 'jwt-token',
      fullName: 'Test User',
      email: 'user@example.com',
      role
    });
  }

  it('stores the token and the user after login', () => {
    loginAs('Admin');

    expect(service.getToken()).toBe('jwt-token');
    expect(service.isLoggedIn()).toBeTrue();
    expect(service.currentUser()?.fullName).toBe('Test User');
  });

  it('allows deleting only for Admin and Manager roles', () => {
    loginAs('Employee');
    expect(service.canDelete()).toBeFalse();

    loginAs('Manager');
    expect(service.canDelete()).toBeTrue();
  });

  it('clears the session on logout', () => {
    loginAs('Admin');

    service.logout();

    expect(service.getToken()).toBeNull();
    expect(service.isLoggedIn()).toBeFalse();
    expect(service.currentUser()).toBeNull();
  });
});
