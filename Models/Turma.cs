using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.Models
{
    [Table("turmas")]
    public class Turma
    {
        [Key]
        [Column("idTurma")]
        public int IdTurma { get; set; }

        [Column("curso")]
        public string Curso { get; set; } = string.Empty;

        [Column("nomeTurma")]
        public string NomeTurma { get; set; } = string.Empty;

        [Column("periodo")]
        public string Periodo { get; set; } = string.Empty;

    }
}