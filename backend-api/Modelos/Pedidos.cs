namespace BackendApi.Modelos;

// O que o painel envia no corpo dos pedidos.
public class PedidoDeInvestigacao
{
    public string Observacao { get; set; } = "";
}

public class PedidoDeDecisao
{
    public bool Aprovada { get; set; }
}
