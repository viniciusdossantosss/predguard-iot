import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, input, signal } from '@angular/core';
import { Alarme, Janela } from '../modelos';

// x e y vao de 0 a 100, como porcentagem da largura e da altura do desenho
interface Ponto {
  x: number;
  y: number;
  janela: Janela;
}

interface Marca {
  x: number;
  texto: string;
}

@Component({
  imports: [DatePipe, DecimalPipe],
  selector: 'app-grafico-saude',
  styleUrl: './grafico-saude.css',
  templateUrl: './grafico-saude.html',
})
export class GraficoSaude {
  readonly historico = input.required<Janela[]>();
  readonly alarmes = input.required<Alarme[]>();
  readonly inicio = input.required<string>();
  readonly fim = input.required<string>();
  readonly falhaRegistradaEm = input.required<string | null>();

  // Leitura que esta embaixo do mouse ou do dedo
  protected readonly escolhido = signal<Ponto | null>(null);

  // 1. Cada leitura calculada vira um ponto, na hora em que ela termina
  protected readonly pontos = computed(() => {
    const lista: Ponto[] = [];
    for (const janela of this.historico()) {
      if (janela.indiceSaude !== null) {
        const x = this.calcularX(janela.fim);
        const y = 100 - janela.indiceSaude;
        lista.push({ x: x, y: y, janela: janela });
      }
    }
    return lista;
  });

  // 2. A linha: M leva a caneta ate o ponto e L desenha ate ele.
  // Se faltou leitura no meio, a caneta levanta e a linha fica com um buraco
  protected readonly linha = computed(() => {
    let desenho = '';
    let fimAnterior = '';
    for (const ponto of this.pontos()) {
      let comando = 'M';
      if (ponto.janela.dataHora === fimAnterior) {
        comando = 'L';
      }
      desenho = desenho + comando + ponto.x + ' ' + ponto.y + ' ';
      fimAnterior = ponto.janela.fim;
    }
    return desenho;
  });

  protected readonly ultimo = computed(() => {
    const pontos = this.pontos();
    if (pontos.length === 0) {
      return null;
    }
    return pontos[pontos.length - 1];
  });

  // 3. Horas embaixo do grafico, de 6 em 6. A meia-noite mostra o dia
  protected readonly horas = computed(() => {
    const lista: Marca[] = [];
    const hora = new Date(this.inicio());
    const fim = new Date(this.fim());
    hora.setMinutes(0);

    while (hora <= fim) {
      if (hora > new Date(this.inicio()) && hora.getHours() % 6 === 0) {
        let texto = hora.getHours() + 'h';
        if (hora.getHours() === 0) {
          texto = hora.toLocaleDateString('pt-BR', { day: '2-digit', month: '2-digit' });
        }
        lista.push({ x: this.calcularX(hora.toString()), texto: texto });
      }
      hora.setHours(hora.getHours() + 1);
    }
    return lista;
  });

  // 4. Quando o alarme da IA tocou e quando a falha foi registrada
  protected readonly alarmeDaIa = computed(() => {
    let marca: Marca | null = null;
    for (const alarme of this.alarmes()) {
      if (alarme.tipo === 'Modelo de IA') {
        marca = { x: this.calcularX(alarme.inicio), texto: alarme.inicio };
      }
    }
    return marca;
  });

  protected readonly falha = computed(() => {
    const inicioDaFalha = this.falhaRegistradaEm();
    if (inicioDaFalha === null) {
      return null;
    }
    const marca: Marca = { x: this.calcularX(inicioDaFalha), texto: inicioDaFalha };
    return marca;
  });

  // 5. Achar a leitura mais perto do mouse
  protected escolher(evento: PointerEvent): void {
    const area = evento.currentTarget as HTMLElement;
    const medidas = area.getBoundingClientRect();
    const xDoMouse = (100 * (evento.clientX - medidas.left)) / medidas.width;

    let maisPerto: Ponto | null = null;
    let menorDistancia = 1000;
    for (const ponto of this.pontos()) {
      const distancia = Math.abs(ponto.x - xDoMouse);
      if (distancia < menorDistancia) {
        menorDistancia = distancia;
        maisPerto = ponto;
      }
    }
    this.escolhido.set(maisPerto);
  }

  // Transforma uma data em posicao: 0 no comeco da reproducao e 100 no fim
  private calcularX(data: string): number {
    const inicio = new Date(this.inicio()).getTime();
    const fim = new Date(this.fim()).getTime();
    const momento = new Date(data).getTime();
    return (100 * (momento - inicio)) / (fim - inicio);
  }
}
