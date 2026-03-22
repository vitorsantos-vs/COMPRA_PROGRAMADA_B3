DROP DATABASE IF EXISTS compra_programada_db;
CREATE DATABASE compra_programada_db;
USE compra_programada_db;

CREATE TABLE Clientes (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    Nome VARCHAR(200) NOT NULL,
    CPF VARCHAR(11) UNIQUE NOT NULL,
    Email VARCHAR(200) NOT NULL,
    ValorMensal DECIMAL(18,2) NOT NULL,
    Ativo BOOLEAN DEFAULT TRUE,
    DataAdesao DATETIME NOT NULL
);

CREATE TABLE ContasGraficas (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    ClienteId BIGINT NULL, 
    NumeroConta VARCHAR(20) UNIQUE NOT NULL,
    Tipo ENUM('MASTER', 'FILHOTE') NOT NULL,
    DataCriacao DATETIME NOT NULL,
    FOREIGN KEY (ClienteId) REFERENCES Clientes(Id)
);

CREATE TABLE Custodias (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    ContaGraficaId BIGINT NOT NULL,
    Ticker VARCHAR(10) NOT NULL,
    Quantidade INT NOT NULL,
    PrecoMedio DECIMAL(18,4) NOT NULL,
    DataUltimaAtualizacao DATETIME NOT NULL,
    FOREIGN KEY (ContaGraficaId) REFERENCES ContasGraficas(Id)
);

CREATE TABLE Cotacoes (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    DataPregao DATE NOT NULL,
    Ticker VARCHAR(10) NOT NULL,
    PrecoAbertura DECIMAL(18,4) NOT NULL,
    PrecoFechamento DECIMAL(18,4) NOT NULL,
    PrecoMaximo DECIMAL(18,4) NOT NULL,
    PrecoMinimo DECIMAL(18,4) NOT NULL
);

CREATE TABLE OrdensCompra (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    ContaMasterId BIGINT NOT NULL,
    Ticker VARCHAR(10) NOT NULL,
    Quantidade INT NOT NULL,
    PrecoUnitario DECIMAL(18,4) NOT NULL,
    TipoMercado ENUM('LOTE', 'FRACIONARIO') NOT NULL,
    DataExecucao DATETIME NOT NULL,
    FOREIGN KEY (ContaMasterId) REFERENCES ContasGraficas(Id)
);

CREATE TABLE Distribuicoes (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    OrdemCompraId BIGINT NOT NULL,
    CustodiaFilhoteId BIGINT NOT NULL,
    Ticker VARCHAR(10) NOT NULL,
    Quantidade INT NOT NULL,
    PrecoUnitario DECIMAL(18,4) NOT NULL,
    DataDistribuicao DATETIME NOT NULL,
    FOREIGN KEY (OrdemCompraId) REFERENCES OrdensCompra(Id),
    FOREIGN KEY (CustodiaFilhoteId) REFERENCES Custodias(Id)
);

CREATE TABLE EventosIR (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    ClienteId BIGINT NOT NULL,
    Tipo ENUM('DEDO_DURO', 'IR_VENDA') NOT NULL,
    ValorBase DECIMAL(18,2) NOT NULL,
    ValorIR DECIMAL(18,2) NOT NULL,
    PublicadoKafka BOOLEAN DEFAULT FALSE,
    DataEvento DATETIME NOT NULL,
    FOREIGN KEY (ClienteId) REFERENCES Clientes(Id)
);

CREATE TABLE CestasRecomendacao (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    Nome VARCHAR(100) NOT NULL,
    Ativa BOOLEAN NOT NULL,
    DataCriacao DATETIME NOT NULL,
    DataDesativacao DATETIME NULL
);

CREATE TABLE ItensCesta (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    CestaId BIGINT NOT NULL,
    Ticker VARCHAR(10) NOT NULL,
    Percentual DECIMAL(5,2) NOT NULL,
    FOREIGN KEY (CestaId) REFERENCES CestasRecomendacao(Id)
);

CREATE TABLE Rebalanceamentos (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    ClienteId BIGINT NOT NULL,
    Tipo ENUM('MUDANCA_CESTA', 'DESVIO') NOT NULL,
    TickerVendido VARCHAR(10) NOT NULL,
    TickerComprado VARCHAR(10) NOT NULL,
    ValorVenda DECIMAL(18,2) NOT NULL,
    DataRebalanceamento DATETIME NOT NULL,
    FOREIGN KEY (ClienteId) REFERENCES Clientes(Id)
);