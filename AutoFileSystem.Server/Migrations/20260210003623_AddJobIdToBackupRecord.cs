using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoFileSystem.Server.Migrations
{
    /// <inheritdoc />
    public partial class AddJobIdToBackupRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "JobId",
                table: "BackupRecords",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "JobId",
                table: "BackupRecords");
        }
    }
}
