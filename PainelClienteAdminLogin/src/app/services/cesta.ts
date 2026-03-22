import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ItemCesta { ticker: string; percentual: number; }
export interface CestaRecomendacao { cestaId: number; nome: string; dataCriacao: string; itens: ItemCesta[]; }

@Injectable({ providedIn: 'root' })
export class CestaService {
  private apiUrl = 'https://localhost:7115/api/Admin';

  constructor(private http: HttpClient) {}

  obterCestaAtual(): Observable<CestaRecomendacao> {
    return this.http.get<CestaRecomendacao>(`${this.apiUrl}/obter-cesta-atual`);
  }

  atualizarCesta(dados: any): Observable<any> {
    return this.http.post(`${this.apiUrl}/atualizar-cesta`, dados);
  }

  forcarExecucaoMotor(): Observable<any> {
    return this.http.post<any>('https://localhost:7115/api/Admin/disparar-motor-v2', {});
  }

  obterHistorico(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/historico-ordens`);
  }

  obterClientesPersonalizados(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/clientes-personalizados`);
  }

  salvarCestaPersonalizada(clienteId: number, itens: any[]): Observable<any> {
    return this.http.post(`${this.apiUrl}/salvar-cesta-vip`, { 
      clienteId: clienteId, 
      itens: itens 
    });
  }

  // NOVO MÉTODO: Busca os itens da cesta VIP
  obterCestaPersonalizada(clienteId: number): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/cesta-vip/${clienteId}`);
  }
}