using System;
using System.Collections.Generic;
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
    public class UsuarioController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsuarioController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult> Get()
        {
            var listaUsuarios = await _context.Usuarios
                .Select(u => new
                {
                    u.IdUsuario,
                    u.Nome,
                    u.Email,
                    u.Telefone,
                    u.Perfil,
                    u.Ativo,
                    u.IdTurma
                }).ToListAsync();

            return Ok(listaUsuarios);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult> GetUsuario(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound("Usuário não encontrado!");

            return Ok(new
            {
                usuario.IdUsuario,
                usuario.Nome,
                usuario.Email,
                usuario.Telefone,
                usuario.Perfil,
                usuario.Ativo,
                usuario.IdTurma
            });
        }

        [HttpPost]
        public async Task<ActionResult> CriarUsuario(UsuarioCadastroDTO dados)
        {
            var emailExiste = await _context.Usuarios.AnyAsync(u => u.Email == dados.Email);

            if (emailExiste)
                return BadRequest("E-mail já cadastrado!");

            var usuario = new Usuario
            {
                Nome = dados.Nome,
                Telefone = dados.Telefone,
                Email = dados.Email,
                SenhaHash = BCrypt.Net.BCrypt.HashPassword(dados.Senha),
                Matricula = dados.Matricula,
                IdTurma = dados.IdTurma,
                Perfil = 1,
                Ativo = true,
                DataCadastro = DateTime.Now
            };

            await _context.Usuarios.AddAsync(usuario);
            await _context.SaveChangesAsync();

            return Ok(usuario.IdUsuario);
        }


        [HttpPost("login")]
        public async Task<ActionResult> Login(UsuarioLoginDTO dados)
        {
            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email == dados.Email);

            if (usuario == null)
                return Unauthorized("E-mail ou senha incorretos!");

            if (!usuario.Ativo)
                return Unauthorized("Usuário desativado!");

            bool senhaValida;

            try
            {
                senhaValida = BCrypt.Net.BCrypt.Verify(
                    dados.Senha,
                    usuario.SenhaHash
                );
            }
            catch (BCrypt.Net.SaltParseException)
            {
                return Unauthorized("Hash de senha inválido. Redefina a senha do usuário.");
            }

            if (!senhaValida)
                return Unauthorized("E-mail ou senha incorretos!");

            return Ok(new
            {
                usuario.IdUsuario,
                usuario.Nome,
                usuario.Email,
                usuario.Perfil,
                usuario.IdTurma
            });
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> EditarUsuario(int id, UsuarioEditarDTO dados)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound("Usuário não encontrado!");

            usuario.Nome = dados.Nome;
            usuario.Telefone = dados.Telefone;
            usuario.Email = dados.Email;
            usuario.Matricula = dados.Matricula;
            usuario.IdTurma = dados.IdTurma;

            await _context.SaveChangesAsync();

            return Ok(usuario);
        }

        [HttpPut("alterar-status/{id}")]
        public async Task<ActionResult> AlterarStatus(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound("Usuário não encontrado!");

            usuario.Ativo = !usuario.Ativo;

            await _context.SaveChangesAsync();

            return Ok(usuario.Ativo ? "Usuário ativado!" : "Usuário desativado!");
        }

        [HttpPut("alterar-perfil/{id}")]
        public async Task<ActionResult> AlterarPerfil(int id, int perfil)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
                return NotFound("Usuário não encontrado!");

            if (perfil < 1 || perfil > 3)
                return BadRequest("Perfil inválido!");

            usuario.Perfil = perfil;

            await _context.SaveChangesAsync();

            return Ok("Perfil atualizado!");
        }
    }
}