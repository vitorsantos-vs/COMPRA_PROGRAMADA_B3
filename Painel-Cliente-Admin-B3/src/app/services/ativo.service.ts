import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class AtivoService {
  // Ajuste a porta se a sua API estiver em outra (ex: 7115)
  private apiUrl = 'https://localhost:7115/api/Admin';

  constructor(private http: HttpClient) { }

  // 1. Busca os ativos REAIS da B3 para o Dropdown
  getAtivosDisponiveis(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/ativos-disponiveis`);
  }

  // 2. Aciona o botão de sincronização com o arquivo TXT
  sincronizarAtivosB3(): Observable<any> {
    return this.http.post(`${this.apiUrl}/sincronizar-ativos-b3`, {});
  }
}