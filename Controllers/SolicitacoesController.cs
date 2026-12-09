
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

        private IQueryable<Solicitacao> ConsultaCompleta()
        {
            return _context.Solicitacoes
                .Include(s => s.Usuario)
                    .ThenInclude(u => u!.Turma)
                .Include(s => s.ProfessorResponsavel)
                .Include(s => s.Aprovacoes)
                    .ThenInclude(a => a.Responsavel);
        }

        private object MontarResposta(Solicitacao s)
        {
            return new
            {
                s.IdSolicitacao,
                s.IdUsuario,
                s.IdProfessorResponsavel,
                s.TipoSolicitacao,

                Tipo = s.TipoSolicitacao == 1 ? "Saída" : "Entrada",

                s.DataOcorrencia,
                s.HorarioSolicitado,
                s.Motivo,
                s.Status,
                s.DataSolicitacao,

                Usuario = s.Usuario == null ? null : new
                {
                    s.Usuario.IdUsuario,
                    s.Usuario.Nome,
                    s.Usuario.Matricula,
                    s.Usuario.IdTurma,

                    Turma = s.Usuario.Turma == null ? null : new
                    {
                        s.Usuario.Turma.IdTurma,
                        s.Usuario.Turma.NomeTurma,
                        s.Usuario.Turma.Curso,
                        s.Usuario.Turma.Periodo
                    }
                },

                ProfessorResponsavel = s.ProfessorResponsavel == null
                    ? null
                    : new
                    {
                        s.ProfessorResponsavel.IdUsuario,
                        s.ProfessorResponsavel.Nome
                    },

                Aprovacoes = s.Aprovacoes
                    .OrderBy(a => a.Etapa)
                    .Select(a => new
                    {
                        a.IdAprovacao,
                        a.IdResponsavel,

                        Responsavel = a.Responsavel == null
                            ? null
                            : new
                            {
                                a.Responsavel.IdUsuario,
                                a.Responsavel.Nome,
                                a.Responsavel.Perfil
                            },

                        NomeResponsavel = a.Responsavel == null
                            ? "Responsável não encontrado"
                            : a.Responsavel.Nome,

                        PerfilResponsavel = a.Responsavel == null
                            ? 0
                            : a.Responsavel.Perfil,

                        a.Etapa,

                        EtapaDescricao = a.Etapa == 1
                            ? "Professor"
                            : "Coordenação",

                        a.Decisao,

                        DecisaoDescricao = a.Decisao == 1
                            ? "Aprovada"
                            : "Recusada",

                        a.DataAprovacao
                    })
                    .ToList()
            };
        }

        [HttpPost]
        public async Task<IActionResult> Criar(
            [FromQuery] int idUsuario,
            [FromBody] CriarSolicitacaoDTO dados)
        {
            var aluno = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idUsuario &&
                    u.Perfil == 1 &&
                    u.Ativo);

            if (aluno == null)
                return BadRequest("Aluno não encontrado ou desativado.");

            if (!aluno.IdTurma.HasValue)
                return BadRequest("O aluno não possui turma cadastrada.");

            if (dados.TipoSolicitacao != 1 &&
                dados.TipoSolicitacao != 2)
                return BadRequest("Tipo de solicitação inválido.");

            if (string.IsNullOrWhiteSpace(dados.Motivo))
                return BadRequest("Informe o motivo da solicitação.");

            if (dados.IdProfessorResponsavel <= 0)
                return BadRequest("Selecione o professor responsável.");

            var professor = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == dados.IdProfessorResponsavel &&
                    u.Perfil == 2 &&
                    u.Ativo);

            if (professor == null)
                return BadRequest("Professor não encontrado ou desativado.");

            var professorVinculado = await _context.ProfessoresTurmas
                .AnyAsync(pt =>
                    pt.IdUsuario == dados.IdProfessorResponsavel &&
                    pt.IdTurma == aluno.IdTurma.Value);

            if (!professorVinculado)
                return BadRequest(
                    "O professor selecionado não pertence à turma do aluno.");

            var solicitacao = new Solicitacao
            {
                IdUsuario = idUsuario,
                IdProfessorResponsavel = dados.IdProfessorResponsavel,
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
                solicitacao.IdProfessorResponsavel,
                ProfessorResponsavel = professor.Nome,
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
            var solicitacoes = await ConsultaCompleta()
                .Where(s => s.IdUsuario == idUsuario)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes.Select(MontarResposta));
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

            var solicitacoes = await ConsultaCompleta()
                .Where(s =>
                    s.Status == 1 &&
                    s.IdProfessorResponsavel == idResponsavel)
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes.Select(MontarResposta));
        }

        [HttpGet("pendentes-coordenacao")]
        public async Task<IActionResult> PendentesCoordenacao()
        {
            var solicitacoes = await ConsultaCompleta()
                .Where(s => s.Status == 2)
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes.Select(MontarResposta));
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

            var solicitacoes = await ConsultaCompleta()
                .Where(s => s.Aprovacoes.Any(a =>
                    a.IdResponsavel == idResponsavel &&
                    a.Etapa == 1))
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes.Select(MontarResposta));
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

            var solicitacoes = await ConsultaCompleta()
                .Where(s => s.Aprovacoes.Any(a =>
                    a.IdResponsavel == idResponsavel &&
                    a.Etapa == 2))
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes.Select(MontarResposta));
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

            var pendentes = await _context.Solicitacoes
                .CountAsync(s =>
                    s.Status == 1 &&
                    s.IdProfessorResponsavel == idResponsavel);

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

                if (solicitacao.IdProfessorResponsavel != idResponsavel)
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

            string mensagem;

            if (etapa == 1 && dados.Decisao == 1)
                mensagem = "Aprovada pelo professor e encaminhada à coordenação.";
            else if (etapa == 2 && dados.Decisao == 1)
                mensagem = "Solicitação aprovada pela coordenação. Comprovante emitido.";
            else if (etapa == 1)
                mensagem = "Solicitação recusada pelo professor.";
            else
                mensagem = "Solicitação recusada pela coordenação.";

            return Ok(new
            {
                solicitacao.IdSolicitacao,
                solicitacao.Status,
                Etapa = etapa,
                Decisao = dados.Decisao,
                NomeResponsavel = responsavel.Nome,
                Mensagem = mensagem
            });
        }

        [HttpGet("comprovantes/aluno/{idUsuario}")]
        public async Task<IActionResult> ComprovantesDoAluno(int idUsuario)
        {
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


        [HttpGet("portaria/todas")]
        public async Task<IActionResult> TodasPortaria(
    [FromQuery] int idResponsavel)
        {
            var portaria = await _context.Usuarios
                .FirstOrDefaultAsync(u =>
                    u.IdUsuario == idResponsavel &&
                    u.Perfil == 4 &&
                    u.Ativo);

            if (portaria == null)
                return Forbid();

            var solicitacoes = await ConsultaCompleta()
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes.Select(MontarResposta));
        }

    }
}
