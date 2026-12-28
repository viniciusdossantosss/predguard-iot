import { DatePipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { Alarme } from '../modelos';

@Component({
  imports: [DatePipe],
  selector: 'app-lista-alarmes',
  styleUrl: './lista-alarmes.css',
  templateUrl: './lista-alarmes.html',
})
export class ListaAlarmes {
  readonly alarmes = input.required<Alarme[]>();

  // Fim da ultima leitura. Se o alarme foi ate aqui, ele ainda esta ativo
  readonly agora = input<string>();

  // Avisa a tela principal qual alarme a pessoa reconheceu (envia o id)
  readonly reconhecer = output<number>();
}
