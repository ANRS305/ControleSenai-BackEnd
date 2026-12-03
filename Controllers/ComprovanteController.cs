using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace ControleSenai_BackEnd.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ComprovanteController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ComprovanteController(AppDbContext context)
        {
            _context = context;
        }

        // Listar todos os comprovantes de um aluno
        [HttpGet("aluno/{idUsuario}")]
        public async Task<IActionResult> ListarDoAluno(int idUsuario)
        {
            var aluno = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);

            if (aluno == null || aluno.Perfil != 1)
                return BadRequest("Aluno não encontrado.");

            var comprovantes = await (
                from c in _context.Comprovantes
                join s in _context.Solicitacoes
                    on c.IdSolicitacao equals s.IdSolicitacao
                where s.IdUsuario == idUsuario && s.Status == 3
                orderby c.DataEmissao descending
                select new
                {
                    c.IdComprovante,
                    c.IdSolicitacao,
                    c.DataEmissao,

                    s.IdUsuario,

                    TipoSolicitacao = s.TipoSolicitacao == 1
                        ? "Saída"
                        : "Entrada",

                    s.DataOcorrencia,
                    s.HorarioSolicitado,
                    s.Motivo
                }
            ).ToListAsync();

            return Ok(comprovantes);
        }

        // Consultar um comprovante específico
        [HttpGet("{idComprovante}")]
        public async Task<IActionResult> Consultar(int idComprovante)
        {
            var comprovante = await _context.Comprovantes
                .FirstOrDefaultAsync(c =>
                    c.IdComprovante == idComprovante);

            if (comprovante == null)
                return NotFound("Comprovante não encontrado.");

            return Ok(comprovante);
        }
    }
}