using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.Models
{
    [Table("usuarios")]
    public class Usuario
    {
        [Key]
        [Column("idUsuario")]
        public int IdUsuario { get; set; }

        [Column("nome")]
        public string Nome { get; set; } = string.Empty;

        [Column("telefone")]
        public string Telefone { get; set; } = string.Empty;

        [Column("email")]
        public string Email { get; set; } = string.Empty;

        [Column("senhaHash")]
        public string SenhaHash { get; set; } = string.Empty;

        [Column("matricula")]
        public string? Matricula { get; set; }

        [Column("idTurma")]
        public int? IdTurma { get; set; }

        // 1 = aluno; 2 = professor; 3 = coordenação
        [Column("perfil")]
        public int Perfil { get; set; }

        [Column("ativo")]
        public bool Ativo { get; set; }

        [Column("dataCadastro")]
        public DateTime DataCadastro { get; set; }

        [ForeignKey("IdTurma")]
        public Turma? Turma { get; set; }
    }
}