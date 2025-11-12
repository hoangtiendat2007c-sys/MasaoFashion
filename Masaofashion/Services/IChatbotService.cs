
using System.Threading.Tasks;

namespace Masaofashion.Services
{
    public interface IChatbotService
    {
        Task<string> GetResponseAsync(string userMessage, string userId);
    }
}