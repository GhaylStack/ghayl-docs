using GhaylDocs.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Catalog.Contracts.v1.Categories;

public sealed record GetCategoryTreeQuery : IQuery<IReadOnlyList<CategoryTreeNodeDto>>;
