using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.Models
{
    [Table("solicitacoes")]
    public class Solicitacao
    {
        [Key]
        [Column("idSolicitacao")]
        public int IdSolicitacao { get; set; }

        [Column("idUsuario")]
        public int IdUsuario { get; set; }

        // 1 = saída, 2 = entrada
        [Column("tipoSolicitacao")]
        public int TipoSolicitacao { get; set; }

        [Column("dataOcorrencia")]
        public DateTime DataOcorrencia { get; set; }

        [Column("horarioSolicitado")]
        public TimeSpan HorarioSolicitado { get; set; }

        [Column("motivo")]
        public string Motivo { get; set; } = string.Empty;

        // 1 = aguardando professor
        // 2 = aguardando coordenação
        // 3 = aprovada
        // 4 = recusada
        [Column("status")]
        public int Status { get; set; } = 1;

        [Column("dataSolicitacao")]
        public DateTime DataSolicitacao { get; set; }

        [ForeignKey(nameof(IdUsuario))]
        public Usuario? Usuario { get; set; }

        public ICollection<Aprovacao> Aprovacoes { get; set; }
            = new List<Aprovacao>();

        public Comprovante? Comprovante { get; set; }
    }
}