using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.DTOs
{
    public class UsuarioEditarDTO
    {
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Matricula { get; set; }
        public int? IdTurma { get; set; }
    }
}