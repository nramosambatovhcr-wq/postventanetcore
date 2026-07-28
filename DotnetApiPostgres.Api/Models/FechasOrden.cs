namespace DotnetApiPostgres.Api.Models
{
    public class FechasOrden
    {
        public int id { get; set; }
        public int idorden { get; set; }
        public DateTime? fcotizacion { get; set; }
        public DateTime? frespuesta { get; set; }
        public DateTime? faprobacion { get; set; }
        public DateTime? fpedido { get; set; }
        public DateTime? fpedidocont { get; set; }
        public DateTime? fembarque { get; set; }
        public DateTime? ftransito { get; set; }
        public DateTime? farrivop { get; set; }
        public DateTime? faduana { get; set; }
        public DateTime? faduanas { get; set; }
        public DateTime? farribob { get; set; }
        public DateTime? fpreliquidacion { get; set; }
    }

    // DTO para recibir actualizaciones
    public class FechasOrdenUpdateDto
    {
        public int idorden { get; set; }
        public DateTime? fcotizacion { get; set; }
        public DateTime? frespuesta { get; set; }
        public DateTime? faprobacion { get; set; }
        public DateTime? fpedido { get; set; }
        public DateTime? fpedidocont { get; set; }
        public DateTime? fembarque { get; set; }
        public DateTime? ftransito { get; set; }
        public DateTime? farrivop { get; set; }
        public DateTime? faduana { get; set; }
        public DateTime? faduanas { get; set; }
        public DateTime? farribob { get; set; }
        public DateTime? fpreliquidacion { get; set; }
    }
}