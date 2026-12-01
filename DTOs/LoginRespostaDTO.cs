using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.DTOs
{
    public class LoginRespostaDTO
    {
        public string Token { get; set; } = "";
        public UsuarioRespostaDTO Usuario { get; set; } =
            new UsuarioRespostaDTO();
    }
}