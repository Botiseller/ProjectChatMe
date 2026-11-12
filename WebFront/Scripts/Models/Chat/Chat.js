function ChatVM() {
    var self = this;

    //La conversacion abierta (mensajes, envio, adjuntos, audio, emojis) es la misma que usa el widget: vive en
    //Entities/Conversacion.js. Aca queda lo que es de esta pantalla: la lista de chats y el modal de mail.
    ConversacionClass.call(self);

    var lote = 0;
    var chatClass = new ChatClass();

    //Tamano de pagina de chats; tiene que ser igual al Skip/Take de lote en ChatManager.GetLote.
    var chatsPageSize = 20;

    self.chatList = ko.observableArray([]);
    self.loading = ko.observable(true);
    self.loadingMoreChats = ko.observable(false);
    self.hasMoreChats = ko.observable(true);

    //Modal de mail (chats.cshtml). Lo decide la sesion de la pagina (sessionData, ver _BaseLayout): quien entro por
    //el link del chatbot no tiene mail. Al guardarlo, UpdateMail tambien rehace la cookie, asi en la proxima entrada
    //la sesion ya lo trae y el modal no vuelve a aparecer.
    var facAuthentication = new FactoryAuthentication();

    self.showMailModal = ko.observable(!sessionData.Usuario.Mail);
    self.mail = ko.observable('');
    self.savingMail = ko.observable(false);
    self.mailError = ko.observable('');

    //El formato lo valida el input type="email": con un mail mal escrito el navegador no deja llegar al submit.
    self.canSaveMail = ko.pureComputed(function () {
        return !self.savingMail() && self.mail().trim().length > 0;
    });

    self.SaveMail = function () {
        if (!self.canSaveMail()) return;

        self.mailError('');
        self.savingMail(true);

        facAuthentication.UpdateMail(self.mail().trim()).done(function (result) {
            if (!result.ok) {
                self.mailError(result.error);
                return;
            }

            sessionData.Usuario.Mail = result.mail;
            self.showMailModal(false);
        }).fail(function () {
            self.mailError('No pudimos guardar tu mail. Probá de nuevo.');
        }).always(function () {
            self.savingMail(false);
        });
    };

    //Panel con los datos del negocio (chats.cshtml). Queda abierto al cambiar de chat, mostrando el negocio nuevo; se
    //cierra solo al volver a la lista, para que la proxima conversacion no arranque tapada en el telefono.
    self.showShopPanel = ko.observable(false);

    self.ToggleShopPanel = function () {
        self.showShopPanel(!self.showShopPanel());
    };

    self.CloseShopPanel = function () {
        self.showShopPanel(false);
    };

    self.selectedChat.subscribe(function (chat) {
        if (!chat) self.showShopPanel(false);
    });

    //Se llama desde la fila del chat (chats.cshtml). No selecciona directo: cambia el hash y deja que la ruta de Sammy
    //(#chat/:id, en Scripts/Sammy/Main.Sammy.js) dispare la seleccion real. Asi el chat abierto queda en la URL:
    //se puede compartir el link, recargar la pagina sin perderlo, y volver con el boton "atras" del navegador.
    self.OpenChat = function (chat) {
        location.hash = '#chat/' + encodeURIComponent($.base64.encode(String(chat.chatId())));
    };

    //Flecha de volver del encabezado (solo se ve en mobile, donde la conversacion tapa la lista). Simetrico a
    //OpenChat: no deselecciona aca, cambia el hash y deja que la ruta #Home de Sammy llame a Deselect. Asi volver
    //con el boton del navegador o del telefono hace exactamente lo mismo que tocar la flecha.
    self.CloseChat = function () {
        location.hash = '#Home';
    };

    //Lo llama la ruta de Sammy con el id ya decodificado. Busca el chat en la lista cargada y lo abre; si todavia no
    //esta (la lista no termino de cargar), Load() reintenta esto mismo al terminar - ver mas abajo, window.PendingChatId.
    self.OpenChatId = function (chatId) {
        var chat = self.chatList().filter(function (c) { return c.chatId() === chatId; })[0];
        if (chat) {
            self.select(chat);
        } else {
            console.warn('Chatme: no se encontro el chat ' + chatId + ' en la lista cargada.');
        }
    };

    //Engancha la pantalla a su canal. Lo llama el ready de abajo, una sola vez: el usuario ya llego logueado aca.
    //Esta pantalla no abre su propia conexion: usa la del layout (Site/Websocket.Site.js), que ya esta conectada
    //desde que entro el usuario. Aca se suman la conversacion (pinta el mensaje si es del chat abierto) y la lista
    //(actualiza la fila); el aviso de "te llego un mensaje" lo sigue manejando el layout.
    self.ConnectWebsocket = function () {
        self.BindConversation(window.Websocket);

        if (window.Websocket)
            window.Websocket.On(WebsocketClass.Funciones.MensajeRecibido, self.UpdateChatRow);
    };

    //Llega un mensaje del negocio por websocket: la fila de su chat muestra el ultimo mensaje y la hora sin tener que
    //recargar la lista, sea o no el chat abierto.
    self.UpdateChatRow = function (notification) {
        if (!notification || !notification.Message) return;

        var message = chatClass.ToView(notification.Message);
        var chat = self.chatList().filter(function (c) { return c.chatId() === notification.ChatId; })[0];

        if (chat) {
            chat.preview(chatClass.PreviewFor(message));
            chat.time(message.time);
            self.MoveChatToTop(chat);
        }
    };

    //Como WhatsApp: el chat con el ultimo mensaje, mandado o recibido, va arriba de todo. Es el mismo orden en que
    //llega la lista (ChatManager.GetLote); esto lo mantiene mientras la pantalla esta abierta, sin volver a pedirla.
    self.MoveChatToTop = function (chat) {
        self.chatList.remove(chat);
        self.chatList.unshift(chat);
    };

    //Al mandar, el chat sube en el momento, igual que el mensaje aparece en el momento como pendiente.
    var sendMessage = self.SendMessage;
    self.SendMessage = function (text, archivo, button) {
        var chat = self.selectedChat();
        sendMessage(text, archivo, button);
        self.MoveChatToTop(chat);
    };

    self.Load = function () {
        self.loading(true);
        self.hasMoreChats(true);

        chatClass.GetLote(lote).done(function (result) {
            self.chatList(result);
            lote++;
            self.hasMoreChats(result.length >= chatsPageSize);
        }).always(function () {
            self.loading(false);

            //Si la pagina arranco con un #chat/xxx en la URL, la ruta de Sammy corrio antes que este ChatVM existiera
            //(ver Scripts/Sammy/Main.Sammy.js) y dejo el id pendiente aca. Se abre recien ahora, con la lista ya cargada.
            if (window.PendingChatId != null) {
                self.OpenChatId(window.PendingChatId);
                window.PendingChatId = null;
            }

            //si los 20 primeros no llenan la pantalla no hay scroll para disparar la carga, asi que se pide la pagina siguiente ya
            self.LoadMoreChats();
        });
    };

    //Se llama al hacer scroll en la lista de chats: al llegar abajo trae los 20 chats siguientes.
    self.LoadMoreChats = function () {
        var list = document.getElementById('ChatListRows');

        if (!list) return;
        if (!self.hasMoreChats() || self.loading() || self.loadingMoreChats()) return;
        if (list.scrollHeight - list.scrollTop - list.clientHeight > 60) return;

        self.loadingMoreChats(true);

        chatClass.GetLote(lote).done(function (result) {
            //Si un chat subio arriba despues de cargar la lista, los demas se corrieron un lugar en el server y la pagina
            //siguiente puede traer de nuevo uno que ya esta: ese no se vuelve a agregar.
            var loaded = self.chatList().map(function (c) { return c.chatId(); });
            self.chatList(self.chatList().concat(result.filter(function (c) { return loaded.indexOf(c.chatId()) === -1; })));
            lote++;
            self.hasMoreChats(result.length >= chatsPageSize);
        }).fail(function () {
            //sin esto, al fallar se reintentaria en cada scroll
            self.hasMoreChats(false);
        }).always(function () {
            self.loadingMoreChats(false);
            self.LoadMoreChats();
        });
    };

};

$(document).ready(function () {
    var masterChatVM = new ChatVM();
    ko.applyBindings(masterChatVM, document.getElementById('Chat'));

    //Publicada para que la ruta #chat/:id de Sammy (Scripts/Sammy/Main.Sammy.js) pueda llamarla; Sammy corre antes
    //que este script, asi que esa ruta puede necesitar el id pendiente de arriba en vez de llamar directo.
    window.ChatViewModel = masterChatVM;

    //El usuario ya esta logueado cuando llega a esta pantalla (sin sesion, Go redirige a NotLoggin), asi que es el
    //momento de engancharlo a su canal. Si no se puede conectar la pantalla anda igual, solo que sin tiempo real.
    masterChatVM.ConnectWebsocket();

    $('#ChatListRows').on('scroll', masterChatVM.LoadMoreChats);

    masterChatVM.Load();
});
