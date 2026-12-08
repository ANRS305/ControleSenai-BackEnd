using ControleSenai_BackEnd.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

        [HttpGet("aluno/{idUsuario}")]
        public async Task<IActionResult> ListarDoAluno(int idUsuario)
        {
            var aluno = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario &&
                    u.Perfil == 1);

            if (aluno == null)
                return BadRequest("Aluno não encontrado.");

            var comprovantes = await _context.Comprovantes
                .Include(c => c.Solicitacao)
                    .ThenInclude(s => s!.Usuario)
                        .ThenInclude(u => u!.Turma)
                .Include(c => c.Solicitacao)
                    .ThenInclude(s => s!.Aprovacoes)
                        .ThenInclude(a => a.Responsavel)
                .Where(c =>
                    c.Solicitacao != null &&
                    c.Solicitacao.IdUsuario == idUsuario &&
                    c.Solicitacao.Status == 3)
                .OrderByDescending(c => c.DataEmissao)
                .ToListAsync();

            var resultado = comprovantes.Select(c => new
            {
                c.IdComprovante,
                c.IdSolicitacao,
                c.DataEmissao,

                Aluno = c.Solicitacao!.Usuario!.Nome,
                Matricula = c.Solicitacao.Usuario.Matricula,

                TipoSolicitacao = c.Solicitacao.TipoSolicitacao == 1
                    ? "Saída"
                    : "Entrada",

                c.Solicitacao.DataOcorrencia,
                c.Solicitacao.HorarioSolicitado,
                c.Solicitacao.Motivo,

                Turma = c.Solicitacao.Usuario.Turma == null
                    ? null
                    : new
                    {
                        c.Solicitacao.Usuario.Turma.IdTurma,
                        c.Solicitacao.Usuario.Turma.NomeTurma,
                        c.Solicitacao.Usuario.Turma.Curso,
                        c.Solicitacao.Usuario.Turma.Periodo
                    },

                Professor = c.Solicitacao.Aprovacoes
                    .Where(a => a.Etapa == 1 && a.Decisao == 1)
                    .Select(a => a.Responsavel == null
                        ? null
                        : a.Responsavel.Nome)
                    .FirstOrDefault(),

                Coordenador = c.Solicitacao.Aprovacoes
                    .Where(a => a.Etapa == 2 && a.Decisao == 1)
                    .Select(a => a.Responsavel == null
                        ? null
                        : a.Responsavel.Nome)
                    .FirstOrDefault()
            });

            return Ok(resultado);
        }

        [HttpGet("{idComprovante}")]
        public async Task<IActionResult> Consultar(int idComprovante)
        {
            var comprovante = await _context.Comprovantes
                .Include(c => c.Solicitacao)
                    .ThenInclude(s => s!.Usuario)
                        .ThenInclude(u => u!.Turma)
                .Include(c => c.Solicitacao)
                    .ThenInclude(s => s!.Aprovacoes)
                        .ThenInclude(a => a.Responsavel)
                .FirstOrDefaultAsync(c =>
                    c.IdComprovante == idComprovante);

            if (comprovante == null || comprovante.Solicitacao == null)
                return NotFound("Comprovante não encontrado.");

            var s = comprovante.Solicitacao;

            return Ok(new
            {
                comprovante.IdComprovante,
                comprovante.IdSolicitacao,
                comprovante.DataEmissao,

                Aluno = s.Usuario?.Nome,
                Matricula = s.Usuario?.Matricula,

                TipoSolicitacao = s.TipoSolicitacao == 1
                    ? "Saída"
                    : "Entrada",

                s.DataOcorrencia,
                s.HorarioSolicitado,
                s.Motivo,

                Turma = s.Usuario?.Turma == null
                    ? null
                    : new
                    {
                        s.Usuario.Turma.IdTurma,
                        s.Usuario.Turma.NomeTurma,
                        s.Usuario.Turma.Curso,
                        s.Usuario.Turma.Periodo
                    },

                Professor = s.Aprovacoes
                    .Where(a => a.Etapa == 1 && a.Decisao == 1)
                    .Select(a => a.Responsavel == null
                        ? null
                        : a.Responsavel.Nome)
                    .FirstOrDefault(),

                Coordenador = s.Aprovacoes
                    .Where(a => a.Etapa == 2 && a.Decisao == 1)
                    .Select(a => a.Responsavel == null
                        ? null
                        : a.Responsavel.Nome)
                    .FirstOrDefault(),

                Aprovacoes = s.Aprovacoes
                    .OrderBy(a => a.Etapa)
                    .Select(a => new
                    {
                        a.Etapa,
                        NomeResponsavel = a.Responsavel == null
                            ? "Responsável não encontrado"
                            : a.Responsavel.Nome,
                        a.Decisao,
                        a.DataAprovacao
                    })
            });
        }
    }
}