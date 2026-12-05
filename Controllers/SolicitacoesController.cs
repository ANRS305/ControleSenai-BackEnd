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

        // TipoSolicitacao: 1 = entrada com atraso; 2 = saída antecipada.
        // Status: 1 = aguardando professor; 2 = aguardando coordenação;
        // 3 = aprovada; 4 = recusada.

        [HttpPost]
        public async Task<IActionResult> Criar(int idUsuario, CriarSolicitacaoDTO dados)
        {
            var usuario = await _context.Usuarios.FindAsync(idUsuario);

            if (usuario == null || usuario.Perfil != 1 || !usuario.Ativo)
                return BadRequest("Aluno não encontrado ou inativo.");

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

            return Ok(solicitacao);
        }

        [HttpGet("aluno/{idUsuario}")]
        public async Task<IActionResult> ListarDoAluno(int idUsuario)
        {
            var solicitacoes = await _context.Solicitacoes
                .AsNoTracking()
                .Where(s => s.IdUsuario == idUsuario)
                .OrderByDescending(s => s.DataSolicitacao)
                .Select(s => new
                {
                    s.IdSolicitacao,
                    s.IdUsuario,
                    s.TipoSolicitacao,
                    s.DataOcorrencia,
                    s.HorarioSolicitado,
                    s.Motivo,
                    s.Status,
                    s.DataSolicitacao
                })
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("pendentes-professor")]
        public async Task<IActionResult> PendentesProfessor(int idResponsavel)
        {
            var professor = await _context.Usuarios.FindAsync(idResponsavel);

            if (professor == null || professor.Perfil != 2 || !professor.Ativo)
                return BadRequest("Professor não encontrado ou inativo.");

            var turmasDoProfessor = await _context.ProfessoresTurmas
                .Where(pt => pt.IdUsuario == idResponsavel)
                .Select(pt => pt.IdTurma)
                .ToListAsync();

            var solicitacoes = await _context.Solicitacoes
                .AsNoTracking()
                .Where(s => s.Status == 1 &&
                            s.Usuario != null &&
                            s.Usuario.IdTurma.HasValue &&
                            turmasDoProfessor.Contains(s.Usuario.IdTurma.Value))
                .Select(s => new
                {
                    s.IdSolicitacao,
                    s.TipoSolicitacao,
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
                        NomeTurma = s.Usuario.Turma == null ? null : s.Usuario.Turma.NomeTurma,
                        Curso = s.Usuario.Turma == null ? null : s.Usuario.Turma.Curso
                    }
                })
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("pendentes-coordenacao")]
        public async Task<IActionResult> PendentesCoordenacao()
        {
            var solicitacoes = await _context.Solicitacoes
                .AsNoTracking()
                .Where(s => s.Status == 2)
                .Select(s => new
                {
                    s.IdSolicitacao,
                    s.TipoSolicitacao,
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
                        NomeTurma = s.Usuario.Turma == null ? null : s.Usuario.Turma.NomeTurma,
                        Curso = s.Usuario.Turma == null ? null : s.Usuario.Turma.Curso
                    }
                })
                .OrderBy(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("resumo-professor/{idResponsavel}")]
        public async Task<IActionResult> ResumoProfessor(int idResponsavel)
        {
            var professor = await _context.Usuarios.FindAsync(idResponsavel);
            if (professor == null || professor.Perfil != 2)
                return BadRequest("Professor não encontrado.");

            var turmas = _context.ProfessoresTurmas
                .Where(pt => pt.IdUsuario == idResponsavel)
                .Select(pt => pt.IdTurma);

            var baseQuery = _context.Solicitacoes.Where(s =>
                s.Usuario != null &&
                s.Usuario.IdTurma.HasValue &&
                turmas.Contains(s.Usuario.IdTurma.Value));

            var pendentes = await baseQuery.CountAsync(s => s.Status == 1);
            var aprovadas = await baseQuery.CountAsync(s =>
                s.Aprovacoes.Any(a => a.IdResponsavel == idResponsavel &&
                                      a.Etapa == 1 && a.Decisao == 1));
            var recusadas = await baseQuery.CountAsync(s =>
                s.Aprovacoes.Any(a => a.IdResponsavel == idResponsavel &&
                                      a.Etapa == 1 && a.Decisao == 2));

            return Ok(new { pendentes, aprovadas, recusadas });
        }

        [HttpGet("historico-professor/{idResponsavel}")]
        public async Task<IActionResult> HistoricoProfessor(int idResponsavel)
        {
            var professor = await _context.Usuarios.FindAsync(idResponsavel);
            if (professor == null || professor.Perfil != 2)
                return BadRequest("Professor não encontrado.");

            var historico = await _context.Solicitacoes
                .AsNoTracking()
                .Where(s => s.Aprovacoes.Any(a =>
                    a.IdResponsavel == idResponsavel && a.Etapa == 1))
                .OrderByDescending(s => s.DataSolicitacao)
                .Select(s => new
                {
                    s.IdSolicitacao,
                    s.TipoSolicitacao,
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
                        NomeTurma = s.Usuario.Turma == null ? null : s.Usuario.Turma.NomeTurma
                    },
                    Decisoes = s.Aprovacoes
                        .Where(a => a.Etapa == 1 && a.IdResponsavel == idResponsavel)
                        .Select(a => new { a.Decisao, a.DataAprovacao })
                        .ToList()
                })
                .ToListAsync();

            return Ok(historico);
        }

        [HttpGet("resumo-coordenacao/{idResponsavel}")]
        public async Task<IActionResult> ResumoCoordenacao(int idResponsavel)
        {
            var coordenador = await _context.Usuarios.FindAsync(idResponsavel);
            if (coordenador == null || coordenador.Perfil != 3)
                return BadRequest("Coordenador não encontrado.");

            var pendentes = await _context.Solicitacoes.CountAsync(s => s.Status == 2);
            var aprovadas = await _context.Solicitacoes.CountAsync(s =>
                s.Aprovacoes.Any(a => a.IdResponsavel == idResponsavel &&
                                      a.Etapa == 2 && a.Decisao == 1));
            var recusadas = await _context.Solicitacoes.CountAsync(s =>
                s.Aprovacoes.Any(a => a.IdResponsavel == idResponsavel &&
                                      a.Etapa == 2 && a.Decisao == 2));

            return Ok(new { pendentes, aprovadas, recusadas });
        }

        [HttpGet("historico-coordenacao/{idResponsavel}")]
        public async Task<IActionResult> HistoricoCoordenacao(int idResponsavel)
        {
            var coordenador = await _context.Usuarios.FindAsync(idResponsavel);
            if (coordenador == null || coordenador.Perfil != 3)
                return BadRequest("Coordenador não encontrado.");

            var historico = await _context.Solicitacoes
                .AsNoTracking()
                .Where(s => s.Aprovacoes.Any(a =>
                    a.IdResponsavel == idResponsavel && a.Etapa == 2))
                .OrderByDescending(s => s.DataSolicitacao)
                .Select(s => new
                {
                    s.IdSolicitacao,
                    s.TipoSolicitacao,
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
                        NomeTurma = s.Usuario.Turma == null ? null : s.Usuario.Turma.NomeTurma
                    },
                    Decisoes = s.Aprovacoes
                        .Where(a => a.Etapa == 2 && a.IdResponsavel == idResponsavel)
                        .Select(a => new { a.Decisao, a.DataAprovacao })
                        .ToList()
                })
                .ToListAsync();

            return Ok(historico);
        }

        [HttpPost("{idSolicitacao}/decidir")]
        public async Task<IActionResult> Decidir(
            int idSolicitacao,
            int idResponsavel,
            DecisaoDTO dados)
        {
            if (dados.Decisao != 1 && dados.Decisao != 2)
                return BadRequest("Decisão inválida. Use 1 para aprovar ou 2 para recusar.");

            var solicitacao = await _context.Solicitacoes
                .Include(s => s.Usuario)
                .FirstOrDefaultAsync(s => s.IdSolicitacao == idSolicitacao);

            if (solicitacao == null)
                return NotFound("Solicitação não encontrada.");

            var responsavel = await _context.Usuarios.FindAsync(idResponsavel);
            if (responsavel == null || !responsavel.Ativo)
                return BadRequest("Responsável não encontrado ou inativo.");

            int etapa;

            if (solicitacao.Status == 1)
            {
                if (responsavel.Perfil != 2)
                    return BadRequest("Somente um professor pode decidir nesta etapa.");

                var professorPodeAvaliar = await _context.ProfessoresTurmas
                    .AnyAsync(pt => pt.IdUsuario == idResponsavel &&
                                    solicitacao.Usuario != null &&
                                    solicitacao.Usuario.IdTurma == pt.IdTurma);

                if (!professorPodeAvaliar)
                    return BadRequest("Este professor não está vinculado à turma do aluno.");

                etapa = 1;
            }
            else if (solicitacao.Status == 2)
            {
                if (responsavel.Perfil != 3)
                    return BadRequest("Somente a coordenação pode decidir nesta etapa.");

                etapa = 2;
            }
            else
            {
                return BadRequest("Esta solicitação já foi finalizada ou não está aguardando decisão.");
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
                solicitacao.Status = 4;
            else if (etapa == 1)
                solicitacao.Status = 2;
            else
            {
                solicitacao.Status = 3;
                _context.Comprovantes.Add(new Comprovante
                {
                    IdSolicitacao = idSolicitacao,
                    DataEmissao = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();
            return Ok(new { mensagem = "Decisão registrada.", solicitacao.Status });
        }

        [HttpGet("{idSolicitacao}/comprovante")]
        public async Task<IActionResult> ConsultarComprovante(int idSolicitacao)
        {
            var comprovante = await _context.Comprovantes
                .AsNoTracking()
                .Where(c => c.IdSolicitacao == idSolicitacao)
                .Select(c => new
                {
                    c.IdComprovante,
                    c.IdSolicitacao,
                    c.DataEmissao,
                    c.Solicitacao!.TipoSolicitacao,
                    c.Solicitacao.DataOcorrencia,
                    c.Solicitacao.HorarioSolicitado,
                    c.Solicitacao.Motivo
                })
                .FirstOrDefaultAsync();

            if (comprovante == null)
                return NotFound("Comprovante ainda não foi emitido.");

            return Ok(comprovante);
        }

        [HttpGet("comprovantes/aluno/{idUsuario}")]
        public async Task<IActionResult> ListarComprovantesDoAluno(int idUsuario)
        {
            var comprovantes = await _context.Comprovantes
                .AsNoTracking()
                .Where(c => c.Solicitacao != null &&
                            c.Solicitacao.IdUsuario == idUsuario)
                .OrderByDescending(c => c.DataEmissao)
                .Select(c => new
                {
                    c.IdComprovante,
                    c.IdSolicitacao,
                    c.DataEmissao,
                    c.Solicitacao!.TipoSolicitacao,
                    c.Solicitacao.DataOcorrencia,
                    c.Solicitacao.HorarioSolicitado,
                    c.Solicitacao.Motivo,
                    c.Solicitacao.Status
                })
                .ToListAsync();

            return Ok(comprovantes);
        }
    }
}