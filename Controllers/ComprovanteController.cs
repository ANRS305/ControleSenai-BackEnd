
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

        private object MontarResposta(Models.Comprovante comprovante)
        {
            var solicitacao = comprovante.Solicitacao!;

            var aprovacaoProfessor = solicitacao.Aprovacoes
                .FirstOrDefault(a => a.Etapa == 1 && a.Decisao == 1);

            var aprovacaoCoordenacao = solicitacao.Aprovacoes
                .FirstOrDefault(a => a.Etapa == 2 && a.Decisao == 1);

            return new
            {
                comprovante.IdComprovante,
                comprovante.IdSolicitacao,
                comprovante.DataEmissao,

                Aluno = new
                {
                    Nome = solicitacao.Usuario?.Nome,
                    Matricula = solicitacao.Usuario?.Matricula
                },

                TipoSolicitacao = solicitacao.TipoSolicitacao == 1
                    ? "Saída"
                    : "Entrada",

                solicitacao.DataOcorrencia,
                solicitacao.HorarioSolicitado,
                solicitacao.Motivo,

                Turma = solicitacao.Usuario?.Turma == null
                    ? null
                    : new
                    {
                        solicitacao.Usuario.Turma.IdTurma,
                        solicitacao.Usuario.Turma.NomeTurma,
                        solicitacao.Usuario.Turma.Curso,
                        solicitacao.Usuario.Turma.Periodo
                    },

                Professor = aprovacaoProfessor == null
                    ? null
                    : new
                    {
                        Nome = aprovacaoProfessor.Responsavel?.Nome,
                        aprovacaoProfessor.DataAprovacao,
                        Decisao = "Aprovada"
                    },

                Coordenacao = aprovacaoCoordenacao == null
                    ? null
                    : new
                    {
                        Nome = aprovacaoCoordenacao.Responsavel?.Nome,
                        aprovacaoCoordenacao.DataAprovacao,
                        Decisao = "Aprovada"
                    },

                Status = "Aprovada",

                Aprovacoes = solicitacao.Aprovacoes
                    .OrderBy(a => a.Etapa)
                    .Select(a => new
                    {
                        a.IdAprovacao,
                        a.Etapa,

                        EtapaDescricao = a.Etapa == 1
                            ? "Professor"
                            : "Coordenação",

                        Responsavel = a.Responsavel == null
                            ? null
                            : new
                            {
                                a.Responsavel.IdUsuario,
                                a.Responsavel.Nome
                            },

                        Decisao = a.Decisao,

                        DecisaoDescricao = a.Decisao == 1
                            ? "Aprovada"
                            : "Recusada",

                        a.DataAprovacao
                    })
            };
        }

        [HttpGet("aluno/{idUsuario}")]
        public async Task<IActionResult> ListarDoAluno(int idUsuario)
        {
            var aluno = await _context.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario &&
                    u.Perfil == 1);

            if (aluno == null)
                return BadRequest("Aluno não encontrado.");

            var comprovantes = await _context.Comprovantes
                .AsNoTracking()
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

            var resultado = comprovantes
                .Where(c => c.Solicitacao != null)
                .Select(c => MontarResposta(c))
                .ToList();

            return Ok(resultado);
        }

        [HttpGet("{idComprovante}")]
        public async Task<IActionResult> Consultar(int idComprovante)
        {
            var comprovante = await _context.Comprovantes
                .AsNoTracking()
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

            if (comprovante.Solicitacao.Status != 3)
                return BadRequest("A solicitação ainda não foi totalmente aprovada.");

            return Ok(MontarResposta(comprovante));
        }
    }
}
