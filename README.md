# 📈 Motor de Compra Programada B3

![.NET](https://img.shields.io/badge/dotnet-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-DD0031?style=for-the-badge&logo=angular&logoColor=white)
![MySQL](https://img.shields.io/badge/MySQL-005C84?style=for-the-badge&logo=mysql&logoColor=white)
![Apache Kafka](https://img.shields.io/badge/Apache_Kafka-231F20?style=for-the-badge&logo=apache-kafka&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)

Este projeto é um ecossistema completo (Full-Stack) que simula o backoffice e o portal do investidor de uma corretora de valores. Ele automatiza a alocação de ativos na B3, faz a gestão de liquidez (troco), apura impostos e distribui dividendos, tudo orquestrado por uma arquitetura escalável e resiliente.

---

## 🏗️ Arquitetura e Componentes do Sistema

O sistema foi desenhado com foco em performance e autonomia (**Fire-and-Forget**), utilizando padrões de projeto corporativos e princípios SOLID.

### 1. Motor de Investimentos e Rebalanceamento
* **Lógica:** Calcula a quantidade exata de ações para manter a carteira alinhada à estratégia sem ultrapassar o aporte mensal.
* **Insight:** Matemática financeira aplicada para evitar compras fracionadas inválidas.

### 2. Gestão de Liquidez (Conta Corrente e Troco)
* **Lógica:** O saldo residual das compras é guardado em uma conta corrente interna e somado ao aporte do mês seguinte.
* **Insight:** Uso de `ON DUPLICATE KEY UPDATE` (Upsert) via Dapper para alta performance.

### 3. Módulo de Imposto de Renda (A Malha Fina)
* **Lógica:** Aplica as regras de Swing Trade da Receita Federal (15% de imposto sobre lucro acima de R$ 20k de vendas).
* **Insight:** Cálculo automático de Preço Médio e DARF.

### 4. Processamento de Proventos (Dividendos e JCP)
* **Lógica:** Distribuição automática de proventos com retenção na fonte para JCP.

### 5. Automação com Worker Service e Quartz.NET
* **Lógica:** Agendamento resiliente de rotinas de mercado (ex: compras e cotações).

### 6. Segurança (JWT)
* **Lógica:** Autenticação via JSON Web Token com Interceptor no Angular e proteção SHA-256 no banco.

---

## 🚀 Como Executar o Projeto Localmente

O projeto está 100% containerizado. Certifique-se de ter o **Docker** instalado.

1. **Clone o repositório:**
```bash
git clone https://github.com/vitorsantos-vs/COMPRA_PROGRAMADA_B3.git
cd COMPRA_PROGRAMADA_B3
```

2. **Suba a infraestrutura:**
```bash
docker-compose up -d --build
```

3. **Acesse os serviços:**
* **Portal Web:** http://localhost:4200
* **API Swagger:** http://localhost:7115/swagger

---

## 📊 Diagrama de Arquitetura

```mermaid
graph TD
    classDef data fill:#e1f5fe,stroke:#0277bd,stroke-width:2px;
    classDef logic fill:#e8f5e9,stroke:#2e7d32,stroke-width:2px;
    classDef front fill:#fff3e0,stroke:#ef6c00,stroke-width:2px;

    subgraph FrontEnd ["Portal Web Angular"]
        Angular(App Standalone angular)
    end

    subgraph BackEnd ["API .NET 8 (Container b3_motor_api)"]
        API(Controllers & Services)
        Dapper[Dapper ORM]
    end

    subgraph Automation ["Automação (Worker / Quartz)"]
        Worker[MotorBackgroundService]
    end

    subgraph DataInfra ["Banco de Dados (itau_mysql)"]
        MySQL[(MySQL Database)]
    end

    Angular -->|HTTP + JWT| API
    API --> Dapper
    Dapper <--> MySQL
    Worker <-->|Dapper| MySQL
    
    class Angular front;
    class API,Dapper,Worker logic;
    class MySQL data;
```

---

## 🧪 Guia de Testes (End-to-End)

1. **Cadastro:** Acesse o Portal e crie uma conta com seu aporte mensal.
2. **Rebalancear:** Clique no botão de rebalanceamento para simular as compras automáticas.
3. **Venda:** Realize uma venda acima de R$ 20.000,00.
4. **DARF:** Consulte o endpoint de Imposto de Renda no Swagger e veja o cálculo do imposto devido.

### Link do Projeto https://github.com/gcamarao/teste_itau_v2
