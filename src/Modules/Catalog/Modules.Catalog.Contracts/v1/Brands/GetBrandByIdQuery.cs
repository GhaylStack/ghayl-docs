using GhaylDocs.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Catalog.Contracts.v1.Brands;

public sealed record GetBrandByIdQuery(Guid BrandId) : IQuery<BrandDto>;
