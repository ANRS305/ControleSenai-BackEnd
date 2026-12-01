using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.Models
{
    [Table("aprovacoes")]
    public class Aprovacao
    {
        [Key]
        [Column("idAprovacao")]
        public int IdAprovacao { get; set; }

        [Column("idSolicitacao")]
        public int IdSolicitacao { get; set; }

        [Column("idResponsavel")]
        public int IdResponsavel { get; set; }

        // 1 = professor, 2 = coordenação
        [Column("etapa")]
        public int Etapa { get; set; }

        // 1 = aprovado, 2 = recusado
        [Column("decisao")]
        public int Decisao { get; set; }

        [Column("dataAprovacao")]
        public DateTime DataAprovacao { get; set; }

        [ForeignKey(nameof(IdSolicitacao))]
        public Solicitacao? Solicitacao { get; set; }

        [ForeignKey(nameof(IdResponsavel))]
        public Usuario? Responsavel { get; set; }
    }
}