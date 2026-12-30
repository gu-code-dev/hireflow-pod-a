# HireFlow Query Plans - Before & After Indexing (Issue #7)

This document captures the real SQL Server 2022 (`mcr.microsoft.com/mssql/server:2022-latest`) execution plans (`SET SHOWPLAN_TEXT ON`) and live IO/timing metrics (`SET STATISTICS IO, TIME ON`) on the deterministic **Seed 42** dataset (`300` students, `300` profiles, `1,756` profile skills, `1,000` openings, `4,840` required skills, `4,500` applications) before and after migration `20261230144513_AddFunnelObjectsAndIndexes`.

## Summary of Indexes & Database Objects Added

| Object / Index | Type | Purpose |
| :--- | :--- | :--- |
| `IX_Openings_IsActive_PostedAtUtc` | Covering Nonclustered Index | Eliminates `Clustered Index Scan` and `Sort (TOP 25)` when fetching active candidate openings ordered newest first. |
| `IX_Openings_IsActive_IsRemote_PostedAtUtc` | Covering Nonclustered Index | Serves remote-filtered candidate searches (`IsActive = 1 AND IsRemote = 1`) via a single `Index Seek` with zero sort. |
| `IX_Applications_OpeningId_StudentId_Status` | Covering Nonclustered Index | Replaces single-column `IX_Applications_OpeningId` so company funnel aggregations read narrow index pages instead of scanning `PK_Applications`. |
| `dbo.fn_SkillOverlap(@ProfileId, @OpeningId)` | Scalar Function | Computes canonical matched-skill ratio (`DECIMAL(5,4)`) using seeks on `UX_OpeningRequiredSkills_OpeningId_StandardName` and `PK_ProfileSkills`. |
| `dbo.vw_ApplicationFunnel` | View | Shared student-by-company funnel counts (`Total`, `Saved`, `Applied`, `Screening`, `Interview`, `Offer`, `Rejected`, `Withdrawn`). |
| `dbo.sp_WeeklyPlanCandidates` | Stored Procedure | Returns top unapplied active openings for a student, filtered by preferences and ranked by `fn_SkillOverlap` and recency. |

---

## Query 1: Weekly Plan Candidate Openings (Active & Unapplied)

### SQL
```sql
DECLARE @StudentId UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000000';

SELECT TOP (25)
    o.Id, o.CompanyId, o.Title, o.Location, o.IsRemote, o.CompensationAmount, o.PostedAtUtc
FROM dbo.Openings AS o
WHERE o.IsActive = 1
  AND NOT EXISTS (
      SELECT 1 FROM dbo.Applications AS a
      WHERE a.StudentId = @StudentId AND a.OpeningId = o.Id
  )
ORDER BY o.PostedAtUtc DESC;
```

### Before (InitialCreate Indexes Only)
- **Bottleneck:** `Clustered Index Scan` across `Openings.PK_Openings` plus a blocking `Sort(TOP 25)` on `PostedAtUtc DESC`.

```text
  |--Sort(TOP 25, ORDER BY:([o].[PostedAtUtc] DESC))
       |--Merge Join(Left Anti Semi Join, MERGE:([o].[Id])=([a].[OpeningId]))
            |--Clustered Index Scan(OBJECT:([HireFlow].[dbo].[Openings].[PK_Openings] AS [o]), WHERE:([o].[IsActive]=(1)) ORDERED FORWARD)
            |--Index Seek(OBJECT:([HireFlow].[dbo].[Applications].[UX_Applications_StudentId_OpeningId] AS [a]), SEEK:([a].[StudentId]=[@StudentId]) ORDERED FORWARD)
```

### Index Added
```sql
CREATE NONCLUSTERED INDEX [IX_Openings_IsActive_PostedAtUtc]
    ON [dbo].[Openings] ([IsActive] ASC, [PostedAtUtc] DESC)
    INCLUDE ([CompanyId], [Title], [Location], [IsRemote], [CompensationAmount], [CompensationCurrency]);
```

### After
- **Improvement:** Both tables now use **Index Seeks**, and the `Sort` operator is **completely eliminated** because `IX_Openings_IsActive_PostedAtUtc` is pre-ordered by `PostedAtUtc DESC` and covers all projected columns (zero Key Lookups).

```text
  |--Top(TOP EXPRESSION:((25)))
       |--Nested Loops(Left Anti Semi Join, WHERE:([a].[OpeningId]=[o].[Id]))
            |--Index Seek(OBJECT:([HireFlow].[dbo].[Openings].[IX_Openings_IsActive_PostedAtUtc] AS [o]), SEEK:([o].[IsActive]=(1)) ORDERED FORWARD)
            |--Index Seek(OBJECT:([HireFlow].[dbo].[Applications].[UX_Applications_StudentId_OpeningId] AS [a]), SEEK:([a].[StudentId]=[@StudentId]) ORDERED FORWARD)
```

---

## Query 2: Application Funnel by Student & Company (`vw_ApplicationFunnel`)

