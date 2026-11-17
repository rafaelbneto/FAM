using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FAM.Infra.Data.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CatalogoVendedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AceitaEncomendas",
                table: "Loja",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ExibirEmail",
                table: "Loja",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ExibirInstagram",
                table: "Loja",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ExibirPinterest",
                table: "Loja",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ExibirWhatsApp",
                table: "Loja",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Pinterest",
                table: "Loja",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Versao",
                table: "Loja",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.Sql("""
                UPDATE [Loja]
                SET [ExibirWhatsApp] = CASE WHEN NULLIF(TRIM([WhatsApp]), '') IS NULL THEN 0 ELSE 1 END,
                    [ExibirInstagram] = CASE WHEN NULLIF(TRIM([Instagram]), '') IS NULL THEN 0 ELSE 1 END,
                    [ExibirEmail] = CASE WHEN NULLIF(TRIM([EmailPublico]), '') IS NULL THEN 0 ELSE 1 END;
                """);

            migrationBuilder.CreateTable(
                name: "Produto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nome = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    Categoria = table.Column<int>(type: "int", nullable: false),
                    Preco = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    Disponibilidade = table.Column<int>(type: "int", nullable: false),
                    Personalizavel = table.Column<bool>(type: "bit", nullable: false),
                    Publicado = table.Column<bool>(type: "bit", nullable: false),
                    Versao = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Produto", x => x.Id);
                    table.CheckConstraint("CK_Produto_Preco", "[Preco] BETWEEN 0.01 AND 999999.99");
                    table.ForeignKey(
                        name: "FK_Produto_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FotoProduto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProdutoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ordem = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FotoProduto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FotoProduto_Produto_ProdutoId",
                        column: x => x.ProdutoId,
                        principalTable: "Produto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FotoProduto_ProdutoId",
                table: "FotoProduto",
                column: "ProdutoId");

            migrationBuilder.CreateIndex(
                name: "IX_Produto_LojaId",
                table: "Produto",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_Produto_Publicado_Nome",
                table: "Produto",
                columns: new[] { "Publicado", "Nome" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FotoProduto");

            migrationBuilder.DropTable(
                name: "Produto");

            migrationBuilder.DropColumn(
                name: "AceitaEncomendas",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "ExibirEmail",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "ExibirInstagram",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "ExibirPinterest",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "ExibirWhatsApp",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "Pinterest",
                table: "Loja");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "Loja");
        }
    }
}
