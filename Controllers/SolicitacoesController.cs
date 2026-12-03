
using System;
using System.Linq;
using System.Threading.Tasks;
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
            int idUsuario,
            CriarSolicitacaoDTO dados)
        {
            var usuario = await _context.Usuarios.FindAsync(idUsuario);

            if (usuario == null || usuario.Perfil != 1)
                return BadRequest("Aluno não encontrado.");

            if (dados.TipoSolicitacao != 1 && dados.TipoSolicitacao != 2)
                return BadRequest("Tipo de solicitação inválido.");

            var solicitacao = new Solicitacao
            {
                IdUsuario = idUsuario,
                TipoSolicitacao = dados.TipoSolicitacao,
                DataOcorrencia = dados.DataOcorrencia,
                HorarioSolicitado = dados.HorarioSolicitado,
                Motivo = dados.Motivo,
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
                .Where(s => s.IdUsuario == idUsuario)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("pendentes-professor")]
        public async Task<IActionResult> PendentesProfessor(int idResponsavel)
        {
            var professor = await _context.Usuarios.FindAsync(idResponsavel);

            if (professor == null || professor.Perfil != 2)
                return BadRequest("Professor não encontrado.");

            var turmasDoProfessor = await _context.ProfessoresTurmas
                .Where(pt => pt.IdUsuario == idResponsavel)
                .Select(pt => pt.IdTurma)
                .ToListAsync();

            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                .Where(s => s.Status == 1 &&
                            s.Usuario != null &&
                            s.Usuario.IdTurma != null &&
                            turmasDoProfessor.Contains(s.Usuario.IdTurma.Value))
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("pendentes-coordenacao")]
        public async Task<IActionResult> PendentesCoordenacao()
        {
            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                .Where(s => s.Status == 2)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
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

            if (responsavel == null)
                return BadRequest("Responsável não encontrado.");

            int etapa;

            if (solicitacao.Status == 1)
            {
                if (responsavel.Perfil != 2)
                    return BadRequest("Somente um professor pode decidir nesta etapa.");

                var professorPodeAvaliar = await _context.ProfessoresTurmas
                    .AnyAsync(pt =>
                        pt.IdUsuario == idResponsavel &&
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

                var comprovante = new Comprovante
                {
                    IdSolicitacao = idSolicitacao,
                    DataEmissao = DateTime.Now
                };

                _context.Comprovantes.Add(comprovante);
            }

            await _context.SaveChangesAsync();

            return Ok(solicitacao);
        }

        [HttpGet("resumo-coordenacao")]
        public async Task<IActionResult> ResumoCoordenacao()
        {
            var pendentes = await _context.Solicitacoes
                .CountAsync(s => s.Status == 2);

            var aprovadas = await _context.Solicitacoes
                .CountAsync(s => s.Status == 3);

            var recusadas = await _context.Solicitacoes
                .CountAsync(s => s.Status == 4);

            return Ok(new
            {
                pendentes,
                aprovadas,
                recusadas
            });
        }

        [HttpGet("historico-coordenacao")]
        public async Task<IActionResult> HistoricoCoordenacao()
        {
            var solicitacoes = await _context.Solicitacoes
                .Include(s => s.Usuario)
                .Where(s => s.Status == 3 || s.Status == 4)
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            return Ok(solicitacoes);
        }

        [HttpGet("{idSolicitacao}/comprovante")]
        public async Task<IActionResult> ConsultarComprovante(int idSolicitacao)
        {
            var comprovante = await _context.Comprovantes
                .FirstOrDefaultAsync(c => c.IdSolicitacao == idSolicitacao);

            if (comprovante == null)
                return NotFound("Comprovante ainda não foi emitido.");

            return Ok(comprovante);
        }
    }
}
