using DormPaymentSystem.Core.Interfaces;

namespace DormPaymentSystem.API.Infrastructure
{
    public sealed class BuildingContext : ICurrentBuilding
    {
        public int? BuildingId {get;set;}
    }
}