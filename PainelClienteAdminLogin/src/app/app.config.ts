import { ApplicationConfig, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http'; // <-- Tem que importar o withInterceptors
import { routes } from './app.routes';
import { authInterceptor } from './interceptors/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    // Garante que o Angular use o Zone.js que importamos no main.ts
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes),
    
    // AQUI ESTÁ A CHAVE: Passando o Interceptor para o HttpClient
    provideHttpClient(withInterceptors([authInterceptor])) 
  ]
};