using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ControleSenai_BackEnd.Models;
using Microsoft.EntityFrameworkCore;

namespace ControleSenai_BackEnd.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Turma> Turmas { get; set; }
        public DbSet<Solicitacao> Solicitacoes { get; set; }
        public DbSet<Aprovacao> Aprovacoes { get; set; }
        public DbSet<Comprovante> Comprovantes { get; set; }
        public DbSet<ProfessorTurma> ProfessoresTurmas { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ProfessorTurma>()
                .HasKey(pt => new { pt.IdUsuario, pt.IdTurma });
        }
    }
}