import { HttpInterceptorFn } from '@angular/common/http';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  // 1. Pega o crachá do bolso (localStorage)
  const token = localStorage.getItem('token');

  // 2. Se o crachá existir, carimba ele na requisição
  if (token) {
    req = req.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`
      }
    });
  }

  // 3. Deixa a requisição seguir viagem para a API
  return next(req);
};