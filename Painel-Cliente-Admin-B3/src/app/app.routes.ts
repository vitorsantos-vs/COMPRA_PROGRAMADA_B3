import { Routes } from '@angular/router';
import { Login } from './login/login'; 
import { Admin } from './admin/admin';
import { Cliente } from './cliente/cliente';

export const routes: Routes = [
  // Quando entrar sem digitar nada, vai direto pro login
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  
  // Nossas 3 telas
  { path: 'login', component: Login },
  { path: 'admin', component: Admin },
  { path: 'cliente', component: Cliente }
];