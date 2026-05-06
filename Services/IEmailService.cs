using System.Threading.Tasks;

namespace SmartTutor.Services
{
    public interface IEmailService
    {
        /// <summary>
        /// Gá»­i email báº¥t Ä‘á»“ng bá»™.
        /// </summary>
        /// <param name="to">Email ngÆ°á»i nháº­n</param>
        /// <param name="subject">TiÃªu Ä‘á» email</param>
        /// <param name="body">Ná»™i dung email (há»— trá»£ HTML)</param>
        Task SendEmailAsync(string to, string subject, string body);
    }
}
