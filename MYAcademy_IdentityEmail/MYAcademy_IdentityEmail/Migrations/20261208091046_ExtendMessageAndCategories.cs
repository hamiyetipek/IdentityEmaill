using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MYAcademy_IdentityEmail.Migrations
{
    /// <inheritdoc />
    public partial class ExtendMessageAndCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDeletedByReceiver",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeletedBySender",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDraft",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPermanentlyDeletedByReceiver",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPermanentlyDeletedBySender",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsStarredByReceiver",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsStarredBySender",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReceiverCategoryId",
                table: "Messages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SenderCategoryId",
                table: "Messages",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ReceiverCategoryId",
                table: "Messages",
                column: "ReceiverCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderCategoryId",
                table: "Messages",
                column: "SenderCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_ReceiverCategoryId",
                table: "Messages",
                column: "ReceiverCategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_SenderCategoryId",
                table: "Messages",
                column: "SenderCategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Restrict);

            // Mevcut mesajların etiketini alıcı tarafına taşı ve kategorileri 6'ya indir
            migrationBuilder.Sql(@"
                UPDATE Messages SET ReceiverCategoryId = CategoryId;

                UPDATE Messages SET ReceiverCategoryId = 4
                WHERE ReceiverCategoryId IN (5, 6, 8, 9, 10);

                UPDATE Categories SET CategoryName = N'İş'    WHERE CategoryId = 1;
                UPDATE Categories SET CategoryName = N'Diğer' WHERE CategoryId = 4;

                INSERT INTO Categories (CategoryName) VALUES (N'Önemli');
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_SenderCategoryId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_SenderCategoryId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsDeletedByReceiver",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsDeletedBySender",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsDraft",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsPermanentlyDeletedByReceiver",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsPermanentlyDeletedBySender",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsStarredByReceiver",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsStarredBySender",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "SenderCategoryId",
                table: "Messages");
        }
    }
}