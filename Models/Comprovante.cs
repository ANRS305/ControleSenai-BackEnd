using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.Models
{
    [Table("comprovantes")]
    public class Comprovante
    {
        [Key]
        [Column("idcomprovante")]
        public int IdComprovante { get; set; }

        [Column("idsolicitacao")]
        public int IdSolicitacao { get; set; }

        [Column("dataemissao")]
        public DateTime DataEmissao { get; set; }

        [ForeignKey(nameof(IdSolicitacao))]
        public Solicitacao? Solicitacao { get; set; }
    }
}