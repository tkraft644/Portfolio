using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Portfolio.Data.Entities;
using Portfolio.Models;

namespace Portfolio.Controllers;

[Route("api/admin/content")]
public class AdminContentController : AdminApiControllerBase
{
    [HttpGet("profile")]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var profile = await Db.Profiles.AsNoTracking().SingleAsync(cancellationToken);
        return Ok(new AdminProfileEditViewModel
        {
            Name = profile.Name,
            Role = profile.Role,
            ExperienceStartDate = profile.ExperienceStartDate,
            HeroBackgroundUrl = profile.HeroBackgroundUrl,
            ContactEmail = profile.ContactEmail,
            ContactPhone = profile.ContactPhone,
            AboutBioTemplatePl = profile.AboutBioTemplatePl,
            AboutBioTemplateEn = profile.AboutBioTemplateEn
        });
    }

    [HttpPut("profile")]
    public async Task<IActionResult> SaveProfile(AdminProfileEditViewModel model, CancellationToken cancellationToken)
    {
        if (!model.AboutBioTemplatePl.Contains("{0}", StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.AboutBioTemplatePl), "Szablon bio musi zawierać {0} (liczba lat doświadczenia).");
        }

        if (!model.AboutBioTemplateEn.Contains("{0}", StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.AboutBioTemplateEn), "Szablon bio musi zawierać {0} (years of experience).");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var profile = await Db.Profiles.SingleAsync(cancellationToken);
        profile.Name = model.Name.Trim();
        profile.Role = model.Role.Trim();
        profile.ExperienceStartDate = model.ExperienceStartDate.Date;
        profile.HeroBackgroundUrl = model.HeroBackgroundUrl.Trim();
        profile.ContactEmail = model.ContactEmail.Trim();
        profile.ContactPhone = model.ContactPhone.Trim();
        profile.AboutBioTemplatePl = model.AboutBioTemplatePl.Trim();
        profile.AboutBioTemplateEn = model.AboutBioTemplateEn.Trim();

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("technologies")]
    public async Task<IActionResult> Technologies(CancellationToken cancellationToken)
    {
        var profile = await Db.Profiles.AsNoTracking().Include(x => x.Technologies).SingleAsync(cancellationToken);
        return Ok(Lines(profile.Technologies.OrderBy(x => x.SortOrder).Select(x => x.Name)));
    }

    [HttpPut("technologies")]
    public async Task<IActionResult> SaveTechnologies(AdminTextAreaEditViewModel model, CancellationToken cancellationToken)
    {
        var parsed = SplitLines(model.Items).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var profile = await Db.Profiles.Include(x => x.Technologies).SingleAsync(cancellationToken);

        profile.Technologies.Clear();
        foreach (var (name, index) in parsed.Select((name, index) => (name, index)))
        {
            profile.Technologies.Add(new PortfolioTechnologyEntity
            {
                Profile = profile,
                SortOrder = (index + 1) * 10,
                Name = name
            });
        }

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("social-links")]
    public async Task<IActionResult> SocialLinks(CancellationToken cancellationToken)
    {
        var profile = await Db.Profiles.AsNoTracking().Include(x => x.SocialLinks).SingleAsync(cancellationToken);
        return Ok(Lines(profile.SocialLinks.OrderBy(x => x.SortOrder).Select(x => $"{x.Name} | {x.Url}")));
    }

    [HttpPut("social-links")]
    public async Task<IActionResult> SaveSocialLinks(AdminTextAreaEditViewModel model, CancellationToken cancellationToken)
    {
        var parsed = SplitLines(model.Items)
            .Select(line => line.Split('|', 2, StringSplitOptions.TrimEntries))
            .Where(parts => parts.Length == 2 && parts[0].Length > 0 && parts[1].Length > 0)
            .ToList();

        if (parsed.Any(parts => !IsWebAddress(parts[1])))
        {
            ModelState.AddModelError(nameof(model.Items), "Adres musi zaczynać się od http:// albo https://.");
            return ValidationProblem(ModelState);
        }

        var profile = await Db.Profiles.Include(x => x.SocialLinks).SingleAsync(cancellationToken);

        profile.SocialLinks.Clear();
        foreach (var (parts, index) in parsed.Select((parts, index) => (parts, index)))
        {
            profile.SocialLinks.Add(new PortfolioSocialLinkEntity
            {
                Profile = profile,
                SortOrder = (index + 1) * 10,
                Name = parts[0],
                Url = parts[1]
            });
        }

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("hobbies")]
    public async Task<IActionResult> Hobbies(CancellationToken cancellationToken)
    {
        var profile = await Db.Profiles.AsNoTracking().Include(x => x.Hobbies).SingleAsync(cancellationToken);
        return Ok(Lines(profile.Hobbies.OrderBy(x => x.SortOrder).Select(x => $"{x.TextPl} | {x.TextEn}")));
    }

    [HttpPut("hobbies")]
    public async Task<IActionResult> SaveHobbies(AdminTextAreaEditViewModel model, CancellationToken cancellationToken)
    {
        var parsed = ParseBilingual(model.Items);
        if (parsed.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Items), "Dodaj przynajmniej jedną pozycję.");
            return ValidationProblem(ModelState);
        }

        var profile = await Db.Profiles.Include(x => x.Hobbies).SingleAsync(cancellationToken);

        profile.Hobbies.Clear();
        foreach (var (item, index) in parsed.Select((item, index) => (item, index)))
        {
            profile.Hobbies.Add(new PortfolioHobbyEntity
            {
                Profile = profile,
                SortOrder = (index + 1) * 10,
                TextPl = item.Pl,
                TextEn = item.En
            });
        }

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("education")]
    public async Task<IActionResult> Education(CancellationToken cancellationToken)
    {
        var items = await Db.Education
            .AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .Select(x => new AdminEducationListItem
            {
                Id = x.Id,
                SortOrder = x.SortOrder,
                SchoolPl = x.SchoolPl,
                SchoolEn = x.SchoolEn,
                From = x.From,
                To = x.To
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("education/{id:int}")]
    public async Task<IActionResult> EducationItem(int id, CancellationToken cancellationToken)
    {
        var edu = await Db.Education.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return edu is null
            ? NotFound()
            : Ok(new AdminEducationEditViewModel
            {
                Id = edu.Id,
                SchoolPl = edu.SchoolPl,
                SchoolEn = edu.SchoolEn,
                From = edu.From,
                To = edu.To
            });
    }

    [HttpPost("education")]
    public Task<IActionResult> CreateEducation(AdminEducationEditViewModel model, CancellationToken cancellationToken) =>
        SaveEducation(null, model, cancellationToken);

    [HttpPut("education/{id:int}")]
    public Task<IActionResult> UpdateEducation(int id, AdminEducationEditViewModel model, CancellationToken cancellationToken) =>
        SaveEducation(id, model, cancellationToken);

    [HttpDelete("education/{id:int}")]
    public async Task<IActionResult> DeleteEducation(int id, CancellationToken cancellationToken)
    {
        var edu = await Db.Education.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (edu is null)
        {
            return NotFound();
        }

        Db.Education.Remove(edu);
        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("experience")]
    public async Task<IActionResult> Experience(CancellationToken cancellationToken)
    {
        var items = await Db.Experience
            .AsNoTracking()
            .OrderByDescending(x => x.From)
            .Select(x => new AdminExperienceListItem
            {
                Id = x.Id,
                Company = x.Company,
                Position = x.Position,
                From = x.From,
                To = x.To,
                ResponsibilitiesCount = x.Responsibilities.Count
            })
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("experience/{id:int}")]
    public async Task<IActionResult> ExperienceItem(int id, CancellationToken cancellationToken)
    {
        var exp = await Db.Experience
            .AsNoTracking()
            .Include(x => x.Responsibilities)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        return exp is null
            ? NotFound()
            : Ok(new AdminExperienceEditViewModel
            {
                Id = exp.Id,
                Company = exp.Company,
                Position = exp.Position,
                From = exp.From,
                To = exp.To,
                Responsibilities = string.Join("\n", exp.Responsibilities.OrderBy(x => x.SortOrder).Select(x => $"{x.TextPl} | {x.TextEn}"))
            });
    }

    [HttpPost("experience")]
    public Task<IActionResult> CreateExperience(AdminExperienceEditViewModel model, CancellationToken cancellationToken) =>
        SaveExperience(null, model, cancellationToken);

    [HttpPut("experience/{id:int}")]
    public Task<IActionResult> UpdateExperience(int id, AdminExperienceEditViewModel model, CancellationToken cancellationToken) =>
        SaveExperience(id, model, cancellationToken);

    [HttpDelete("experience/{id:int}")]
    public async Task<IActionResult> DeleteExperience(int id, CancellationToken cancellationToken)
    {
        var exp = await Db.Experience.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (exp is null)
        {
            return NotFound();
        }

        Db.Experience.Remove(exp);
        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<IActionResult> SaveEducation(int? id, AdminEducationEditViewModel model, CancellationToken cancellationToken)
    {
        if (model.To is not null && model.To.Value.Date < model.From.Date)
        {
            ModelState.AddModelError(nameof(model.To), "Data zakończenia nie może być wcześniejsza niż data rozpoczęcia.");
            return ValidationProblem(ModelState);
        }

        PortfolioEducationEntity? edu;
        if (id is null)
        {
            var profile = await Db.Profiles.SingleAsync(cancellationToken);
            var lastSortOrder = await Db.Education
                .Where(x => x.Profile.Id == profile.Id)
                .MaxAsync(x => (int?)x.SortOrder, cancellationToken) ?? 0;

            edu = new PortfolioEducationEntity { Profile = profile, SortOrder = lastSortOrder + 10 };
            Db.Education.Add(edu);
        }
        else
        {
            edu = await Db.Education.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (edu is null)
            {
                return NotFound();
            }
        }

        edu.SchoolPl = model.SchoolPl.Trim();
        edu.SchoolEn = model.SchoolEn.Trim();
        edu.From = model.From.Date;
        edu.To = model.To?.Date;

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<IActionResult> SaveExperience(int? id, AdminExperienceEditViewModel model, CancellationToken cancellationToken)
    {
        if (model.To is not null && model.To.Value.Date < model.From.Date)
        {
            ModelState.AddModelError(nameof(model.To), "Data zakończenia nie może być wcześniejsza niż data rozpoczęcia.");
            return ValidationProblem(ModelState);
        }

        var responsibilities = ParseBilingual(model.Responsibilities);
        if (responsibilities.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Responsibilities), "Dodaj przynajmniej jedną odpowiedzialność.");
            return ValidationProblem(ModelState);
        }

        PortfolioExperienceEntity? exp;
        if (id is null)
        {
            var profile = await Db.Profiles.SingleAsync(cancellationToken);
            var lastSortOrder = await Db.Experience
                .Where(x => x.Profile.Id == profile.Id)
                .MaxAsync(x => (int?)x.SortOrder, cancellationToken) ?? 0;

            exp = new PortfolioExperienceEntity { Profile = profile, SortOrder = lastSortOrder + 10 };
            Db.Experience.Add(exp);
        }
        else
        {
            exp = await Db.Experience
                .Include(x => x.Responsibilities)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (exp is null)
            {
                return NotFound();
            }
        }

        exp.Company = model.Company.Trim();
        exp.Position = model.Position.Trim();
        exp.From = model.From.Date;
        exp.To = model.To?.Date;

        exp.Responsibilities.Clear();
        foreach (var (item, index) in responsibilities.Select((item, index) => (item, index)))
        {
            exp.Responsibilities.Add(new PortfolioExperienceResponsibilityEntity
            {
                Experience = exp,
                SortOrder = (index + 1) * 10,
                TextPl = item.Pl,
                TextEn = item.En
            });
        }

        await Db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static AdminTextAreaEditViewModel Lines(IEnumerable<string> lines) =>
        new() { Items = string.Join("\n", lines) };

    private static IEnumerable<string> SplitLines(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static List<(string Pl, string En)> ParseBilingual(string text) =>
        SplitLines(text)
            .Select(line => line.Split('|', 2, StringSplitOptions.TrimEntries))
            .Where(parts => parts[0].Length > 0)
            .Select(parts => (parts[0], parts.Length == 2 && parts[1].Length > 0 ? parts[1] : parts[0]))
            .ToList();

    private static bool IsWebAddress(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
