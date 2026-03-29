import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login implements OnInit {
  abaLogin: 'ENTRAR' | 'CADASTRAR' = 'ENTRAR';
  perfilSelecionado: 'GESTOR' | 'CLIENTE' = 'CLIENTE'; // Flag de segurança
  carregandoAuth = false;
  isDarkMode = false; // Controle da chave

  loginCpf = '';
  loginSenha = '';

  cadastroForm = {
    nome: '', cpf: '', email: '', senha: '', valorMensal: 0, tipoCesta: 'PADRAO'
  };

  constructor(private http: HttpClient, private router: Router) {}

  ngOnInit(): void {
    // Ao carregar a tela, verifica se o body já está escuro para manter o botão sincronizado
    this.isDarkMode = document.body.classList.contains('dark-theme');
  }

  // Função replicada exatamente do Admin
  toggleDarkMode(): void {
    this.isDarkMode = !this.isDarkMode;
    if (this.isDarkMode) {
      document.body.classList.add('dark-theme');
    } else {
      document.body.classList.remove('dark-theme');
    }
  }

  fazerLogin(): void {
    if (!this.loginCpf || !this.loginSenha) {
      alert("Preencha CPF e Senha."); return;
    }
    
    this.carregandoAuth = true;
    
    // Enviando o perfil selecionado para bater com a blindagem do C#
    const payload = {
      cpf: this.loginCpf,
      senha: this.loginSenha,
      perfil: this.perfilSelecionado
    };

    this.http.post('https://localhost:7115/api/Auth/login', payload).subscribe({
      next: (res: any) => {
        this.carregandoAuth = false;
        
        // --- A MÁGICA ACONTECE AQUI! GUARDA O CRACHÁ NO BOLSO ---
        const token = res.token || res.Token; 
        if (token) {
          localStorage.setItem('token', token);
        }
        // --------------------------------------------------------
        
        if (res.perfil === 'GESTOR' || res.Perfil === 'GESTOR') {
          this.router.navigate(['/admin']); 
        } else {
          localStorage.setItem('clienteLogadoId', res.clienteId || res.ClienteId);
          this.router.navigate(['/cliente']);
        }
      },
      error: (err: any) => {
        this.carregandoAuth = false;
        alert(err.error?.Erro || "Falha ao fazer login.");
      }
    });
  }

  fazerCadastro(): void {
    if (!this.cadastroForm.nome || !this.cadastroForm.cpf || !this.cadastroForm.senha) {
      alert("Preencha todos os campos obrigatórios."); return;
    }

    this.carregandoAuth = true;
    this.http.post('https://localhost:7115/api/Auth/cadastro-investidor', this.cadastroForm).subscribe({
      next: (res: any) => {
        this.carregandoAuth = false;
        alert(res.Mensagem || "Conta criada com sucesso! Faça login para acessar.");
        this.abaLogin = 'ENTRAR';
        this.loginCpf = this.cadastroForm.cpf;
        this.loginSenha = '';
      },
      error: (err: any) => {
        this.carregandoAuth = false;
        alert(err.error?.Erro || "Falha ao cadastrar.");
      }
    });
  }
}