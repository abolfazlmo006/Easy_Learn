using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Easy_Learn.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MoveSeedOutOfModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty.
            //
            // Removing the HasData seed from the model makes EF scaffold DeleteData for the
            // seeded admin user, teacher profile, roles and user-role links. Those rows exist
            // in real databases and must not be deleted, so the DeleteData operations were
            // removed. The model snapshot is still updated (the model no longer declares seed
            // data); seeding is now the runtime job of EasyLearnSeeder.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: the matching InsertData operations from the scaffolded
            // Down were removed as well, so reverting this migration never re-inserts the
            // hardcoded credentials or pinned stamps.
        }
    }
}
