using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HireFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFunnelObjectsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Applications_OpeningId",
                table: "Applications");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_OpeningId_StudentId_Status",
                table: "Applications",
                columns: new[] { "OpeningId", "StudentId", "Status" });

            migrationBuilder.Sql(@"
CREATE NONCLUSTERED INDEX [IX_Openings_IsActive_PostedAtUtc]
    ON [dbo].[Openings] ([IsActive] ASC, [PostedAtUtc] DESC)
    INCLUDE ([CompanyId], [Title], [Location], [IsRemote], [CompensationAmount], [CompensationCurrency]);
");

            migrationBuilder.Sql(@"
CREATE NONCLUSTERED INDEX [IX_Openings_IsActive_IsRemote_PostedAtUtc]
    ON [dbo].[Openings] ([IsActive] ASC, [IsRemote] ASC, [PostedAtUtc] DESC)
    INCLUDE ([CompanyId], [Title], [Location], [CompensationAmount], [CompensationCurrency]);
");

            migrationBuilder.Sql(@"
CREATE FUNCTION [dbo].[fn_SkillOverlap]
(
    @ProfileId UNIQUEIDENTIFIER,
    @OpeningId UNIQUEIDENTIFIER
)
RETURNS DECIMAL(5, 4)
AS
BEGIN
    DECLARE @RequiredCount INT;
    DECLARE @MatchedCount INT;

    SELECT @RequiredCount = COUNT(*)
    FROM [dbo].[OpeningRequiredSkills] AS ors
    WHERE ors.[OpeningId] = @OpeningId;

    IF @RequiredCount IS NULL OR @RequiredCount = 0
    BEGIN
        RETURN CAST(0.0000 AS DECIMAL(5, 4));
    END;

    SELECT @MatchedCount = COUNT(DISTINCT ors.[StandardName])
    FROM [dbo].[OpeningRequiredSkills] AS ors
    INNER JOIN [dbo].[Skills] AS s
        ON s.[StandardName] = ors.[StandardName]
    INNER JOIN [dbo].[ProfileSkills] AS ps
        ON ps.[SkillId] = s.[Id]
       AND ps.[ProfileId] = @ProfileId
    WHERE ors.[OpeningId] = @OpeningId;

    RETURN CAST(CAST(@MatchedCount AS DECIMAL(10, 4)) / @RequiredCount AS DECIMAL(5, 4));
END;
");

            migrationBuilder.Sql(@"
CREATE VIEW [dbo].[vw_ApplicationFunnel]
AS
SELECT
    s.[Id] AS StudentId,
    s.[FullName] AS StudentName,
    c.[Id] AS CompanyId,
    c.[Name] AS CompanyName,
    COUNT(*) AS TotalApplications,
    SUM(CASE WHEN a.[Status] = N'Saved' THEN 1 ELSE 0 END) AS SavedCount,
    SUM(CASE WHEN a.[Status] = N'Applied' THEN 1 ELSE 0 END) AS AppliedCount,
    SUM(CASE WHEN a.[Status] = N'Screening' THEN 1 ELSE 0 END) AS ScreeningCount,
    SUM(CASE WHEN a.[Status] = N'Interview' THEN 1 ELSE 0 END) AS InterviewCount,
    SUM(CASE WHEN a.[Status] = N'Offer' THEN 1 ELSE 0 END) AS OfferCount,
    SUM(CASE WHEN a.[Status] = N'Rejected' THEN 1 ELSE 0 END) AS RejectedCount,
    SUM(CASE WHEN a.[Status] = N'Withdrawn' THEN 1 ELSE 0 END) AS WithdrawnCount
FROM [dbo].[Applications] AS a
INNER JOIN [dbo].[Students] AS s
    ON s.[Id] = a.[StudentId]
INNER JOIN [dbo].[Openings] AS o
    ON o.[Id] = a.[OpeningId]
INNER JOIN [dbo].[Companies] AS c
    ON c.[Id] = o.[CompanyId]
GROUP BY
    s.[Id],
    s.[FullName],
    c.[Id],
    c.[Name];
");

            migrationBuilder.Sql(@"
CREATE PROCEDURE [dbo].[sp_WeeklyPlanCandidates]
    @StudentId UNIQUEIDENTIFIER,
    @TopN INT = 25,
    @Location NVARCHAR(200) = NULL,
    @RemoteOnly BIT = NULL,
    @MinCompensation DECIMAL(18, 2) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @TopN IS NULL OR @TopN < 1
    BEGIN
        SET @TopN = 25;
    END;

    DECLARE @ProfileId UNIQUEIDENTIFIER;

    SELECT @ProfileId = p.[Id]
    FROM [dbo].[Profiles] AS p
    WHERE p.[StudentId] = @StudentId;

    SELECT TOP (@TopN)
        o.[Id] AS OpeningId,
        o.[CompanyId],
        c.[Name] AS CompanyName,
        o.[Title],
        o.[Location],
        o.[IsRemote],
        o.[CompensationAmount],
        o.[CompensationCurrency],
        o.[PostedAtUtc],
        CASE
            WHEN @ProfileId IS NULL THEN CAST(0.0000 AS DECIMAL(5, 4))
            ELSE [dbo].[fn_SkillOverlap](@ProfileId, o.[Id])
        END AS SkillOverlap
    FROM [dbo].[Openings] AS o
    INNER JOIN [dbo].[Companies] AS c
        ON c.[Id] = o.[CompanyId]
    WHERE o.[IsActive] = 1
      AND (@Location IS NULL OR o.[Location] = @Location)
      AND (@RemoteOnly IS NULL OR o.[IsRemote] = @RemoteOnly)
      AND (@MinCompensation IS NULL OR o.[CompensationAmount] >= @MinCompensation)
      AND NOT EXISTS (
          SELECT 1
          FROM [dbo].[Applications] AS a
          WHERE a.[StudentId] = @StudentId
            AND a.[OpeningId] = o.[Id]
      )
    ORDER BY
        SkillOverlap DESC,
        o.[PostedAtUtc] DESC,
        o.[Id] ASC
    OPTION (RECOMPILE);
END;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[sp_WeeklyPlanCandidates];");
            migrationBuilder.Sql("DROP VIEW IF EXISTS [dbo].[vw_ApplicationFunnel];");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS [dbo].[fn_SkillOverlap];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_Openings_IsActive_IsRemote_PostedAtUtc] ON [dbo].[Openings];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_Openings_IsActive_PostedAtUtc] ON [dbo].[Openings];");

            migrationBuilder.DropIndex(
                name: "IX_Applications_OpeningId_StudentId_Status",
                table: "Applications");

            migrationBuilder.CreateIndex(
                name: "IX_Applications_OpeningId",
                table: "Applications",
                column: "OpeningId");
        }
    }
}