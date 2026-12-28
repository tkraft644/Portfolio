using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Portfolio.Data.Migrations
{
    public partial class AddVueExperience : Migration
    {
        private const string OldBioPl =
            "Jestem .NET developerem z {0}-letnim doświadczeniem. Tworzę aplikacje webowe i desktopowe " +
            "w technologii .NET, C#, ASP.NET Core, WPF oraz EF Core. Interesuje mnie wysoka jakość kodu, " +
            "architektura i dobre praktyki. Hobbystycznie interesuję się fotografią oraz motoryzacją off-roadową.";

        private const string NewBioPl =
            "Jestem .NET developerem z {0}-letnim doświadczeniem. Tworzę aplikacje webowe i desktopowe " +
            "w technologii .NET, C#, ASP.NET Core, Vue 3, WPF oraz EF Core. Interesuje mnie wysoka jakość kodu, " +
            "architektura i dobre praktyki. Hobbystycznie interesuję się fotografią oraz motoryzacją off-roadową.";

        private const string OldBioEn =
            "I am a .NET developer with {0} years of experience. I build web and desktop applications " +
            "using .NET, C#, ASP.NET Core, WPF and EF Core. I focus on high code quality, architecture " +
            "and good engineering practices. In my free time I am interested in photography and off-road automotive.";

        private const string NewBioEn =
            "I am a .NET developer with {0} years of experience. I build web and desktop applications " +
            "using .NET, C#, ASP.NET Core, Vue 3, WPF and EF Core. I focus on high code quality, architecture " +
            "and good engineering practices. In my free time I am interested in photography and off-road automotive.";

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                UPDATE [PortfolioProfiles] SET [AboutBioTemplatePl] = N'{NewBioPl}' WHERE [AboutBioTemplatePl] = N'{OldBioPl}';
                UPDATE [PortfolioProfiles] SET [AboutBioTemplateEn] = N'{NewBioEn}' WHERE [AboutBioTemplateEn] = N'{OldBioEn}';
                """);

            migrationBuilder.Sql("""
                UPDATE [PortfolioTechnologies]
                SET [Name] = N'Vue 3'
                WHERE [Name] = N'Angular (SPA)'
                  AND NOT EXISTS (
                      SELECT 1 FROM [PortfolioTechnologies] AS v
                      WHERE v.[ProfileId] = [PortfolioTechnologies].[ProfileId]
                        AND v.[Name] IN (N'Vue', N'Vue 3', N'Vue.js'));

                DELETE FROM [PortfolioTechnologies] WHERE [Name] = N'Angular (SPA)';

                INSERT INTO [PortfolioTechnologies] ([PortfolioProfileId], [ProfileId], [SortOrder], [Name])
                SELECT p.[Id],
                       p.[Id],
                       COALESCE((SELECT MAX(t.[SortOrder]) FROM [PortfolioTechnologies] AS t WHERE t.[ProfileId] = p.[Id]), 0) + 10,
                       N'Vue 3'
                FROM [PortfolioProfiles] AS p
                WHERE NOT EXISTS (
                    SELECT 1 FROM [PortfolioTechnologies] AS v
                    WHERE v.[ProfileId] = p.[Id] AND v.[Name] IN (N'Vue', N'Vue 3', N'Vue.js'));
                """);

            migrationBuilder.Sql("""
                INSERT INTO [PortfolioExperienceResponsibilities] ([PortfolioExperienceId], [SortOrder], [TextPl], [TextEn])
                SELECT e.[Id], 15, N'Tworzenie interfejsów użytkownika w Vue 3', N'Building user interfaces with Vue 3'
                FROM [PortfolioExperience] AS e
                WHERE e.[Company] LIKE N'Vectio%'
                  AND e.[To] IS NULL
                  AND NOT EXISTS (
                      SELECT 1 FROM [PortfolioExperienceResponsibilities] AS r
                      WHERE r.[PortfolioExperienceId] = e.[Id] AND r.[TextEn] LIKE N'%Vue%');
                """);

            migrationBuilder.Sql("""
                INSERT INTO [PortfolioProjectTechnologies] ([PortfolioProjectId], [SortOrder], [Name])
                SELECT p.[Id], 35, N'Vue 3'
                FROM [PortfolioProjects] AS p
                WHERE p.[Company] LIKE N'Vectio%'
                  AND NOT EXISTS (
                      SELECT 1 FROM [PortfolioProjectTechnologies] AS t
                      WHERE t.[PortfolioProjectId] = p.[Id] AND t.[Name] IN (N'Vue', N'Vue 3', N'Vue.js'));
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                UPDATE [PortfolioProfiles] SET [AboutBioTemplatePl] = N'{OldBioPl}' WHERE [AboutBioTemplatePl] = N'{NewBioPl}';
                UPDATE [PortfolioProfiles] SET [AboutBioTemplateEn] = N'{OldBioEn}' WHERE [AboutBioTemplateEn] = N'{NewBioEn}';
                UPDATE [PortfolioTechnologies] SET [Name] = N'Angular (SPA)' WHERE [Name] = N'Vue 3';
                DELETE FROM [PortfolioExperienceResponsibilities] WHERE [TextEn] = N'Building user interfaces with Vue 3';
                DELETE FROM [PortfolioProjectTechnologies] WHERE [Name] = N'Vue 3';
                """);
        }
    }
}
