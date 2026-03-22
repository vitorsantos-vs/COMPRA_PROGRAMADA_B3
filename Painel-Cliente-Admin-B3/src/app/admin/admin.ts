import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { CestaService, CestaRecomendacao, ItemCesta } from '../services/cesta';
import { AtivoService } from '../services/ativo'; 

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './admin.html',
  styleUrl: './admin.css',
})
export class Admin implements OnInit {
  cestaAtual: CestaRecomendacao | null = null;
  carregando = false;
  isDarkMode = false;
  moduloAtivo = 'Config. Cesta';
  subModuloCesta = 'Padrão';
  
  listaAtivos: any[] = [];
  listaHistorico: any[] = [];
  clientesPersonalizados: any[] = [];
  listaTodosClientes: any[] = [];

  nomeEstrategia: string = '';
  // Inicializado cravado com 5 posições vazias
  novosItens: ItemCesta[] = [
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 },
    { ticker: '', percentual: 20 }
  ];
  
  showModalVip = false;
  clienteVipSelecionado: any = null;
  itensCestaVip: ItemCesta[] = [];

  constructor(
    private cestaService: CestaService, 
    private ativoService: AtivoService,
    private http: HttpClient,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.buscarCestaDaB3();
    this.carregarAtivosB3();
  }

  fazerLogout(): void {
    this.router.navigate(['/login']);
  }

  mudarModulo(nome: string): void {
    this.moduloAtivo = nome;
    if (nome === 'Relatórios') this.carregarHistorico();
    if (nome === 'Clientes') this.carregarTodosClientes();
  }

  mudarSubModulo(nome: string): void {
    this.subModuloCesta = nome;
    if (nome === 'Personalizada') this.carregarClientesPersonalizados();
  }

  toggleDarkMode(): void {
    this.isDarkMode = !this.isDarkMode;
    if (this.isDarkMode) document.body.classList.add('dark-theme');
    else document.body.classList.remove('dark-theme');
  }

  executarMotorManual(): void {
    if (confirm("Deseja realmente disparar o motor agora? Isso gerará ordens reais na B3.")) {
      this.carregando = true;
      this.cestaService.forcarExecucaoMotor().subscribe({
        next: (res: any) => {
          alert(res.mensagem || "Motor B3 executado com sucesso!");
          this.carregando = false;
          if (this.moduloAtivo === 'Relatórios') this.carregarHistorico();
          if (this.subModuloCesta === 'Padrão') this.buscarCestaDaB3();
        },
        error: (err: any) => {
          alert("Erro no Motor: " + (err.error?.Erro || err.message));
          this.carregando = false;
        }
      });
    }
  }

  sincronizarBaseB3(): void {
    if (confirm("Deseja atualizar a base de ativos com o arquivo oficial da B3?")) {
      this.carregando = true;
      this.ativoService.sincronizarAtivosB3().subscribe({
        next: (res: any) => {
          alert(res.Mensagem || 'Sincronização concluída!');
          this.carregarAtivosB3();
          this.carregando = false;
        },
        error: (err: any) => { alert("Erro ao sincronizar: " + err.message); this.carregando = false; }
      });
    }
  }

  carregarAtivosB3(): void { this.ativoService.getAtivosDisponiveis().subscribe({ next: (res: any[]) => this.listaAtivos = res }); }
  carregarClientesPersonalizados(): void { this.cestaService.obterClientesPersonalizados().subscribe({ next: (res: any[]) => this.clientesPersonalizados = res }); }
  buscarCestaDaB3(): void { this.cestaService.obterCestaAtual().subscribe({ next: (dados: any) => this.cestaAtual = dados }); }
  carregarHistorico(): void { this.cestaService.obterHistorico().subscribe({ next: (dados: any) => this.listaHistorico = dados }); }
  carregarTodosClientes(): void { this.http.get<any[]>('https://localhost:7115/api/Admin/clientes-ativos-geral').subscribe({ next: (res) => this.listaTodosClientes = res }); }

  calcularTotal(): number { return this.novosItens.reduce((sum, item) => sum + (item.percentual || 0), 0); }
  temAtivoVazioPadrao(): boolean { return this.novosItens.some(i => !i.ticker || i.ticker.trim() === ''); }

  salvarNovaCesta(): void {
    if (this.calcularTotal() !== 100) { alert('A soma dos pesos deve ser exatamente 100%'); return; }
    if (this.temAtivoVazioPadrao()) { alert('Preencha os 5 ativos'); return; }

    this.cestaService.atualizarCesta({ nome: this.nomeEstrategia, itens: this.novosItens }).subscribe({
      next: () => { alert('Cesta Padrão Ativada com sucesso!'); this.buscarCestaDaB3(); }
    });
  }

  abrirModalVip(cliente: any): void {
    this.clienteVipSelecionado = cliente;
    this.cestaService.obterCestaPersonalizada(cliente.id).subscribe({
      next: (itensSalvos) => {
        this.itensCestaVip = (itensSalvos && itensSalvos.length > 0) ? itensSalvos.map(i => ({ ticker: i.ticker, percentual: i.percentual })) : 
          [{ ticker: '', percentual: 20 }, { ticker: '', percentual: 20 }, { ticker: '', percentual: 20 }, { ticker: '', percentual: 20 }, { ticker: '', percentual: 20 }];
        this.cestaAtual = { cestaId: 0, nome: `VIP - ${cliente.nome}`, dataCriacao: new Date().toISOString(), itens: this.itensCestaVip.map(i => ({ ticker: i.ticker, percentual: i.percentual / 100 })) };
        this.showModalVip = true;
      }
    });
  }
  
  fecharModalVip(): void { this.showModalVip = false; this.clienteVipSelecionado = null; }
  adicionarAtivoVip(): void { this.itensCestaVip.push({ ticker: '', percentual: 0 }); }
  removerAtivoVip(index: number): void { if (this.itensCestaVip.length > 1) this.itensCestaVip.splice(index, 1); }
  calcularTotalVip(): number { return this.itensCestaVip.reduce((sum, item) => sum + (item.percentual || 0), 0); }
  temPesoAbaixoMinimoVip(): boolean { return this.itensCestaVip.some(item => (item.percentual || 0) < 5); }
  temAtivoVazioVip(): boolean { return this.itensCestaVip.some(item => !item.ticker || item.ticker.trim() === ''); }

  salvarCestaVip(): void {
    if (this.calcularTotalVip() !== 100) return;
    if (this.itensCestaVip.length < 5) return;
    if (this.temPesoAbaixoMinimoVip()) return;
    if (this.temAtivoVazioVip()) return;

    this.carregando = true;
    this.cestaService.salvarCestaPersonalizada(this.clienteVipSelecionado.id, this.itensCestaVip).subscribe({
      next: (res: any) => {
        alert(res.Mensagem || 'Cesta VIP salva com sucesso!');
        this.fecharModalVip(); this.carregando = false;
      },
      error: (err: any) => { alert("Erro ao salvar: " + err.message); this.carregando = false; }
    });
  }
}