using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.DTOs
{
    public class UsuarioCadastroDTO
    {
        public string Nome { get; set; } = "";
        public string Telefone { get; set; } = "";
        public string Email { get; set; } = "";
        public string Senha { get; set; } = "";
        public string? Matricula { get; set; }
        public int? IdTurma { get; set; }
        public int Perfil { get; set; }
    }
}