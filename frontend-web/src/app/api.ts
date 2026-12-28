import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';
import { EstadoDoPainel } from './modelos';

// Todas as chamadas para o backend C# ficam neste arquivo.
// Todas devolvem o estado completo do painel, ja atualizado
@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);
  private readonly endereco = environment.enderecoApi;

  lerPainel(): Observable<EstadoDoPainel> {
    return this.http.get<EstadoDoPainel>(this.endereco + '/painel');
  }

  avancarLeitura(): Observable<EstadoDoPainel> {
    return this.http.post<EstadoDoPainel>(this.endereco + '/leituras/avancar', {});
  }

  recomecar(): Observable<EstadoDoPainel> {
    return this.http.post<EstadoDoPainel>(this.endereco + '/demonstracao/reiniciar', {});
  }

  reconhecerAlarme(id: number): Observable<EstadoDoPainel> {
    return this.http.post<EstadoDoPainel>(this.endereco + '/alarmes/' + id + '/reconhecer', {});
  }

  investigarAlarme(id: number, observacao: string): Observable<EstadoDoPainel> {
    const corpo = { observacao: observacao };
    return this.http.post<EstadoDoPainel>(this.endereco + '/alarmes/' + id + '/investigar', corpo);
  }

  decidirRascunho(id: number, aprovada: boolean): Observable<EstadoDoPainel> {
    const corpo = { aprovada: aprovada };
    return this.http.post<EstadoDoPainel>(
      this.endereco + '/investigacoes/' + id + '/decidir',
      corpo,
    );
  }
}
