using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Movie.Migrations
{
    /// <inheritdoc />
    public partial class IndexesAdded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Comments_MovieId",
                table: "Comments");

            migrationBuilder.CreateIndex(
                name: "IX_ProducerCompanies_TmdbId",
                table: "ProducerCompanies",
                column: "TmdbId");

            migrationBuilder.CreateIndex(
                name: "IX_Movies_TmdbId",
                table: "Movies",
                column: "TmdbId");

            migrationBuilder.CreateIndex(
                name: "IX_Movies_Views_Title_CreatedAt_Id",
                table: "Movies",
                columns: new[] { "Views", "Title", "CreatedAt", "Id" },
                descending: new[] { true, false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Directors_Name_Id",
                table: "Directors",
                columns: new[] { "Name", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Directors_TmdbId",
                table: "Directors",
                column: "TmdbId");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_MovieId_ParentCommentId_CreatedAt_Id",
                table: "Comments",
                columns: new[] { "MovieId", "ParentCommentId", "CreatedAt", "Id" },
                descending: new[] { false, false, true, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProducerCompanies_TmdbId",
                table: "ProducerCompanies");

            migrationBuilder.DropIndex(
                name: "IX_Movies_TmdbId",
                table: "Movies");

            migrationBuilder.DropIndex(
                name: "IX_Movies_Views_Title_CreatedAt_Id",
                table: "Movies");

            migrationBuilder.DropIndex(
                name: "IX_Directors_Name_Id",
                table: "Directors");

            migrationBuilder.DropIndex(
                name: "IX_Directors_TmdbId",
                table: "Directors");

            migrationBuilder.DropIndex(
                name: "IX_Comments_MovieId_ParentCommentId_CreatedAt_Id",
                table: "Comments");

            migrationBuilder.CreateIndex(
                name: "IX_Comments_MovieId",
                table: "Comments",
                column: "MovieId");
        }
    }
}
