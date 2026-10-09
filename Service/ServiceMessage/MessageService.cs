using System.ServiceProcess;
using System.Threading;
using ServiceMessageBusiness;

namespace ServiceMessage
{
    public partial class MessageService : ServiceBase
    {
        public MessageService()
        {
            InitializeComponent();
        }

        //El trabajo va en un hilo aparte: Windows espera que OnStart vuelva enseguida, y si tarda da el servicio por
        //colgado. Lo que corre el hilo es lo mismo que corre ServiceMessageManual.
        //De fondo porque Execute no termina nunca (es un while(true)): si no, al detener el servicio el proceso quedaria
        //vivo esperando a ese hilo.
        protected override void OnStart(string[] args)
        {
            new Thread(new MessageBusiness().Execute) { IsBackground = true }.Start();
        }

        protected override void OnStop()
        {
        }
    }
}
