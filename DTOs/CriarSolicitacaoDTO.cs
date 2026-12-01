using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ControleSenai_BackEnd.DTOs
{
    public class CriarSolicitacaoDTO
    {
        public int TipoSolicitacao { get; set; }
        public DateTime DataOcorrencia { get; set; }
        public TimeSpan HorarioSolicitado { get; set; }
        public string Motivo { get; set; } = "";
    }
}