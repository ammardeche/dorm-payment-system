namespace DormPaymentSystem.Core.common
{
    public sealed record Pagination(int PageSize, int PageIndex, int TotalCount);
}