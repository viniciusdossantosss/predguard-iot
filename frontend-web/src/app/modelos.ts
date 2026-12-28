// Mesmos campos das classes do C# (pasta backend-api/Modelos)

export interface Janela {
  id: number;
  dataHora: string;
  fim: string;
  dvEletric: number;
  reservoirs: number;
  oilTemperature: number;
  motorCurrent: number;
  lps: number;
  leituraTravada: boolean;
  indiceSaude: number | null;
}

export interface Alarme {
  id: number;
  inicio: string;
  fim: string;
  tipo: string;
  mensagem: string;
  reconhecido: boolean;
  reconhecidoEm: string | null;
}

export interface Investigacao {
  id: number;
  alarmeId: number;
  origem: string;
  consultas: string[];
  ordemDeServico: string;
  avisos: string[];
  decisao: string;
  decididaEm: string | null;
}

export interface EstadoDoPainel {
  janelaAtual: Janela | null;
  historico: Janela[];
  temProximaLeitura: boolean;
  alarmes: Alarme[];
  investigacao: Investigacao | null;
  alarmeParaInvestigar: Alarme | null;
  iaDisponivel: boolean;
  inicioDaReproducao: string;
  fimDaReproducao: string;
  falhaRegistradaEm: string | null;
}

// O que cada cartao de sensor precisa para se desenhar
export interface Sensor {
  nome: string;
  codigo: string;
  unidade: string;
  casasDecimais: string;
  normal: number;
  valor: number;
}
