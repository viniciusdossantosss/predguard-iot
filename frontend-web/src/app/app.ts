import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { Api } from './api';
import { CaixaAgente } from './caixa-agente/caixa-agente';
import { CartaoSensor } from './cartao-sensor/cartao-sensor';
import { GraficoSaude } from './grafico-saude/grafico-saude';
import { IndiceSaude } from './indice-saude/indice-saude';
import { ListaAlarmes } from './lista-alarmes/lista-alarmes';
import { EstadoDoPainel, Sensor } from './modelos';

@Component({
  imports: [DatePipe, IndiceSaude, CartaoSensor, GraficoSaude, ListaAlarmes, CaixaAgente],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly api = inject(Api);

  // 1. Conexao com o C#: verificando, conectada ou sem-conexao
  protected readonly conexao = signal('verificando');

  // 2. Tudo o que o C# mandou na ultima resposta. Vazio (null) ate a primeira chegar
  protected readonly estado = signal<EstadoDoPainel | null>(null);

  // 3. Pedido em andamento e mensagem de erro do agente
  protected readonly ocupado = signal(false);
  protected readonly investigando = signal(false);
  protected readonly erroDoAgente = signal('');

  // 4. computed: a lista e refeita sozinha quando o estado muda
  protected readonly sensores = computed(() => {
    const lista: Sensor[] = [];
    const estado = this.estado();
    if (estado === null || estado.janelaAtual === null) {
      return lista;
    }

    // "normal" e a media de fevereiro, medida na Pergunta 4 do notebook 01
    const janela = estado.janelaAtual;
    lista.push({
      nome: 'Tempo trabalhando',
      codigo: 'DV_eletric',
      unidade: '%',
      casasDecimais: '1.0-0',
      normal: 6,
      valor: janela.dvEletric * 100,
    });
    lista.push({
      nome: 'Corrente do motor',
      codigo: 'Motor_current',
      unidade: 'A',
      casasDecimais: '1.2-2',
      normal: 1.25,
      valor: janela.motorCurrent,
    });
    lista.push({
      nome: 'Temperatura do óleo',
      codigo: 'Oil_temperature',
      unidade: '°C',
      casasDecimais: '1.1-1',
      normal: 56.31,
      valor: janela.oilTemperature,
    });
    lista.push({
      nome: 'Pressão do reservatório',
      codigo: 'Reservoirs',
      unidade: 'bar',
      casasDecimais: '1.2-2',
      normal: 8.96,
      valor: janela.reservoirs,
    });
    return lista;
  });

  ngOnInit(): void {
    this.carregar();
  }

  // 5. O que cada botao faz
  protected carregar(): void {
    this.conexao.set('verificando');
    this.pedir(this.api.lerPainel());
  }

  protected avancar(): void {
    this.pedir(this.api.avancarLeitura());
  }

  protected recomecar(): void {
    this.pedir(this.api.recomecar());
  }

  protected reconhecer(alarmeId: number): void {
    this.pedir(this.api.reconhecerAlarme(alarmeId));
  }

  protected investigar(alarmeId: number, observacao: string): void {
    if (this.ocupado()) {
      return;
    }
    this.investigando.set(true);
    this.pedir(this.api.investigarAlarme(alarmeId, observacao));
  }

  protected decidir(investigacaoId: number, aprovada: boolean): void {
    this.pedir(this.api.decidirRascunho(investigacaoId, aprovada));
  }

  // 6. Todo pedido passa por aqui: um de cada vez, e a resposta redesenha a tela
  private pedir(pedido: Observable<EstadoDoPainel>): void {
    if (this.ocupado()) {
      return;
    }
    this.ocupado.set(true);
    this.erroDoAgente.set('');

    pedido.subscribe({
      next: (estado) => {
        this.estado.set(estado);
        this.conexao.set('conectada');
        this.terminarPedido();
      },
      error: (erro: HttpErrorResponse) => {
        this.explicarErro(erro);
        this.terminarPedido();
      },
    });
  }

  private terminarPedido(): void {
    this.ocupado.set(false);
    this.investigando.set(false);
  }

  private explicarErro(erro: HttpErrorResponse): void {
    if (erro.status === 429) {
      this.erroDoAgente.set(
        'Muitas investigações em pouco tempo. Espere 1 minuto e tente de novo.',
      );
      return;
    }

    // Quando o C# sabe o motivo, ele manda no campo "erro"
    if (erro.error !== null && erro.error.erro !== undefined) {
      this.erroDoAgente.set(erro.error.erro);
      return;
    }

    this.conexao.set('sem-conexao');
  }
}
