import { DecimalPipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';

@Component({
  imports: [DecimalPipe],
  selector: 'app-indice-saude',
  styleUrl: './indice-saude.css',
  templateUrl: './indice-saude.html',
})
export class IndiceSaude {
  // 100 = tipico, 50 = linha de alarme. Vazio (null) quando nao ha leitura
  readonly valor = input.required<number | null>();

  protected readonly abaixoDaLinha = computed(() => {
    const valor = this.valor();
    if (valor === null) {
      return false;
    }
    return valor < 50;
  });
}