### SQL
```sql
DECLARE @CompanyId UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000000';

SELECT
    a.StudentId,
    o.CompanyId,
    COUNT(*) AS TotalApplications,
    SUM(CASE WHEN a.Status = 'Applied' THEN 1 ELSE 0 END) AS AppliedCount,
    SUM(CASE WHEN a.Status = 'Screening' THEN 1 ELSE 0 END) AS ScreeningCount,
    SUM(CASE WHEN a.Status = 'Interview' THEN 1 ELSE 0 END) AS InterviewCount,
    SUM(CASE WHEN a.Status = 'Offer' THEN 1 ELSE 0 END) AS OfferCount
FROM dbo.Applications AS a
INNER JOIN dbo.Openings AS o ON o.Id = a.OpeningId
WHERE o.CompanyId = @CompanyId
GROUP BY a.StudentId, o.CompanyId;
```

### Before
- **Bottleneck:** Full `Clustered Index Scan` on `Applications.PK_Applications` because `IX_Applications_OpeningId` did not cover `StudentId` or `Status`.

```text
  |--Compute Scalar
       |--Hash Match(Aggregate, HASH:([a].[StudentId]))
            |--Hash Match(Inner Join, HASH:([o].[Id])=([a].[OpeningId]))
                 |--Index Seek(OBJECT:([HireFlow].[dbo].[Openings].[IX_Openings_CompanyId] AS [o]), SEEK:([o].[CompanyId]=[@CompanyId]) ORDERED FORWARD)
                 |--Compute Scalar
                      |--Clustered Index Scan(OBJECT:([HireFlow].[dbo].[Applications].[PK_Applications] AS [a]))
```

### Index Added
```sql
DROP INDEX [IX_Applications_OpeningId] ON [dbo].[Applications];
CREATE INDEX [IX_Applications_OpeningId_StudentId_Status]
    ON [dbo].[Applications] ([OpeningId], [StudentId], [Status]);
```

### After
- **Improvement:** `PK_Applications` Clustered Index Scan is eliminated. SQL Server uses `Index Seek` on `IX_Openings_CompanyId` joined with the narrow covering index `IX_Applications_OpeningId_StudentId_Status` and a `Stream Aggregate`.
- **Live Runtime (`SELECT * FROM dbo.vw_ApplicationFunnel WHERE CompanyId = @CompanyId`):** `211` rows returned in **5 ms elapsed** (`8 ms` CPU; `Openings`: 2 logical reads, `Companies`: 2 logical reads, `Students`: 10 logical reads).

```text
  |--Compute Scalar
       |--Stream Aggregate(GROUP BY:([a].[StudentId]))
            |--Sort(ORDER BY:([a].[StudentId] ASC))
                 |--Merge Join(Inner Join, MERGE:([o].[Id])=([a].[OpeningId]))
                      |--Index Seek(OBJECT:([HireFlow].[dbo].[Openings].[IX_Openings_CompanyId] AS [o]), SEEK:([o].[CompanyId]=[@CompanyId]) ORDERED FORWARD)
                      |--Compute Scalar
                           |--Index Scan(OBJECT:([HireFlow].[dbo].[Applications].[IX_Applications_OpeningId_StudentId_Status] AS [a]), ORDERED FORWARD)
```

---

## Query 3: Active Remote Openings Filtered by Minimum Compensation

### SQL
```sql
SELECT TOP (25)
    o.Id, o.CompanyId, o.Title, o.Location, o.IsRemote, o.CompensationAmount, o.PostedAtUtc
FROM dbo.Openings AS o
WHERE o.IsActive = 1 AND o.IsRemote = 1 AND o.CompensationAmount >= 1000000
ORDER BY o.PostedAtUtc DESC;
```

### Before
- **Bottleneck:** Full `Clustered Index Scan` on `Openings.PK_Openings` followed by a `Sort(TOP 25)`.

```text
  |--Sort(TOP 25, ORDER BY:([o].[PostedAtUtc] DESC))
       |--Clustered Index Scan(OBJECT:([HireFlow].[dbo].[Openings].[PK_Openings] AS [o]), WHERE:([o].[IsActive]=(1) AND [o].[IsRemote]=(1) AND [o].[CompensationAmount]>=(1000000.00)))
```

### Index Added
```sql
CREATE NONCLUSTERED INDEX [IX_Openings_IsActive_IsRemote_PostedAtUtc]
    ON [dbo].[Openings] ([IsActive] ASC, [IsRemote] ASC, [PostedAtUtc] DESC)
    INCLUDE ([CompanyId], [Title], [Location], [CompensationAmount], [CompensationCurrency]);
```

### After
- **Improvement:** Single covering **Index Seek** on `(IsActive = 1 AND IsRemote = 1)` already ordered by `PostedAtUtc DESC` - zero sort, zero key lookups.

