using System.Threading.Tasks;

namespace TripMate.Services
{
    public interface ISmsService
    {
        Task SendAsync(string toE164, string message);
    }
}
