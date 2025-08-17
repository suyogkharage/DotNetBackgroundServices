
namespace BGServiceExample
{
    public class HostedServiceExample : IHostedService
    {
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(1000);
            Console.WriteLine("HostedServiceExample started.");
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(1000);
            Console.WriteLine("HostedServiceExample stopped.");
        }
    }
}
