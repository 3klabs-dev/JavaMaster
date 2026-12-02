using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JavaMaster.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemovePractice2AndTestContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // These questions were added for Practice 2 and Test 1. Those
            // pages are removed for now, so clear the seeded rows too.
            migrationBuilder.Sql(@"
DELETE qa FROM [QuestionAttempts] qa
INNER JOIN [Questions] q ON q.[Id] = qa.[QuestionId]
WHERE q.[Code] LIKE 'java-basics-2.%' OR q.[Code] LIKE 'intro-test.%';

DELETE nq FROM [NodeQuestions] nq
INNER JOIN [Questions] q ON q.[Id] = nq.[QuestionId]
WHERE q.[Code] LIKE 'java-basics-2.%' OR q.[Code] LIKE 'intro-test.%';

DELETE FROM [Questions]
WHERE [Code] LIKE 'java-basics-2.%' OR [Code] LIKE 'intro-test.%';
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
