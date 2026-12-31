using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Portfolio.Data.Entities;
using Portfolio.Models;

namespace Portfolio.Controllers;

[Route("api/admin/content")]
public class AdminProjectsController : AdminApiControllerBase
{
    private const int TechnologyNameLimit = 120;

    [HttpGet("projects")]
    public async Task<IActionResult> Projects(CancellationToken cancellationToken)
    {
        var items = await Db.Projects
            .AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .Select(x => new AdminProjectListItem
            {
                Id = x.Id,
                Title = x.TitlePl,
                Company = x.Company,
                TechnologiesCount = x.Technologies.Count
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("projects/{id:int}")]
    public async Task<IActionResult> Project(int id, CancellationToken cancellationToken)
    {
        var project = await Db.Projects
            .AsNoTracking()
            .Include(x => x.Technologies)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return project is null
            ? NotFound()
            : Ok(new AdminProjectEditViewModel
            {
                Company = project.Company,
                TitlePl = project.TitlePl,
                TitleEn = project.TitleEn,
                DescriptionPl = project.DescriptionPl,
                DescriptionEn = project.DescriptionEn,
                Technologies = string.Join("\n", project.Technologies.OrderBy(x => x.SortOrder).Select(x => x.Name))
            });
    }

    [HttpPost("projects")]
    public Task<IActionResult> CreateProject(AdminProjectEditViewModel model, CancellationToken cancellationToken) =>
        SaveProject(null, model, cancellationToken);

    [HttpPut("projects/{id:int}")]
    public Task<IActionResult> UpdateProject(int id, AdminProjectEditViewModel model, CancellationToken cancellationToken) =>
        SaveProject(id, model, cancellationToken);

    [HttpDelete("projects/{id:int}")]
    public async Task<IActionResult> DeleteProject(int id, CancellationToken cancellationToken)
    {
        var project = await Db.Projects
            .Include(x => x.Technologies)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        Db.Projects.Remove(project);
        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("projects/order")]
    public async Task<IActionResult> OrderProjects(AdminOrderViewModel model, CancellationToken cancellationToken)
    {
        var projects = await Db.Projects.ToDictionaryAsync(x => x.Id, cancellationToken);
        return await Reorder(projects, model.Ids, (project, sortOrder) => project.SortOrder = sortOrder, cancellationToken);
    }

    [HttpGet("challenges")]
    public async Task<IActionResult> Challenges(CancellationToken cancellationToken)
    {
        var items = await Db.Challenges
            .AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .Select(x => new AdminProjectListItem { Id = x.Id, Title = x.TitlePl })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("challenges/{id:int}")]
    public async Task<IActionResult> Challenge(int id, CancellationToken cancellationToken)
    {
        var challenge = await Db.Challenges.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return challenge is null
            ? NotFound()
            : Ok(new AdminChallengeEditViewModel
            {
                TitlePl = challenge.TitlePl,
                TitleEn = challenge.TitleEn,
                DescriptionPl = challenge.DescriptionPl,
                DescriptionEn = challenge.DescriptionEn
            });
    }

    [HttpPost("challenges")]
    public Task<IActionResult> CreateChallenge(AdminChallengeEditViewModel model, CancellationToken cancellationToken) =>
        SaveChallenge(null, model, cancellationToken);

    [HttpPut("challenges/{id:int}")]
    public Task<IActionResult> UpdateChallenge(int id, AdminChallengeEditViewModel model, CancellationToken cancellationToken) =>
        SaveChallenge(id, model, cancellationToken);

    [HttpDelete("challenges/{id:int}")]
    public async Task<IActionResult> DeleteChallenge(int id, CancellationToken cancellationToken)
    {
        var challenge = await Db.Challenges.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (challenge is null)
        {
            return NotFound();
        }

        Db.Challenges.Remove(challenge);
        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPut("challenges/order")]
    public async Task<IActionResult> OrderChallenges(AdminOrderViewModel model, CancellationToken cancellationToken)
    {
        var challenges = await Db.Challenges.ToDictionaryAsync(x => x.Id, cancellationToken);
        return await Reorder(challenges, model.Ids, (challenge, sortOrder) => challenge.SortOrder = sortOrder, cancellationToken);
    }

    private async Task<IActionResult> SaveProject(int? id, AdminProjectEditViewModel model, CancellationToken cancellationToken)
    {
        var technologies = (model.Technologies ?? string.Empty)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (technologies.Any(name => name.Length > TechnologyNameLimit))
        {
            ModelState.AddModelError(nameof(model.Technologies), $"Nazwa technologii może mieć najwyżej {TechnologyNameLimit} znaków.");
            return ValidationProblem(ModelState);
        }

        PortfolioProjectEntity? project;
        if (id is null)
        {
            var profile = await Db.Profiles.SingleAsync(cancellationToken);
            var lastSortOrder = await Db.Projects.MaxAsync(x => (int?)x.SortOrder, cancellationToken) ?? 0;

            project = new PortfolioProjectEntity { Profile = profile, SortOrder = lastSortOrder + 10 };
            Db.Projects.Add(project);
        }
        else
        {
            project = await Db.Projects
                .Include(x => x.Technologies)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (project is null)
            {
                return NotFound();
            }
        }

        project.Company = model.Company.Trim();
        project.TitlePl = model.TitlePl.Trim();
        project.TitleEn = model.TitleEn.Trim();
        project.DescriptionPl = model.DescriptionPl.Trim();
        project.DescriptionEn = model.DescriptionEn.Trim();

        project.Technologies.Clear();
        foreach (var (name, index) in technologies.Select((name, index) => (name, index)))
        {
            project.Technologies.Add(new PortfolioProjectTechnologyEntity
            {
                Project = project,
                SortOrder = (index + 1) * 10,
                Name = name
            });
        }

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<IActionResult> SaveChallenge(int? id, AdminChallengeEditViewModel model, CancellationToken cancellationToken)
    {
        PortfolioChallengeEntity? challenge;
        if (id is null)
        {
            var profile = await Db.Profiles.SingleAsync(cancellationToken);
            var lastSortOrder = await Db.Challenges.MaxAsync(x => (int?)x.SortOrder, cancellationToken) ?? 0;

            challenge = new PortfolioChallengeEntity { Profile = profile, SortOrder = lastSortOrder + 10 };
            Db.Challenges.Add(challenge);
        }
        else
        {
            challenge = await Db.Challenges.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (challenge is null)
            {
                return NotFound();
            }
        }

        challenge.TitlePl = model.TitlePl.Trim();
        challenge.TitleEn = model.TitleEn.Trim();
        challenge.DescriptionPl = model.DescriptionPl.Trim();
        challenge.DescriptionEn = model.DescriptionEn.Trim();

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<IActionResult> Reorder<T>(
        Dictionary<int, T> items,
        List<int> ids,
        Action<T, int> setSortOrder,
        CancellationToken cancellationToken)
    {
        if (ids.Count != items.Count || ids.Distinct().Count() != ids.Count || !ids.All(items.ContainsKey))
        {
            ModelState.AddModelError(nameof(AdminOrderViewModel.Ids), "Lista zmieniła się w międzyczasie. Odśwież stronę.");
            return ValidationProblem(ModelState);
        }

        foreach (var (id, index) in ids.Select((id, index) => (id, index)))
        {
            setSortOrder(items[id], (index + 1) * 10);
        }

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
