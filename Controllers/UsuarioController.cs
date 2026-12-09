
using ControleSenai_BackEnd.Data;
using ControleSenai_BackEnd.DTOs;
using ControleSenai_BackEnd.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ControleSenai_BackEnd.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuarioController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsuarioController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var usuarios = await _context.Usuarios
                .Include(u => u.Turma)
                .Select(u => new
                {
                    u.IdUsuario,
                    u.Nome,
                    u.Email,
                    u.Telefone,
                    u.Perfil,
                    u.Ativo,
                    u.IdTurma,
                    Turma = u.Turma == null ? null : new
                    {
                        u.Turma.IdTurma,
                        u.Turma.NomeTurma,
                        u.Turma.Curso,
                        u.Turma.Periodo
                    }
                })
                .ToListAsync();

            return Ok(usuarios);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUsuario(int id)
        {
            var usuario = await _context.Usuarios
                .Include(u => u.Turma)
                .Where(u => u.IdUsuario == id)
                .Select(u => new
                {
                    u.IdUsuario,
                    u.Nome,
                    u.Email,
                    u.Telefone,
                    u.Matricula,
                    u.Perfil,
                    u.Ativo,
                    u.IdTurma,
                    Turma = u.Turma == null ? null : new
                    {
                        u.Turma.IdTurma,
                        u.Turma.NomeTurma,
                        u.Turma.Curso,
                        u.Turma.Periodo
                    }
                })
                .FirstOrDefaultAsync();

            if (usuario == null)
                return NotFound("Usuário não encontrado.");

            return Ok(usuario);
        }

        [HttpGet("professores/turma/{idTurma}")]
        public async Task<IActionResult> ProfessoresDaTurma(int idTurma)
        {
            var turmaExiste = await _context.Turmas
                .AnyAsync(t => t.IdTurma == idTurma);

            if (!turmaExiste)
                return NotFound("Turma não encontrada.");

            var professores = await (
                from pt in _context.ProfessoresTurmas
                join u in _context.Usuarios
                    on pt.IdUsuario equals u.IdUsuario
                where pt.IdTurma == idTurma
                      && u.Perfil == 2
                      && u.Ativo
                orderby u.Nome
                select new
                {
                    u.IdUsuario,
                    u.Nome,
                    u.Email
                }
            ).ToListAsync();

            return Ok(professores);
        }

        [HttpPost]
        public async Task<IActionResult> CriarUsuario(
            [FromBody] UsuarioCadastroDTO dados)
        {
            if (string.IsNullOrWhiteSpace(dados.Nome) ||
                string.IsNullOrWhiteSpace(dados.Email) ||
                string.IsNullOrWhiteSpace(dados.Senha) ||
                string.IsNullOrWhiteSpace(dados.Telefone))
            {
                return BadRequest("Preencha todos os campos obrigatórios.");
            }

            var emailExiste = await _context.Usuarios
                .AnyAsync(u => u.Email == dados.Email);

            if (emailExiste)
                return BadRequest("E-mail já cadastrado.");

            if (!dados.IdTurma.HasValue)
                return BadRequest("Selecione uma turma.");

            var turmaExiste = await _context.Turmas
                .AnyAsync(t => t.IdTurma == dados.IdTurma.Value);

            if (!turmaExiste)
                return BadRequest("A turma selecionada não existe.");

            var usuario = new Usuario
            {
                Nome = dados.Nome.Trim(),
                Telefone = dados.Telefone.Trim(),
                Email = dados.Email.Trim(),
                Senha = dados.Senha,
                Matricula = dados.Matricula,
                IdTurma = dados.IdTurma,
                Perfil = 1,
                Ativo = true,
                DataCadastro = DateTime.Now
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                usuario.IdUsuario,
                usuario.Nome,
                usuario.Email,
                usuario.IdTurma
            });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(
            [FromBody] UsuarioLoginDTO dados)
        {
            var usuario = await _context.Usuarios
                .Include(u => u.Turma)
                .FirstOrDefaultAsync(u => u.Email == dados.Email);

            if (usuario == null)
                return Unauthorized("E-mail ou senha incorretos.");

            if (!usuario.Ativo)
                return Unauthorized("Usuário desativado.");

            if (usuario.Senha != dados.Senha)
                return Unauthorized("E-mail ou senha incorretos.");

            return Ok(new
            {
                usuario.IdUsuario,
                usuario.Nome,
                usuario.Email,
                usuario.Perfil,
                usuario.IdTurma,
                Turma = usuario.Turma == null ? null : new
                {
                    usuario.Turma.IdTurma,
                    usuario.Turma.NomeTurma,
                    usuario.Turma.Curso,
                    usuario.Turma.Periodo
                }
            });
        }

        [HttpPut("alterar-status/{id}")]
        public async Task<IActionResult> AlterarStatus(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound("Usuário não encontrado.");

            usuario.Ativo = !usuario.Ativo;

            await _context.SaveChangesAsync();

            return Ok(usuario.Ativo
                ? "Usuário ativado!"
                : "Usuário desativado!");
        }

        [HttpPut("alterar-perfil/{id}")]
        public async Task<IActionResult> AlterarPerfil(
            int id,
            [FromQuery] int perfil)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound("Usuário não encontrado.");

            if (perfil < 1 || perfil > 4)
                return BadRequest("Perfil inválido.");

            if (perfil != 2)
            {
                var vinculos = await _context.ProfessoresTurmas
                    .Where(pt => pt.IdUsuario == id)
                    .ToListAsync();

                _context.ProfessoresTurmas.RemoveRange(vinculos);
            }

            if (perfil != 1)
                usuario.IdTurma = null;

            usuario.Perfil = perfil;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                Mensagem = "Perfil atualizado!",
                usuario.IdUsuario,
                usuario.Nome,
                usuario.Perfil,
                usuario.IdTurma
            });
        }
    }
}
