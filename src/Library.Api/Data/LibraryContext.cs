using Library.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Library.Api.Data;

public class LibraryContext(DbContextOptions<LibraryContext> options) : DbContext(options)
{
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Edition> Editions => Set<Edition>();
    public DbSet<Authorship> Authorships => Set<Authorship>();
    public DbSet<Copy> Copies => Set<Copy>();
    public DbSet<Reader> Readers => Set<Reader>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Author>(e => {
            e.ToTable("authors", t => t.HasCheckConstraint("ck_author_name", "COALESCE(length(trim(given_name)),0) + COALESCE(length(trim(family_name)),0) + COALESCE(length(trim(pen_name)),0) > 0"));
            e.Property(x => x.GivenName).HasMaxLength(100);
            e.Property(x => x.FamilyName).HasMaxLength(100);
            e.Property(x => x.PenName).HasMaxLength(150);
        });
        b.Entity<Edition>(e => {
            e.ToTable("editions", t => {
                t.HasCheckConstraint("ck_edition_title", "length(trim(title)) > 0");
                t.HasCheckConstraint("ck_edition_language", "length(trim(language)) BETWEEN 2 AND 10");
                t.HasCheckConstraint("ck_edition_year", "publication_year BETWEEN 1450 AND 2100");
            });
            e.Property(x => x.Title).HasMaxLength(300);
            e.Property(x => x.Language).HasMaxLength(10);
            e.HasIndex(x => x.Title);
        });
        b.Entity<Authorship>(e => {
            e.ToTable("authorships");
            e.HasKey(x => new { x.AuthorId, x.EditionId });
            e.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Edition).WithMany(x => x.Authorships).HasForeignKey(x => x.EditionId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Copy>(e => {
            e.ToTable("copies", t => t.HasCheckConstraint("ck_copy_number", "inventory_number > 0"));
            e.HasKey(x => x.InventoryNumber);
            e.Property(x => x.InventoryNumber).ValueGeneratedNever();
            e.HasOne(x => x.Edition).WithMany(x => x.Copies).HasForeignKey(x => x.EditionId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<Reader>(e => {
            e.ToTable("readers", t => {
                t.HasCheckConstraint("ck_reader_name", "length(trim(given_name)) > 0 AND length(trim(family_name)) > 0");
                t.HasCheckConstraint("ck_reader_phone", "phone ~ '^\\+380[0-9]{9}$'");
            });
            e.Property(x => x.GivenName).HasMaxLength(100);
            e.Property(x => x.FamilyName).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(13);
            e.HasIndex(x => new { x.FamilyName, x.GivenName });
        });
        b.Entity<Loan>(e => {
            e.ToTable("loans", t => {
                t.HasCheckConstraint("ck_loan_dates", "due_on >= issued_on AND (returned_on IS NULL OR returned_on >= issued_on)");
            });
            e.HasOne(x => x.Reader).WithMany().HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Copy).WithMany().HasForeignKey(x => x.InventoryNumber).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.InventoryNumber).IsUnique().HasFilter("returned_on IS NULL");
            e.HasIndex(x => new { x.ReaderId, x.IssuedOn });
            e.HasIndex(x => x.DueOn).HasFilter("returned_on IS NULL");
        });
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                property.SetColumnName(System.Text.RegularExpressions.Regex.Replace(property.Name, "([a-z0-9])([A-Z])", "$1_$2").ToLowerInvariant());
    }
}

public class ContextFactory : IDesignTimeDbContextFactory<LibraryContext>
{
    public LibraryContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<LibraryContext>()
        .UseNpgsql(Environment.GetEnvironmentVariable("ConnectionStrings__Library") ?? "Host=localhost;Database=library;Username=library;Password=library_dev").Options);
}
