using GhaylDocs.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylDocs.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyWalletQuery : IQuery<WalletDto>;