```text
  |--Top(TOP EXPRESSION:((25)))
       |--Index Seek(OBJECT:([HireFlow].[dbo].[Openings].[IX_Openings_IsActive_IsRemote_PostedAtUtc] AS [o]), SEEK:([o].[IsActive]=(1) AND [o].[IsRemote]=(1)), WHERE:([o].[CompensationAmount]>=(1000000.00)) ORDERED FORWARD)
```

---

## Query 4: Stored Procedure & Scalar Function Execution Plan (`sp_WeeklyPlanCandidates` + `fn_SkillOverlap`)

### SQL
```sql
DECLARE @StudentId UNIQUEIDENTIFIER = '322369A9-F072-4A10-AC26-CCC82760B81D';
EXEC dbo.sp_WeeklyPlanCandidates @StudentId = @StudentId, @TopN = 25, @RemoteOnly = 1;
```

### Captured Plan Summary (All Core Lookups Use Index Seeks)
1. **Profile lookup:** `Index Seek` on `Profiles.UX_Profiles_StudentId`.
2. **Candidate selection:** `Index Seek` on `Openings.IX_Openings_IsActive_PostedAtUtc` anti-joined against `Index Seek` on `Applications.UX_Applications_StudentId_OpeningId`.
3. **`dbo.fn_SkillOverlap` required-skill count:** `Index Seek` on `OpeningRequiredSkills.UX_OpeningRequiredSkills_OpeningId_StandardName`.
4. **`dbo.fn_SkillOverlap` matched-skill count:** `Clustered Index Seek` on `ProfileSkills.PK_ProfileSkills` and `Index Seek` on `OpeningRequiredSkills.UX_OpeningRequiredSkills_OpeningId_StandardName`.

```text
-- Profile resolution
  |--Index Seek(OBJECT:([HireFlow].[dbo].[Profiles].[UX_Profiles_StudentId] AS [p]), SEEK:([p].[StudentId]=[@StudentId]) ORDERED FORWARD)

-- Candidate retrieval & anti-join
  |--Sort(TOP 25, ORDER BY:([SkillOverlap] DESC, [o].[PostedAtUtc] DESC, [o].[Id] ASC))
       |--Compute Scalar(DEFINE:([SkillOverlap]=[HireFlow].[dbo].[fn_SkillOverlap](@ProfileId, [o].[Id])))
            |--Hash Match(Inner Join, HASH:([c].[Id])=([o].[CompanyId]))
                 |--Clustered Index Scan(OBJECT:([HireFlow].[dbo].[Companies].[PK_Companies] AS [c])) -- 14 rows
                 |--Hash Match(Right Anti Semi Join, HASH:([a].[OpeningId])=([o].[Id]))
                      |--Index Seek(OBJECT:([HireFlow].[dbo].[Applications].[UX_Applications_StudentId_OpeningId] AS [a]), SEEK:([a].[StudentId]=@StudentId) ORDERED FORWARD)
                      |--Index Seek(OBJECT:([HireFlow].[dbo].[Openings].[IX_Openings_IsActive_PostedAtUtc] AS [o]), SEEK:([o].[IsActive]=(1)) ORDERED FORWARD)

-- Inside dbo.fn_SkillOverlap
  |--Index Seek(OBJECT:([HireFlow].[dbo].[OpeningRequiredSkills].[UX_OpeningRequiredSkills_OpeningId_StandardName] AS [ors]), SEEK:([ors].[OpeningId]=[@OpeningId]) ORDERED FORWARD)
  |--Clustered Index Seek(OBJECT:([HireFlow].[dbo].[ProfileSkills].[PK_ProfileSkills] AS [ps]), SEEK:([ps].[ProfileId]=[@ProfileId] AND [ps].[SkillId]=[s].[Id]) ORDERED FORWARD)
  |--Index Seek(OBJECT:([HireFlow].[dbo].[OpeningRequiredSkills].[UX_OpeningRequiredSkills_OpeningId_StandardName] AS [ors]), SEEK:([ors].[OpeningId]=[@OpeningId] AND [ors].[StandardName]=[s].[StandardName]) ORDERED FORWARD)
```

### Live IO Statistics (`EXEC dbo.sp_WeeklyPlanCandidates @StudentId, @TopN = 25, @RemoteOnly = 1`)
- `Profiles`: **2 logical reads**
- `Applications`: **2 logical reads**
- `Openings`: **11 logical reads**
- `Companies`: **2 logical reads** (`14` rows total)
- Elapsed time: **60 ms** (including scalar skill-overlap evaluation across candidate openings)

---

## How to Reproduce Locally

```bash
docker compose --profile infra up -d
dotnet ef database update --project src/HireFlow.Infrastructure --startup-project src/HireFlow.Api

docker compose exec sqlserver /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -d "$DB_NAME" \
  -Q "SET SHOWPLAN_TEXT ON; GO EXEC dbo.sp_WeeklyPlanCandidates @StudentId = '322369A9-F072-4A10-AC26-CCC82760B81D', @TopN = 25, @RemoteOnly = 1; GO SET SHOWPLAN_TEXT OFF;"
```
