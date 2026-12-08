namespace Clovance.ApiService.Features.Categories.ArchiveCategory;

public sealed record ArchiveCategoryCommand(Guid Id, Guid? ReassignTo);
