using GhaylDocs.Framework.Shared.Persistence;
using GhaylDocs.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Catalog.Contracts.v1.Products;

public sealed record ListTrashedProductsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<ProductDto>>;
