using System.ServiceProcess;

namespace ServiceMessage
{
    internal static class Program
    {
        static void Main()
        {
            ServiceBase.Run(new ServiceBase[] { new MessageService() });
        }
    }
}
