using ControleSenai_BackEnd.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ControleSenai_BackEnd.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TurmasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TurmasController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var turmas = await _context.Turmas
                .OrderBy(t => t.NomeTurma)
                .Select(t => new
                {
                    t.IdTurma,
                    t.NomeTurma,
                    t.Curso,
                    t.Periodo
                })
                .ToListAsync();

            return Ok(turmas);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Buscar(int id)
        {
            var turma = await _context.Turmas
                .Where(t => t.IdTurma == id)
                .Select(t => new
                {
                    t.IdTurma,
                    t.NomeTurma,
                    t.Curso,
                    t.Periodo
                })
                .FirstOrDefaultAsync();

            if (turma == null)
                return NotFound("Turma não encontrada.");

            return Ok(turma);
        }

        [HttpGet("{id}/professores")]
        public async Task<IActionResult> ListarProfessores(int id)
        {
            var turmaExiste = await _context.Turmas
                .AnyAsync(t => t.IdTurma == id);

            if (!turmaExiste)
                return NotFound("Turma não encontrada.");

            var professores = await (
                from pt in _context.ProfessoresTurmas
                join u in _context.Usuarios
                    on pt.IdUsuario equals u.IdUsuario
                where pt.IdTurma == id
                    && u.Perfil == 2
                    && u.Ativo
                orderby u.Nome
                select new
                {
                    u.IdUsuario,
                    u.Nome
                }
            ).ToListAsync();

            return Ok(professores);
        }
    }
}