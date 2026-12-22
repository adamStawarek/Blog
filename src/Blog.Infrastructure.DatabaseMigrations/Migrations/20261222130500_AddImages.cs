using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Blog.Infrastructure.DatabaseMigrations.Migrations
{
    /// <inheritdoc />
    public partial class AddImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Images",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    AltText = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    BackedUpAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Meta_IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Meta_CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Meta_CreatedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Meta_LastModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Meta_LastModifiedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Images", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Images_FileName",
                schema: "dbo",
                table: "Images",
                column: "FileName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Images_Meta_CreatedDate",
                schema: "dbo",
                table: "Images",
                column: "Meta_CreatedDate",
                descending: new bool[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Images",
                schema: "dbo");
        }
    }
}