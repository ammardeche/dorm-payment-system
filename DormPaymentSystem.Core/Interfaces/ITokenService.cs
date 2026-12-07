using DormPaymentSystem.Core.Entities;

namespace DormPaymentSystem.Core.Interfaces
{
    public interface ITokenService
    {
        string GenerateToken(User user, IList<string> roles, int? studentId = null);

    }
}