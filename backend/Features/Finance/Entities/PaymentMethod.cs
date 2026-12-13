using Tersivanta.Api.Features.Institution.Entities;

namespace Tersivanta.Api.Features.Finance.Entities;

public sealed class PaymentMethod : EntityBase
{
    public long InstitutionId { get; set; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
    public bool IsActive { get; set; }
    public Institution.Entities.Institution? Institution { get; set; }
}
