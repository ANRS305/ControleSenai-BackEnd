using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.Models
{
    [Table("professores_turmas")]
    public class ProfessorTurma
    {
        [Column("idUsuario")]
        public int IdUsuario { get; set; }

        [Column("idTurma")]
        public int IdTurma { get; set; }
    }
}