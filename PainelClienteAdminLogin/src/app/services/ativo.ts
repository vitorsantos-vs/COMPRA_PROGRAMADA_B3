import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class AtivoService {
  private apiUrl = 'https://localhost:7115/api/Admin';

  constructor(private http: HttpClient) { }

  getAtivosDisponiveis(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/ativos-disponiveis`);
  }

  sincronizarAtivosB3(): Observable<any> {
    return this.http.post(`${this.apiUrl}/sincronizar-ativos-b3`, {});
  }
}