//El chat que el negocio embebe en su sitio (ver widget/core.js). La conversacion es la misma de la pantalla de chats
//(Entities/Conversacion.js); aca va lo propio del widget: la burbuja, abrir y cerrar, y el login adentro del chat.
function WidgetVM() {
    var self = this;

    ConversacionClass.call(self);

    var chatClass = new ChatClass();
    var facWidget = new FactoryWidget();

    //Conexion propia y no la del layout de la app (Site/Websocket.Site.js), que avisa de los mensajes de todos los
    //negocios: este widget solo se entera de los de su chat.
    var websocket = new WebsocketClass();

    //Abierta suelta, en una pestana y no dentro de un iframe: no hay sitio del negocio alrededor, asi que no hay
    //burbuja ni boton de cerrar.
    self.pagina = window.top === window;
    self.abierto = ko.observable(self.pagina);
    self.bienvenida = widgetConfig.bienvenida;

    //'' mientras se averigua; 'chat' cuando la sesion puede vivir aca adentro; 'externo' cuando el navegador no deja
    //usar la cookie de ChatMe dentro del iframe y el chat se abre en una pestana de ChatMe.
    self.modo = ko.observable('');
    self.noLeidos = ko.observable(0);
    self.pidiendoLogin = ko.observable(false);

    //La cookie llego con el pedido de esta pantalla: el usuario ya esta logueado.
    var logueado = !!websocketConfig.clientCode;

    //El mensaje que el visitante mando sin estar logueado: espera aca a que confirme el telefono.
    var pendiente = null;

    //Carga del chat real (Widget/Open). Una sola a la vez: abrir y cerrar el panel no vuelve a pedirlo.
    var abriendo = null;

    //Cerrado, el panel no se ve aunque la pestana si: lo que llegue en ese momento queda sin leer.
    self.Visible = function () {
        return self.abierto() && document.visibilityState === 'visible';
    };

    //Mismo login que la pantalla de login, pero al terminar se queda aca: abre el chat y manda lo que estaba esperando.
    self.login = new LoginVM(function () {
        logueado = true;
        self.pidiendoLogin(false);
        abrirChat().done(enviarPendiente);
    });

    //Sin sesion no se manda nada: el mensaje queda guardado y se pide el login. Con sesion es el envio de siempre.
    var enviar = self.SendMessage;
    self.SendMessage = function (text, archivo, button) {
        if (logueado) {
            enviar(text, archivo, button);
            return;
        }

        pendiente = { text: text, archivo: archivo, button: button };
        self.showEmojis(false);
        self.pidiendoLogin(true);
    };

    //Volver al chat sin loguearse: lo que habia escrito vuelve a la barra, para que no lo pierda por haber cerrado el login.
    self.CancelarLogin = function () {
        self.pidiendoLogin(false);

        if (!pendiente) return;

        self.draft(pendiente.text || '');
        if (pendiente.archivo) self.attachment(pendiente.archivo);
        pendiente = null;
    };

    function enviarPendiente() {
        if (!pendiente) return;

        var p = pendiente;
        pendiente = null;
        enviar(p.text, p.archivo, p.button);
    }

    //Trae el chat del usuario con este negocio (lo crea si no existia), lo abre y conecta el tiempo real. Devuelve la
    //carga de los mensajes, para mandar el pendiente recien con la conversacion en pantalla: si se manda antes, la
    //carga inicial lo pisaria.
    function abrirChat() {
        if (abriendo) return abriendo;

        abriendo = facWidget.Open(widgetConfig.key).then(function (result) {
            //Si se acaba de loguear, la pagina no tenia con que conectarse al cargar.
            websocketConfig.clientCode = result.clientCode;
            websocket.On(WebsocketClass.Funciones.MensajeRecibido, self.OnMessageReceived);
            websocket.On(WebsocketClass.Funciones.MensajeRecibido, contarNoLeido);
            websocket.Conectar();

            return self.select(chatClass.ToChat(result.chat));
        });

        //Si falla se puede volver a intentar abriendo el panel otra vez.
        abriendo.fail(function () {
            abriendo = null;
        });

        return abriendo;
    }

    //Con el panel cerrado, el globito de la burbuja cuenta lo que llego de este chat.
    function contarNoLeido(notification) {
        var chat = self.selectedChat();
        if (!notification || !chat || notification.ChatId !== chat.chatId()) return;

        if (!self.Visible()) self.noLeidos(self.noLeidos() + 1);
    }

    self.Abrir = function () {
        self.abierto(true);
        self.noLeidos(0);

        //El chat se crea recien cuando el usuario abre el widget, no al cargar el sitio: si no, cada visita de alguien
        //logueado le dejaria un chat vacio con el negocio en su bandeja.
        if (logueado) {
            abrirChat();
            self.MarkSelectedAsRead();
        }
    };

    self.Cerrar = function () {
        self.abierto(false);
        self.showEmojis(false);
    };

    //El iframe lo pone widget/core.js en el sitio del negocio, y es el que le cambia el tamano: abierto es el panel,
    //cerrado es solo la burbuja. Se le avisa a cada cambio. El destino es '*' porque no se sabe de que sitio es el
    //negocio, y no viaja nada privado: solo si esta abierto y de que lado va.
    function avisarTamano() {
        if (self.pagina) return;

        window.parent.postMessage({ chatme: 'widget', abierto: self.abierto(), posicion: widgetConfig.posicion }, '*');
    }

    self.abierto.subscribe(avisarTamano);
    avisarTamano();

    //Decide donde vive la sesion. Si la cookie llego, o la pantalla esta suelta, es la de siempre. Si no, depende del
    //navegador: Chrome deja usar la cookie de ChatMe dentro del iframe y el login se hace aca; Safari, Firefox y el
    //modo incognito no, y entonces el chat se abre en una pestana de ChatMe. hasStorageAccess es justamente esa
    //pregunta: si esta pagina puede usar sus cookies de siempre estando dentro de otro sitio.
    self.Iniciar = function () {
        var puede = logueado || self.pagina || !document.hasStorageAccess
            ? $.Deferred().resolve(true).promise()
            : document.hasStorageAccess();

        $.when(puede).then(function (ok) {
            self.modo(ok ? 'chat' : 'externo');

            if (!ok) return;

            //Sin sesion se muestra el chat igual, con el negocio y su bienvenida, y la barra lista para escribir.
            //chatId 0: todavia no hay chat, se crea al loguearse.
            if (!logueado) self.selectedChat(chatClass.ToChat(widgetConfig.chat));
            else if (self.abierto()) abrirChat();
        });
    };

};

$(document).ready(function () {
    var widgetVM = new WidgetVM();
    ko.applyBindings(widgetVM, document.getElementById('Widget'));

    //Sin websocket: el widget conecta el suyo recien cuando sabe quien es el usuario (ver abrirChat).
    widgetVM.BindConversation(null);
    widgetVM.Iniciar();
});
