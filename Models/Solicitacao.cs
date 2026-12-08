using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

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

        [Column("idProfessorResponsavel")]
        public int? IdProfessorResponsavel { get; set; }

        [Column("tipoSolicitacao")]
        public int TipoSolicitacao { get; set; }

        [Column("dataOcorrencia")]
        public DateTime DataOcorrencia { get; set; }

        [Column("horarioSolicitado")]
        public TimeSpan HorarioSolicitado { get; set; }

        [Column("motivo")]
        public string Motivo { get; set; } = string.Empty;

        [Column("status")]
        public int Status { get; set; } = 1;

        [Column("dataSolicitacao")]
        public DateTime DataSolicitacao { get; set; }

        [ForeignKey(nameof(IdUsuario))]
        public Usuario? Usuario { get; set; }

        [ForeignKey(nameof(IdProfessorResponsavel))]
        public Usuario? ProfessorResponsavel { get; set; }

        public ICollection<Aprovacao> Aprovacoes { get; set; }
            = new List<Aprovacao>();

        public Comprovante? Comprovante { get; set; }
    }
}