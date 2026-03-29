import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';

@Component({
  selector: 'app-cliente',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './cliente.html',
  styleUrl: './cliente.css',
})
export class Cliente implements OnInit {
  isDarkMode = false;
  carregando = true;
  
  abaAtual: 'CARTEIRA' | 'VIP' | 'EXTRATO' = 'CARTEIRA';

  dadosCarteira: any = null;
  
  // --- VARIÁVEIS FINANCEIRAS NOVAS ---
  patrimonioTotal: number = 0; // Valor original que ele investiu
  valorAtualTotal: number = 0; // Valor a mercado hoje
  lucroPrejuizoTotal: number = 0;
  rentabilidadePercentual: number = 0;

  extratoHistorico: any[] = [];
  listaAtivos: any[] = []; 

  itensCestaVip: any[] = [
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 }
  ];

  constructor(private http: HttpClient, private router: Router) {}

  ngOnInit(): void {
    this.isDarkMode = document.body.classList.contains('dark-theme');
    
    const clienteId = localStorage.getItem('clienteLogadoId');
    if (!clienteId) {
      this.fazerLogout();
      return;
    }

    this.carregarDashboard(clienteId);
    this.carregarExtrato(clienteId);
    this.carregarAtivosB3(); 
  }

  toggleDarkMode(): void {
    this.isDarkMode = !this.isDarkMode;
    if (this.isDarkMode) document.body.classList.add('dark-theme');
    else document.body.classList.remove('dark-theme');
  }

  fazerLogout(): void {
    localStorage.removeItem('clienteLogadoId');
    this.router.navigate(['/login']);
  }

  carregarAtivosB3(): void {
    this.http.get<any[]>('https://localhost:7115/api/Admin/ativos-disponiveis').subscribe({
      next: (res) => this.listaAtivos = res,
      error: () => console.error("Falha ao carregar ativos da B3")
    });
  }

  carregarDashboard(id: string): void {
    this.carregando = true;
    this.http.get(`https://localhost:7115/api/Cliente/${id}/carteira`).subscribe({
      next: (res: any) => {
        this.dadosCarteira = res;
        this.calcularPatrimonio(res.ativos || []);
        
        if (res.estrategia === 'PERSONALIZADA') {
           this.carregarMinhaCestaVip(id);
        } else {
           this.carregando = false;
        }
      },
      error: (err: any) => {
        alert("Erro ao carregar sua carteira. Tente logar novamente.");
        this.fazerLogout();
      }
    });
  }

  carregarExtrato(id: string): void {
    this.http.get(`https://localhost:7115/api/Cliente/${id}/extrato`).subscribe({
      next: (res: any) => { this.extratoHistorico = res || []; },
      error: () => { /* silencioso */ }
    });
  }

  calcularPatrimonio(ativos: any[]): void {
    // Calcula as métricas globais de rentabilidade
    this.patrimonioTotal = ativos.reduce((total, ativo) => total + (ativo.totalInvestido || ativo.TotalInvestido || 0), 0);
    this.valorAtualTotal = ativos.reduce((total, ativo) => total + (ativo.valorAtual || ativo.ValorAtual || 0), 0);
    
    this.lucroPrejuizoTotal = this.valorAtualTotal - this.patrimonioTotal;
    
    if (this.patrimonioTotal > 0) {
      this.rentabilidadePercentual = (this.lucroPrejuizoTotal / this.patrimonioTotal) * 100;
    } else {
      this.rentabilidadePercentual = 0;
    }
  }

  carregarMinhaCestaVip(id: string): void {
    this.http.get(`https://localhost:7115/api/Admin/cesta-vip/${id}`).subscribe({
      next: (res: any) => {
        if (res && res.length > 0) {
          this.itensCestaVip = res.map((i: any) => ({ ticker: i.ticker, percentual: i.percentual }));
        }
        this.carregando = false;
      },
      error: () => { this.carregando = false; }
    });
  }

  adicionarAtivoVip(): void { this.itensCestaVip.push({ ticker: '', percentual: 0 }); }
  removerAtivoVip(index: number): void { if (this.itensCestaVip.length > 1) this.itensCestaVip.splice(index, 1); }
  calcularTotalVip(): number { return this.itensCestaVip.reduce((sum, item) => sum + (item.percentual || 0), 0); }
  
  temPesoAbaixoMinimo(): boolean { return this.itensCestaVip.some(item => (item.percentual || 0) < 5); }
  temAtivoVazioVIP(): boolean { return this.itensCestaVip.some(item => !item.ticker || item.ticker.trim() === ''); }

  salvarMinhaCestaVIP(): void {
    if (this.calcularTotalVip() !== 100) return;
    if (this.itensCestaVip.length < 5) return;
    if (this.temPesoAbaixoMinimo()) return;
    if (this.temAtivoVazioVIP()) return;

    const clienteId = localStorage.getItem('clienteLogadoId');
    this.carregando = true;

    const payload = {
        clienteId: parseInt(clienteId!, 10),
        itens: this.itensCestaVip
    };

    this.http.post(`https://localhost:7115/api/Admin/salvar-cesta-vip`, payload).subscribe({
      next: (res: any) => {
        alert(res.Mensagem || "Sua Estratégia VIP foi atualizada! O Motor aplicará no próximo ciclo.");
        this.carregando = false;
      },
      error: (err: any) => {
        alert("Erro ao salvar sua cesta: " + (err.error?.Erro || err.message));
        this.carregando = false;
      }
    });
  }

  sairDoProduto(): void {
    if (confirm("Tem certeza que deseja cancelar sua assinatura do Motor de Compras? Suas ações atuais serão mantidas na sua custódia para você vender quando quiser.")) {
      const clienteId = localStorage.getItem('clienteLogadoId');
      this.carregando = true;
      this.http.post(`https://localhost:7115/api/Cliente/${clienteId}/saida`, {}).subscribe({
        next: (res: any) => {
          alert(res.mensagem || res.Mensagem || "Assinatura cancelada com sucesso.");
          this.carregarDashboard(clienteId!);
        },
        error: (err: any) => {
          alert("Erro ao tentar cancelar: " + (err.error?.erro || err.error?.Erro || err.message));
          this.carregando = false;
        }
      });
    }
  }

  rebalancearCarteira(): void {
    if (confirm("Deseja forçar o rebalanceamento automático da sua carteira para os percentuais da estratégia definida?")) {
      const clienteId = localStorage.getItem('clienteLogadoId');
      this.carregando = true;
      
      this.http.post(`https://localhost:7115/api/Motor/rebalancear/${clienteId}`, {}).subscribe({
        next: (res: any) => {
          alert(res.mensagem || res.Mensagem || "Rebalanceamento efetuado com sucesso!");
          this.carregarDashboard(clienteId!);
          this.carregarExtrato(clienteId!);
        },
        error: (err: any) => {
          alert("Erro no Rebalanceamento: " + (err.error?.erro || err.error?.Erro || err.message));
          this.carregando = false;
        }
      });
    }
  }

  venderAtivo(ativo: any): void {
    const qtdStr = prompt(`Quantas ações de ${ativo.ticker || ativo.Ticker} você deseja vender hoje? (Você possui ${ativo.quantidade || ativo.Quantidade} em custódia)`);
    
    if (qtdStr) {
      const quantidadeVenda = parseInt(qtdStr, 10);
      
      if (quantidadeVenda > 0 && quantidadeVenda <= (ativo.quantidade || ativo.Quantidade)) {
        const clienteId = localStorage.getItem('clienteLogadoId');
        this.carregando = true;
        
        this.http.post(`https://localhost:7115/api/Motor/vender`, {
           clienteId: parseInt(clienteId!, 10),
           ticker: ativo.ticker || ativo.Ticker,
           quantidade: quantidadeVenda
        }).subscribe({
          next: (res: any) => {
            alert(res.mensagem || res.Mensagem || "Venda executada na B3 com sucesso!");
            this.carregarDashboard(clienteId!);
            this.carregarExtrato(clienteId!);
          },
          error: (err: any) => {
             alert("Erro na Venda: " + (err.error?.erro || err.error?.Erro || err.message));
             this.carregando = false;
          }
        });
      } else {
        alert("Quantidade inválida. Operação cancelada.");
      }
    }
  }
}