using System.Data;
using ControleSenai_BackEnd.Data;
using ControleSenai_BackEnd.DTOs;
using ControleSenai_BackEnd.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ControleSenai_BackEnd.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SolicitacoesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public SolicitacoesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> Criar(
            [FromQuery] int idUsuario,
            [FromBody] CriarSolicitacaoDTO dados)
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario);

            if (usuario == null || usuario.Perfil != 1 || !usuario.Ativo)
                return BadRequest("Aluno não encontrado ou desativado.");

            if (!usuario.IdTurma.HasValue)
                return BadRequest("O aluno não possui uma turma cadastrada.");

            if (dados.TipoSolicitacao != 1 && dados.TipoSolicitacao != 2)
                return BadRequest("Tipo de solicitação inválido.");

            if (string.IsNullOrWhiteSpace(dados.Motivo))
                return BadRequest("Informe o motivo da solicitação.");

            var solicitacao = new Solicitacao
            {
                IdUsuario = idUsuario,
                TipoSolicitacao = dados.TipoSolicitacao,
                DataOcorrencia = dados.DataOcorrencia,
                HorarioSolicitado = dados.HorarioSolicitado,
                Motivo = dados.Motivo.Trim(),
                Status = 1,
                DataSolicitacao = DateTime.Now
            };

            _context.Solicitacoes.Add(solicitacao);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                solicitacao.IdSolicitacao,
                solicitacao.IdUsuario,
                solicitacao.TipoSolicitacao,
                solicitacao.DataOcorrencia,
                solicitacao.HorarioSolicitado,
                solicitacao.Motivo,
                solicitacao.Status
            });
        }

        [HttpGet("aluno/{idUsuario}")]
        public async Task<IActionResult> ListarDoAluno(int idUsuario)
        {
            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                    .ThenInclude(u => u!.Turma)
                .Where(s => s.IdUsuario == idUsuario)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("pendentes-professor")]
        public async Task<IActionResult> PendentesProfessor(
            [FromQuery] int idResponsavel)
        {
            var professor = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idResponsavel &&
                    u.Perfil == 2 &&
                    u.Ativo);

            if (professor == null)
                return BadRequest("Professor não encontrado ou desativado.");

            var turmasDoProfessor = await _context.ProfessoresTurmas
                .Where(pt => pt.IdUsuario == idResponsavel)
                .Select(pt => pt.IdTurma)
                .ToListAsync();

            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                    .ThenInclude(u => u!.Turma)
                .Where(s =>
                    s.Status == 1 &&
                    s.Usuario != null &&
                    s.Usuario.IdTurma.HasValue &&
                    turmasDoProfessor.Contains(s.Usuario.IdTurma.Value))
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("pendentes-coordenacao")]
        public async Task<IActionResult> PendentesCoordenacao()
        {
            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                    .ThenInclude(u => u!.Turma)
                .Where(s => s.Status == 2)
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("historico-professor/{idResponsavel}")]
        public async Task<IActionResult> HistoricoProfessor(int idResponsavel)
        {
            var professor = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idResponsavel &&
                    u.Perfil == 2);

            if (professor == null)
                return BadRequest("Professor não encontrado.");

            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                    .ThenInclude(u => u!.Turma)
                .Include(s => s.Aprovacoes)
                .Where(s =>
                    s.Aprovacoes.Any(a =>
                        a.IdResponsavel == idResponsavel &&
                        a.Etapa == 1))
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("historico-coordenacao/{idResponsavel}")]
        public async Task<IActionResult> HistoricoCoordenacao(int idResponsavel)
        {
            var coordenador = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idResponsavel &&
                    u.Perfil == 3);

            if (coordenador == null)
                return BadRequest("Coordenador não encontrado.");

            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                    .ThenInclude(u => u!.Turma)
                .Include(s => s.Aprovacoes)
                .Where(s =>
                    s.Aprovacoes.Any(a =>
                        a.IdResponsavel == idResponsavel &&
                        a.Etapa == 2))
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("resumo-professor/{idResponsavel}")]
        public async Task<IActionResult> ResumoProfessor(int idResponsavel)
        {
            var professor = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idResponsavel &&
                    u.Perfil == 2);

            if (professor == null)
                return BadRequest("Professor não encontrado.");

            var turmasDoProfessor = await _context.ProfessoresTurmas
                .Where(pt => pt.IdUsuario == idResponsavel)
                .Select(pt => pt.IdTurma)
                .ToListAsync();

            var pendentes = await _context.Solicitacoes
                .CountAsync(s =>
                    s.Status == 1 &&
                    s.Usuario != null &&
                    s.Usuario.IdTurma.HasValue &&
                    turmasDoProfessor.Contains(s.Usuario.IdTurma.Value));

            var aprovadas = await _context.Aprovacoes
                .CountAsync(a =>
                    a.IdResponsavel == idResponsavel &&
                    a.Etapa == 1 &&
                    a.Decisao == 1);

            var recusadas = await _context.Aprovacoes
                .CountAsync(a =>
                    a.IdResponsavel == idResponsavel &&
                    a.Etapa == 1 &&
                    a.Decisao == 2);

            return Ok(new
            {
                pendentes,
                aprovadas,
                recusadas
            });
        }

        [HttpGet("resumo-coordenacao/{idResponsavel}")]
        public async Task<IActionResult> ResumoCoordenacao(int idResponsavel)
        {
            var coordenador = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idResponsavel &&
                    u.Perfil == 3);

            if (coordenador == null)
                return BadRequest("Coordenador não encontrado.");

            var pendentes = await _context.Solicitacoes
                .CountAsync(s => s.Status == 2);

            var aprovadas = await _context.Aprovacoes
                .CountAsync(a =>
                    a.IdResponsavel == idResponsavel &&
                    a.Etapa == 2 &&
                    a.Decisao == 1);

            var recusadas = await _context.Aprovacoes
                .CountAsync(a =>
                    a.IdResponsavel == idResponsavel &&
                    a.Etapa == 2 &&
                    a.Decisao == 2);

            return Ok(new
            {
                pendentes,
                aprovadas,
                recusadas
            });
        }

        [HttpPost("{idSolicitacao}/decidir")]
        public async Task<IActionResult> Decidir(
            int idSolicitacao,
            [FromQuery] int idResponsavel,
            [FromBody] DecisaoDTO dados)
        {
            if (dados.Decisao != 1 && dados.Decisao != 2)
                return BadRequest("Decisão inválida.");

            await using var transacao =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            var solicitacao = await _context.Solicitacoes
                .Include(s => s.Usuario)
                .FirstOrDefaultAsync(s =>
                    s.IdSolicitacao == idSolicitacao);

            if (solicitacao == null)
                return NotFound("Solicitação não encontrada.");

            var responsavel = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idResponsavel &&
                    u.Ativo);

            if (responsavel == null)
                return BadRequest("Responsável não encontrado ou desativado.");

            int etapa;

            if (solicitacao.Status == 1)
            {
                if (responsavel.Perfil != 2)
                    return BadRequest(
                        "Somente um professor pode decidir nesta etapa.");

                if (solicitacao.Usuario?.IdTurma == null)
                    return BadRequest("O aluno não possui turma cadastrada.");

                var professorPodeAvaliar =
                    await _context.ProfessoresTurmas.AnyAsync(pt =>
                        pt.IdUsuario == idResponsavel &&
                        pt.IdTurma == solicitacao.Usuario.IdTurma.Value);

                if (!professorPodeAvaliar)
                    return Forbid();

                etapa = 1;
            }
            else if (solicitacao.Status == 2)
            {
                if (responsavel.Perfil != 3)
                    return BadRequest(
                        "Somente a coordenação pode decidir nesta etapa.");

                etapa = 2;
            }
            else
            {
                return Conflict(
                    "Esta solicitação já recebeu uma decisão ou foi finalizada.");
            }

            var aprovacao = new Aprovacao
            {
                IdSolicitacao = idSolicitacao,
                IdResponsavel = idResponsavel,
                Etapa = etapa,
                Decisao = dados.Decisao,
                DataAprovacao = DateTime.Now
            };

            _context.Aprovacoes.Add(aprovacao);

            if (dados.Decisao == 2)
            {
                solicitacao.Status = 4;
            }
            else if (etapa == 1)
            {
                solicitacao.Status = 2;
            }
            else
            {
                solicitacao.Status = 3;

                var comprovanteExistente =
                    await _context.Comprovantes.AnyAsync(c =>
                        c.IdSolicitacao == idSolicitacao);

                if (!comprovanteExistente)
                {
                    _context.Comprovantes.Add(new Comprovante
                    {
                        IdSolicitacao = idSolicitacao,
                        DataEmissao = DateTime.Now
                    });
                }
            }

            await _context.SaveChangesAsync();
            await transacao.CommitAsync();

            return Ok(new
            {
                solicitacao.IdSolicitacao,
                solicitacao.Status,
                Etapa = etapa,
                Decisao = dados.Decisao,
                Mensagem = etapa == 1 && dados.Decisao == 1
                    ? "Aprovada pelo professor e encaminhada à coordenação."
                    : dados.Decisao == 2
                        ? "Solicitação recusada."
                        : "Solicitação aprovada."
            });
        }

        [HttpGet("comprovantes/aluno/{idUsuario}")]
        public async Task<IActionResult> ComprovantesDoAluno(int idUsuario)
        {
            var comprovantes = await _context.Comprovantes
                .Where(c =>
                    c.Solicitacao != null &&
                    c.Solicitacao.IdUsuario == idUsuario)
                .Select(c => new
                {
                    c.IdComprovante,
                    c.DataEmissao,
                    c.IdSolicitacao,
                    TipoSolicitacao = c.Solicitacao!.TipoSolicitacao,
                    DataOcorrencia = c.Solicitacao.DataOcorrencia,
                    HorarioSolicitado = c.Solicitacao.HorarioSolicitado,
                    Motivo = c.Solicitacao.Motivo,
                    Status = c.Solicitacao.Status,
                    Turma = c.Solicitacao.Usuario!.Turma == null
                        ? null
                        : new
                        {
                            c.Solicitacao.Usuario.Turma.IdTurma,
                            c.Solicitacao.Usuario.Turma.NomeTurma,
                            c.Solicitacao.Usuario.Turma.Curso,
                            c.Solicitacao.Usuario.Turma.Periodo
                        }
                })
                .OrderByDescending(c => c.DataEmissao)
                .ToListAsync();

            return Ok(comprovantes);
        }

        [HttpGet("{idSolicitacao}/comprovante")]
        public async Task<IActionResult> ConsultarComprovante(
            int idSolicitacao)
        {
            var comprovante = await _context.Comprovantes
                .FirstOrDefaultAsync(c =>
                    c.IdSolicitacao == idSolicitacao);

            if (comprovante == null)
                return NotFound("Comprovante ainda não foi emitido.");

            return Ok(comprovante);
        }
    }
}