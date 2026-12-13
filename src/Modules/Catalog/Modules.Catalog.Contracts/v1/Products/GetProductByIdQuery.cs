using GhaylDocs.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Catalog.Contracts.v1.Products;

public sealed record GetProductByIdQuery(Guid ProductId) : IQuery<ProductDto>;
