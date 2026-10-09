using System;
using ServiceMessageBusiness;

namespace ServiceMessageManual
{
    //Corre lo mismo que el servicio de windows (ServiceMessage.MessageService.Execute), pero desde una consola, para
    //poder probarlo y depurarlo sin instalar el servicio. El error se muestra en pantalla en vez de perderse.
    internal class Program
    {
        static void Main(string[] args)
        {
            try
            {
                new MessageBusiness().Execute();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.InnerException);
            }

            Console.ReadLine();
        }
    }
}
