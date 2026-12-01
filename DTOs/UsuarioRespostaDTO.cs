using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.DTOs
{
    public class UsuarioRespostaDTO
    {
        public int IdUsuario { get; set; }
        public string Nome { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Matricula { get; set; }
        public int? IdTurma { get; set; }
        public int Perfil { get; set; }
    }
}