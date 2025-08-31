// Services/TwilioSmsService.cs
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using TripMate.Services;

namespace TripMate.Services
{
    public class TwilioSmsService : ISmsService
    {
        private readonly TwilioSettings _cfg;
        public TwilioSmsService(IOptions<TwilioSettings> cfg)
        {
            _cfg = cfg.Value;
            TwilioClient.Init(_cfg.AccountSid, _cfg.AuthToken);
        }

        public async Task SendAsync(string toE164, string message)
        {
            await MessageResource.CreateAsync(
                body: message,
                from: new Twilio.Types.PhoneNumber(_cfg.FromNumber),
                to: new Twilio.Types.PhoneNumber(toE164)
            );
        }
    }
}
