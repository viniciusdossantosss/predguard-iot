import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { Alarme, Investigacao } from '../modelos';

@Component({
  imports: [DatePipe],
  selector: 'app-caixa-agente',
  styleUrl: './caixa-agente.css',
  templateUrl: './caixa-agente.html',
})
export class CaixaAgente {
  // Alarme que pode ser investigado agora. Vazio (null) quando nao ha nenhum
  readonly alarme = input.required<Alarme | null>();

  // Ultima investigacao: o que o agente consultou e o rascunho que ele escreveu
  readonly investigacao = input.required<Investigacao | null>();

  readonly investigando = input.required<boolean>();
  readonly erro = input.required<string>();

  // A decisao e sempre de uma pessoa
  readonly investigar = output<{ alarmeId: number; observacao: string }>();
  readonly decidir = output<{ investigacaoId: number; aprovada: boolean }>();

  protected enviar(evento: Event, alarmeId: number, observacao: string): void {
    // Sem isto, o navegador recarregaria a pagina ao enviar o formulario
    evento.preventDefault();
    this.investigar.emit({ alarmeId: alarmeId, observacao: observacao });
  }

  protected responder(investigacaoId: number, aprovada: boolean): void {
    this.decidir.emit({ investigacaoId: investigacaoId, aprovada: aprovada });
  }
}
